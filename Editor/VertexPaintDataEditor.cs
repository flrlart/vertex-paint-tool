using UnityEditor;
using UnityEngine;

namespace VertexPaintTool
{
    [CustomEditor(typeof(VertexPaintData))]
    internal sealed class VertexPaintDataEditor : Editor
    {
        public override void OnInspectorGUI()
        {
            var data = (VertexPaintData)target;

            EditorGUILayout.LabelField("Vertex Paint Data", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox(
                "Vertex color zones: R = layer 1 (red), B = layer 2 (blue), G = layer 3 (green), black = base layer.",
                MessageType.None);

            using (new EditorGUI.DisabledScope(true))
            {
                EditorGUILayout.ObjectField("Source Mesh", data.SourceMesh, typeof(Mesh), false);
                EditorGUILayout.ObjectField("Painted Mesh", data.PaintedMesh, typeof(Mesh), false);
            }

            int total = data.VertexCount;
            int painted = data.PaintedVertexCount;
            float percent = total > 0 ? painted * 100f / total : 0f;

            EditorGUILayout.LabelField("Vertices", total.ToString());
            EditorGUILayout.LabelField("Painted Vertices", $"{painted} ({percent:F1}%)");

            EditorGUI.BeginChangeCheck();
            var storage = (VertexPaintData.StorageMode)EditorGUILayout.EnumPopup(
                new GUIContent("Storage", "BakedAsset: colors are baked into a generated mesh asset (recommended). " +
                                         "SceneOnly: colors live only in this component and a temporary mesh is rebuilt at load time."),
                data.Storage);
            if (EditorGUI.EndChangeCheck())
            {
                Undo.RecordObject(data, "Change Vertex Paint Storage");
                if (storage == VertexPaintData.StorageMode.BakedAsset)
                    PaintedMeshAssetUtility.ConvertToBaked(data);
                else
                {
                    data.SetStorageMode(storage);
                    data.ApplyToMesh();
                }
            }

            if (data.Storage == VertexPaintData.StorageMode.SceneOnly)
            {
                EditorGUILayout.HelpBox(
                    "SceneOnly mode: the render mesh is generated at runtime and is not saved to an asset. " +
                    "Baked GI and static batching are not available for this object in that mode.",
                    MessageType.Info);
            }

            if (data.HasVertexCountMismatch)
            {
                EditorGUILayout.HelpBox(
                    $"Source mesh now has {data.SourceVertexCount} vertices but the paint data was authored for {data.VertexCount}. " +
                    "Painting is blocked until this is resolved.",
                    MessageType.Warning);

                if (GUILayout.Button("Reset paint data to source mesh"))
                {
                    Undo.RecordObject(data, "Reset Vertex Paint Data");
                    data.Reinitialize();
                    EditorUtility.SetDirty(data);
                }
            }

            EditorGUILayout.Space();
            using (new EditorGUILayout.HorizontalScope())
            {
                using (new EditorGUI.DisabledScope(data.PaintedVertexCount == 0))
                {
                    if (GUILayout.Button("Clear Paint"))
                    {
                        Undo.RecordObject(data, "Clear Vertex Paint");
                        data.ClearPaint();
                        EditorUtility.SetDirty(data);
                    }
                }

                if (GUILayout.Button("Reapply"))
                {
                    data.ApplyToMesh();
                    PaintedMeshAssetUtility.Save(data.PaintedMesh);
                }
            }

            if (data.Storage == VertexPaintData.StorageMode.BakedAsset)
            {
                using (new EditorGUILayout.HorizontalScope())
                {
                    if (GUILayout.Button("Save Mesh Asset"))
                        PaintedMeshAssetUtility.Save(data.PaintedMesh);

                    if (GUILayout.Button("Restore Source Mesh"))
                        PaintedMeshAssetUtility.RestoreSourceMesh(data);
                }
            }

            EditorGUILayout.Space();
            DrawLegend();

            EditorGUILayout.Space();
            if (GUILayout.Button("Open Vertex Paint Tool"))
                VertexPaintWindow.Open();
        }

        static void DrawLegend()
        {
            EditorGUILayout.LabelField("Layer Mapping", EditorStyles.miniBoldLabel);
            DrawLegendLine("#3a3a3a", "Black vertex color", "Base layer (layer 0)");
            DrawLegendLine("#d94a4a", "Red channel (R)", "Layer 1");
            DrawLegendLine("#4a6fd9", "Blue channel (B)", "Layer 2");
            DrawLegendLine("#4fbf5f", "Green channel (G)", "Layer 3");
        }

        static void DrawLegendLine(string color, string zone, string layer)
        {
            var style = new GUIStyle(EditorStyles.label) { richText = true };
            EditorGUILayout.LabelField($"<color={color}>■</color>  {zone}  →  {layer}", style);
        }
    }
}
