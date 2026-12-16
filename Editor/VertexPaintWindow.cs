using UnityEditor;
using UnityEngine;

namespace VertexPaintTool
{
    internal sealed class VertexPaintWindow : EditorWindow
    {
        static readonly string[] kModeLabels = { "Red (L1)", "Green (L3)", "Blue (L2)", "Erase" };
        static readonly string[] kDebugModes = { "RGB", "Red only", "Blue only", "Green only", "Base only" };

        public static VertexPaintWindow Instance { get; private set; }

        MeshPaintSession m_Session;
        GameObject m_Target;
        Vector2 m_Scroll;
        bool m_ShowHelp = true;

        public MeshPaintSession Session => m_Session;

        [MenuItem("Tools/Vertex Paint Tool", false, 200)]
        internal static void Open()
        {
            var window = GetWindow<VertexPaintWindow>(false, "Vertex Paint", true);
            window.minSize = new Vector2(340f, 540f);
            window.Show();
        }

        void OnEnable()
        {
            Instance = this;
            VertexPaintSettings.Load();

            m_Session = new MeshPaintSession();
            Undo.undoRedoPerformed += OnUndoRedo;
            Selection.selectionChanged += OnSelectionChanged;
            EditorApplication.playModeStateChanged += OnPlayModeStateChanged;
            SceneView.duringSceneGui += VertexPaintSceneTool.OnSceneGUI;

            OnSelectionChanged();
        }

        void OnDisable()
        {
            Undo.undoRedoPerformed -= OnUndoRedo;
            Selection.selectionChanged -= OnSelectionChanged;
            EditorApplication.playModeStateChanged -= OnPlayModeStateChanged;
            SceneView.duringSceneGui -= VertexPaintSceneTool.OnSceneGUI;

            VertexPaintDebugPreview.RestoreAll();
            VertexPaintSettings.DebugPreview = false;
            VertexPaintSettings.Save();

            if (m_Session != null)
            {
                m_Session.Dispose();
                m_Session = null;
            }

            if (Instance == this)
                Instance = null;
        }

        void OnUndoRedo()
        {
            m_Session?.HandleUndoRedo();
            Repaint();
        }

        void OnPlayModeStateChanged(PlayModeStateChange state)
        {
            if (VertexPaintSettings.DebugPreview && state != PlayModeStateChange.EnteredEditMode)
            {
                VertexPaintSettings.DebugPreview = false;
                VertexPaintDebugPreview.RestoreAll();
            }
        }

        void OnSelectionChanged()
        {
            if (m_Session == null)
                return;

            GameObject candidate = null;

            if (Selection.activeGameObject != null)
            {
                if (Selection.activeGameObject.GetComponent<MeshFilter>() != null)
                    candidate = Selection.activeGameObject;
                else
                {
                    var childFilter = Selection.activeGameObject.GetComponentInChildren<MeshFilter>(true);
                    if (childFilter != null)
                        candidate = childFilter.gameObject;
                }
            }

            if (candidate == null)
            {
                foreach (var go in Selection.gameObjects)
                {
                    if (go != null && go.GetComponent<MeshFilter>() != null)
                    {
                        candidate = go;
                        break;
                    }
                }
            }

            if (candidate == null)
                return;

            if (candidate == m_Target)
            {
                m_Session.RefreshComponent();
                return;
            }

            SetTarget(candidate);
        }

        void SetTarget(GameObject target)
        {
            if (m_Session != null)
            {
                m_Session.SetTarget(target);

                m_Target = m_Session.Target != null ? m_Session.Target : target;
            }
            else
            {
                m_Target = target;
            }

            if (VertexPaintSettings.DebugPreview)
                VertexPaintSettings.DebugPreview = VertexPaintDebugPreview.SetEnabled(true, m_Target);

            SceneView.RepaintAll();
            Repaint();
        }

        void OnGUI()
        {
            if (m_Session == null)
                return;

            if (m_Target != null && m_Session.Filter == null &&
                Event.current != null && Event.current.type == EventType.Layout)
            {
                m_Session.SetTarget(m_Target);

                if (m_Session.Filter != null)
                {
                    m_Target = m_Session.Target;
                    SceneView.RepaintAll();
                }
            }

            m_Scroll = EditorGUILayout.BeginScrollView(m_Scroll);

            DrawPaintToggle();
            EditorGUILayout.Space(6f);
            DrawTarget();
            EditorGUILayout.Space(6f);
            DrawBrush();
            EditorGUILayout.Space(6f);
            DrawActions();
            EditorGUILayout.Space(6f);
            DrawDebugPreview();
            EditorGUILayout.Space(6f);
            DrawLegend();
            EditorGUILayout.Space(6f);
            DrawHelp();

            EditorGUILayout.EndScrollView();
        }

