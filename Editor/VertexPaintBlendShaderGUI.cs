using UnityEditor;
using UnityEngine;

namespace VertexPaintTool
{
    public sealed class VertexPaintBlendShaderGUI : ShaderGUI
    {
        static readonly string[] kLayerPrefixes = { "_Red", "_Blue", "_Green" };
        static readonly string[] kLayerLabels =
        {
            "Layer 1 - Red (vertex color R)",
            "Layer 2 - Blue (vertex color B)",
            "Layer 3 - Green (vertex color G)",
        };

        static readonly bool[] s_Foldouts = { true, false, false };

        public override void OnGUI(MaterialEditor materialEditor, MaterialProperty[] properties)
        {
            if (materialEditor == null || properties == null || properties.Length == 0)
                return;

            EditorGUILayout.HelpBox(
                "Vertex color zones: R = layer 1, B = layer 2, G = layer 3, black = base layer. " +
                "Anything a layer does not override is taken from the base layer.\n" +
                "The mesh must contain vertex colors (paint it with Tools > Vertex Paint Tool first): " +
                "a mesh without vertex colors is treated as white and shows an even mix of all layers.",
                MessageType.None);

            materialEditor.ShaderProperty(FindProperty("_BlendSharpness", properties), "Blend Sharpness");
            materialEditor.ShaderProperty(FindProperty("_DebugView", properties), "Debug View");
            materialEditor.ShaderProperty(FindProperty("_Cull", properties), "Cull");

            EditorGUILayout.Space();
            DrawBaseLayer(materialEditor, properties);

            for (int i = 0; i < kLayerPrefixes.Length; i++)
            {
                EditorGUILayout.Space();
                DrawLayer(materialEditor, properties, i, kLayerPrefixes[i], kLayerLabels[i]);
            }

            EditorGUILayout.Space();
            materialEditor.RenderQueueField();
        }

        void DrawBaseLayer(MaterialEditor materialEditor, MaterialProperty[] properties)
        {
            EditorGUILayout.LabelField("Base Layer (layer 0)", EditorStyles.boldLabel);

            using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
            {
                var map = FindProperty("_BaseMap", properties);
                var color = FindProperty("_BaseColor", properties);
                DrawAlbedo(materialEditor, map, color, "Base Albedo");
                materialEditor.TextureScaleOffsetProperty(map);

                materialEditor.TexturePropertySingleLine(
                    new GUIContent("Normal"), FindProperty("_BaseNormalMap", properties));
                materialEditor.ShaderProperty(FindProperty("_BaseNormalScale", properties), "Normal Scale");

                materialEditor.TexturePropertySingleLine(
                    new GUIContent("Mask (R Metallic, G Occlusion, A Smoothness)"),
                    FindProperty("_BaseMaskMap", properties));

                materialEditor.ShaderProperty(FindProperty("_BaseMetallic", properties), "Metallic");
                materialEditor.ShaderProperty(FindProperty("_BaseSmoothness", properties), "Smoothness");
                materialEditor.ShaderProperty(FindProperty("_OcclusionStrength", properties), "Occlusion Strength");
            }
        }

