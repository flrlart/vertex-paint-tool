using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace VertexPaintTool
{
    [InitializeOnLoad]
    internal static class VertexPaintDebugPreview
    {
        static readonly Dictionary<Renderer, Material[]> s_Originals = new Dictionary<Renderer, Material[]>();
        static Material s_DebugMaterial;
        static GameObject s_Root;
        static bool s_Enabled;

        public static bool Enabled => s_Enabled;

        static VertexPaintDebugPreview()
        {
            AssemblyReloadEvents.beforeAssemblyReload += RestoreAll;
            EditorApplication.playModeStateChanged += OnPlayModeChanged;
        }

        public static bool SetEnabled(bool enabled, GameObject root)
        {
            if (!enabled)
            {
                RestoreAll();
                return true;
            }

            Shader shader = Shader.Find("VertexPaint/Debug");
            if (shader == null)
            {
                Debug.LogWarning("[Vertex Paint] Shader 'VertexPaint/Debug' was not found.");
                return false;
            }

            if (s_Enabled && s_Root == root)
            {
                ApplyMode();
                return true;
            }

            RestoreAll();

            if (root == null)
                return false;

            s_DebugMaterial = new Material(shader)
            {
                name = "Vertex Paint Debug (transient)",
                hideFlags = HideFlags.HideAndDontSave,
            };
            ApplyMode();

            foreach (var renderer in root.GetComponentsInChildren<Renderer>(true))
            {
                if (renderer == null || renderer is ParticleSystemRenderer || renderer is LineRenderer || renderer is TrailRenderer)
                    continue;

                var materials = renderer.sharedMaterials;
                if (materials == null || materials.Length == 0)
                    continue;

                var swapped = new Material[materials.Length];
                for (int i = 0; i < swapped.Length; i++)
                    swapped[i] = s_DebugMaterial;

                s_Originals[renderer] = materials;
                renderer.sharedMaterials = swapped;
            }

            s_Root = root;
            s_Enabled = s_Originals.Count > 0;
            return s_Enabled;
        }

        public static void SetMode(int mode)
        {
            VertexPaintSettings.DebugViewMode = mode;
            ApplyMode();
        }

        public static void RestoreAll()
        {
            foreach (var pair in s_Originals)
            {
                if (pair.Key != null)
                    pair.Key.sharedMaterials = pair.Value;
            }

            s_Originals.Clear();
            s_Root = null;
            s_Enabled = false;

            if (s_DebugMaterial != null)
            {
                Object.DestroyImmediate(s_DebugMaterial);
                s_DebugMaterial = null;
            }

            SceneView.RepaintAll();
        }

        static void ApplyMode()
        {
            if (s_DebugMaterial != null)
                s_DebugMaterial.SetFloat("_Mode", VertexPaintSettings.DebugViewMode);
        }

        static void OnPlayModeChanged(PlayModeStateChange state)
        {
            if (state == PlayModeStateChange.ExitingEditMode || state == PlayModeStateChange.ExitingPlayMode)
                RestoreAll();
        }
    }
}