        void DrawPaintToggle()
        {
            Color previous = GUI.backgroundColor;
            GUI.backgroundColor = VertexPaintSettings.PaintEnabled
                ? new Color(0.45f, 0.85f, 0.5f)
                : new Color(0.85f, 0.85f, 0.85f);

            var style = new GUIStyle(GUI.skin.button)
            {
                fontSize = 12,
                fontStyle = FontStyle.Bold,
                fixedHeight = 30f,
            };

            if (GUILayout.Button(VertexPaintSettings.PaintEnabled ? "PAINT MODE: ON" : "PAINT MODE: OFF", style))
            {
                VertexPaintSettings.PaintEnabled = !VertexPaintSettings.PaintEnabled;
                VertexPaintSettings.Save();
                SceneView.RepaintAll();
            }

            GUI.backgroundColor = previous;

            if (VertexPaintSettings.PaintEnabled)
            {
                EditorGUILayout.HelpBox(
                    "Left mouse paints. RMB / MMB / Alt still navigate. Turn paint mode off to select objects.",
                    MessageType.None);
            }
        }

        void DrawTarget()
        {
            EditorGUILayout.LabelField("Target", EditorStyles.boldLabel);

            EditorGUI.BeginChangeCheck();
            var target = (GameObject)EditorGUILayout.ObjectField("Object", m_Target, typeof(GameObject), true);
            if (EditorGUI.EndChangeCheck())
                SetTarget(target);

            if (m_Target == null)
            {
                EditorGUILayout.HelpBox("Select a GameObject with a MeshFilter.", MessageType.Info);
                return;
            }

            if (m_Session.Filter == null)
            {
                EditorGUILayout.HelpBox(
                    $"'{m_Target.name}' has no MeshFilter (its children were checked as well).",
                    MessageType.Warning);

                if (GUILayout.Button("Resolve Target Again"))
                    m_Session.SetTarget(m_Target);

                return;
            }

            using (new EditorGUI.DisabledScope(true))
                EditorGUILayout.ObjectField("Mesh Filter", m_Session.Filter, typeof(MeshFilter), true);

            Mesh source = m_Session.SourceMesh;
            EditorGUILayout.LabelField("Mesh", source != null ? source.name : "(none)");

            if (source != null)
                EditorGUILayout.LabelField("Vertices", source.vertexCount.ToString());

            var data = m_Session.Data;
            if (data != null)
            {
                int total = data.VertexCount;
                int painted = data.PaintedVertexCount;
                float percent = total > 0 ? painted * 100f / total : 0f;

                EditorGUILayout.LabelField("Painted", $"{painted} ({percent:F1}%)");
                EditorGUILayout.LabelField("Storage", data.Storage.ToString());

                if (data.HasVertexCountMismatch)
                {
                    EditorGUILayout.HelpBox(
                        "Source mesh vertex count changed. Reset the paint data in the VertexPaintData inspector.",
                        MessageType.Warning);
                }
            }
            else
            {
                EditorGUILayout.LabelField("Paint Data", "not created yet (first stroke adds it)");
            }

            if (!string.IsNullOrEmpty(m_Session.Status))
                EditorGUILayout.HelpBox(m_Session.Status, MessageType.Info);
        }

        void DrawBrush()
        {
            EditorGUILayout.LabelField("Brush", EditorStyles.boldLabel);
            var settings = VertexPaintSettings.Brush;

            int mode = (int)settings.Mode;
            int newMode = GUILayout.Toolbar(mode, kModeLabels);
            if (newMode != mode)
            {
                settings.Mode = (VertexPaintMode)newMode;
                SceneView.RepaintAll();
            }

            float radius = EditorGUILayout.Slider("Radius", settings.Radius, 0.005f, 50f);
            if (!Mathf.Approximately(radius, settings.Radius))
            {
                settings.Radius = radius;
                SceneView.RepaintAll();
            }

            settings.Strength = EditorGUILayout.Slider("Strength", settings.Strength, 0.01f, 1f);
            settings.Flow = EditorGUILayout.Slider("Flow", settings.Flow, 0.01f, 1f);
            settings.Hardness = EditorGUILayout.Slider("Hardness", settings.Hardness, 0f, 1f);

            settings.FrontFacesOnly = EditorGUILayout.Toggle(
                new GUIContent("Front Faces Only", "Skip vertices facing away from the camera (don't paint through the mesh)."),
                settings.FrontFacesOnly);

            settings.FaceAngleLimit = EditorGUILayout.Slider(
                new GUIContent("Max Face Angle", "Don't paint vertices whose normal differs from the surface under the cursor by more " +
                                                 "than this. 90 keeps the brush on the face you are aiming at instead of wrapping " +
                                                 "around hard edges. Set to 180 to disable."),
                settings.FaceAngleLimit, 10f, 180f);

            if (settings.FaceAngleLimit >= 179.5f)
                EditorGUILayout.LabelField("Angle limit off: the brush is a plain sphere in 3D.", EditorStyles.miniLabel);

            settings.Exclusive = EditorGUILayout.Toggle(
                new GUIContent("Exclusive Zones", "Painting one layer fades the other layers out at the same spot."),
                settings.Exclusive);

            EditorGUILayout.LabelField("Hotkeys: [ ] radius, 1-4 layer (in the Scene View)", EditorStyles.miniLabel);
        }