        void DrawLayer(MaterialEditor materialEditor, MaterialProperty[] properties, int index, string prefix, string label)
        {
            var map = FindProperty(prefix + "Map", properties);
            var color = FindProperty(prefix + "Color", properties);
            var normalMap = FindProperty(prefix + "NormalMap", properties);
            var normalScale = FindProperty(prefix + "NormalScale", properties);
            var maskMap = FindProperty(prefix + "MaskMap", properties);
            var metallic = FindProperty(prefix + "Metallic", properties);
            var smoothness = FindProperty(prefix + "Smoothness", properties);
            var albedoOn = FindProperty(prefix + "AlbedoOn", properties);
            var normalOn = FindProperty(prefix + "NormalOn", properties);
            var maskOn = FindProperty(prefix + "MaskOn", properties);

            s_Foldouts[index] = EditorGUILayout.Foldout(s_Foldouts[index], label, true);
            if (!s_Foldouts[index])
                return;

            using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
            {
                EditorGUI.BeginChangeCheck();
                DrawAlbedo(materialEditor, map, color, "Albedo");
                if (EditorGUI.EndChangeCheck() && albedoOn != null)
                    SetFlag(materialEditor, albedoOn, map.textureValue != null);

                materialEditor.TextureScaleOffsetProperty(map);

                DrawOwnToggle(materialEditor, albedoOn, "Use own Albedo");
                if (IsOff(albedoOn))
                    EditorGUILayout.LabelField("Albedo inherited from Base layer.", EditorStyles.miniLabel);

                EditorGUILayout.Space(2f);

                EditorGUI.BeginChangeCheck();
                materialEditor.TexturePropertySingleLine(new GUIContent("Normal"), normalMap);
                if (EditorGUI.EndChangeCheck() && normalOn != null)
                    SetFlag(materialEditor, normalOn, normalMap.textureValue != null);

                DrawOwnToggle(materialEditor, normalOn, "Use own Normal");
                if (IsOff(normalOn))
                    EditorGUILayout.LabelField("Normal inherited from Base layer.", EditorStyles.miniLabel);
                else
                    materialEditor.ShaderProperty(normalScale, "Normal Scale");

                EditorGUILayout.Space(2f);

                EditorGUI.BeginChangeCheck();
                materialEditor.TexturePropertySingleLine(new GUIContent("Mask (R Metallic, G Occlusion, A Smoothness)"), maskMap);
                if (EditorGUI.EndChangeCheck() && maskOn != null)
                    SetFlag(materialEditor, maskOn, maskMap.textureValue != null);

                DrawOwnToggle(materialEditor, maskOn, "Override Metallic / Smoothness");

                using (new EditorGUI.DisabledScope(!IsOn(maskOn)))
                {
                    materialEditor.ShaderProperty(metallic, "Metallic");
                    materialEditor.ShaderProperty(smoothness, "Smoothness");
                }

                if (!IsOn(maskOn))
                    EditorGUILayout.LabelField("Metallic / Smoothness / Occlusion inherited from Base layer.", EditorStyles.miniLabel);

                EditorGUILayout.Space(4f);
                if (GUILayout.Button("Copy maps from Base layer"))
                    CopyMapsFromBase(materialEditor, properties, prefix);
            }
        }

        static void DrawAlbedo(MaterialEditor materialEditor, MaterialProperty map, MaterialProperty color, string label)
        {
            MaterialEditor.BeginProperty(map);
            if (color != null)
                MaterialEditor.BeginProperty(color);

            materialEditor.TexturePropertySingleLine(new GUIContent(label), map, color);

            if (color != null)
                MaterialEditor.EndProperty();
            MaterialEditor.EndProperty();
        }

        static void DrawOwnToggle(MaterialEditor materialEditor, MaterialProperty flag, string label)
        {
            if (flag == null)
                return;

            bool value = flag.floatValue > 0.5f;
            EditorGUI.BeginChangeCheck();
            bool next = EditorGUILayout.Toggle(label, value);
            if (EditorGUI.EndChangeCheck())
                SetFlag(materialEditor, flag, next);
        }

        static void SetFlag(MaterialEditor materialEditor, MaterialProperty flag, bool value)
        {
            if (flag == null)
                return;

            materialEditor.RegisterPropertyChangeUndo("Vertex Paint Layer");
            flag.floatValue = value ? 1f : 0f;
        }

        static bool IsOn(MaterialProperty flag) => flag != null && flag.floatValue > 0.5f;

        static bool IsOff(MaterialProperty flag) => !IsOn(flag);

        void CopyMapsFromBase(MaterialEditor materialEditor, MaterialProperty[] properties, string prefix)
        {
            materialEditor.RegisterPropertyChangeUndo("Copy Base Layer Maps");

            var baseMap = FindProperty("_BaseMap", properties);
            var baseColor = FindProperty("_BaseColor", properties);
            var baseNormal = FindProperty("_BaseNormalMap", properties);
            var baseMask = FindProperty("_BaseMaskMap", properties);

            var map = FindProperty(prefix + "Map", properties);
            var color = FindProperty(prefix + "Color", properties);
            var normal = FindProperty(prefix + "NormalMap", properties);
            var mask = FindProperty(prefix + "MaskMap", properties);

            if (map != null) map.textureValue = baseMap != null ? baseMap.textureValue : null;
            if (color != null && baseColor != null) color.colorValue = baseColor.colorValue;
            if (normal != null) normal.textureValue = baseNormal != null ? baseNormal.textureValue : null;
            if (mask != null) mask.textureValue = baseMask != null ? baseMask.textureValue : null;

            SetFlag(prefix + "AlbedoOn", properties, map != null && map.textureValue != null);
            SetFlag(prefix + "NormalOn", properties, normal != null && normal.textureValue != null);
            SetFlag(prefix + "MaskOn", properties, mask != null && mask.textureValue != null);
        }

        static void SetFlag(string name, MaterialProperty[] properties, bool value)
        {
            var flag = FindProperty(name, properties);
            if (flag != null)
                flag.floatValue = value ? 1f : 0f;
        }
    }
}