        void DrawActions()
        {
            EditorGUILayout.LabelField("Actions", EditorStyles.boldLabel);

            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("Fill All"))
                {
                    m_Session.FillAll(VertexPaintSettings.Brush.Mode);
                    SceneView.RepaintAll();
                    Repaint();
                }

                using (new EditorGUI.DisabledScope(m_Session.Data == null))
                {
                    if (GUILayout.Button("Clear All"))
                    {
                        m_Session.ClearAll();
                        SceneView.RepaintAll();
                        Repaint();
                    }
                }
            }

            var data = m_Session.Data;
            using (new EditorGUI.DisabledScope(data == null))
            {
                if (data != null && GUILayout.Button("Reapply Colors To Mesh"))
                {
                    data.ApplyToMesh();
                    PaintedMeshAssetUtility.Save(data.PaintedMesh);
                }

                if (data != null && data.Storage == VertexPaintData.StorageMode.SceneOnly)
                {
                    if (GUILayout.Button("Bake To Mesh Asset"))
                    {
                        Undo.RecordObject(data, "Bake Vertex Paint To Asset");
                        PaintedMeshAssetUtility.ConvertToBaked(data);
                    }
                }
            }

            VertexPaintSettings.AutoSaveAsset = EditorGUILayout.Toggle(
                new GUIContent("Auto Save Mesh Asset", "Save the painted mesh asset after every stroke."),
                VertexPaintSettings.AutoSaveAsset);
        }

        void DrawDebugPreview()
        {
            EditorGUILayout.LabelField("Debug Preview", EditorStyles.boldLabel);

            bool debug = EditorGUILayout.ToggleLeft(
                "Show vertex colors (unlit material swap)",
                VertexPaintSettings.DebugPreview);

            if (debug != VertexPaintSettings.DebugPreview)
            {
                VertexPaintSettings.DebugPreview = debug && VertexPaintDebugPreview.SetEnabled(true, m_Target);
                if (!VertexPaintSettings.DebugPreview)
                    VertexPaintDebugPreview.SetEnabled(false, null);
            }

            using (new EditorGUI.DisabledScope(!VertexPaintSettings.DebugPreview))
            {
                int mode = EditorGUILayout.Popup("View", VertexPaintSettings.DebugViewMode, kDebugModes);
                if (mode != VertexPaintSettings.DebugViewMode)
                {
                    VertexPaintSettings.DebugViewMode = mode;
                    VertexPaintDebugPreview.SetMode(mode);
                }
            }

            EditorGUILayout.HelpBox(
                "The shader itself also has a Debug View dropdown (material inspector) that works in Play mode.",
                MessageType.None);
        }

        void DrawLegend()
        {
            EditorGUILayout.LabelField("Legend", EditorStyles.boldLabel);
            DrawLegendLine("#3a3a3a", "Black (unpainted)", "Base layer (0)");
            DrawLegendLine("#d94a4a", "Red (R)", "Layer 1");
            DrawLegendLine("#4a6fd9", "Blue (B)", "Layer 2");
            DrawLegendLine("#4fbf5f", "Green (G)", "Layer 3");
        }

        static void DrawLegendLine(string color, string zone, string layer)
        {
            var style = new GUIStyle(EditorStyles.label) { richText = true };
            EditorGUILayout.LabelField($"<color={color}>■</color>  {zone}  →  {layer}", style);
        }

        void DrawHelp()
        {
            m_ShowHelp = EditorGUILayout.Foldout(m_ShowHelp, "How it works", true);
            if (!m_ShowHelp)
                return;

            EditorGUILayout.HelpBox(
                "1. Assign a material with the 'VertexPaint/Blend (URP)' shader.\n" +
                "2. Select the object and turn on PAINT MODE.\n" +
                "3. Paint zones with the left mouse button (Red / Blue / Green). Erase fades back to black.\n" +
                "4. Debug Preview shows the raw zones; the shader blends the 4 material layers from them.\n\n" +
                "The first stroke adds a VertexPaintData component and (in BakedAsset mode) a generated mesh asset " +
                "under Assets/VertexPaintTool/PaintedMeshes. The original mesh asset is never modified.",
                MessageType.None);
        }
    }
}
