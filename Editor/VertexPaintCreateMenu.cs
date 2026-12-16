using UnityEditor;
using UnityEngine;

namespace VertexPaintTool
{
    internal static class VertexPaintCreateMenu
    {
        const string kBlendShader = "VertexPaint/Blend (URP)";
        const string kDebugShader = "VertexPaint/Debug";

        [MenuItem("Assets/Create/Vertex Paint/Blend Material (URP)", false, 320)]
        static void CreateBlendMaterial()
        {
            CreateMaterial(kBlendShader, "Vertex Paint Blend");
        }

        [MenuItem("Assets/Create/Vertex Paint/Debug Material", false, 321)]
        static void CreateDebugMaterial()
        {
            CreateMaterial(kDebugShader, "Vertex Paint Debug");
        }

        static void CreateMaterial(string shaderName, string materialName)
        {
            Shader shader = Shader.Find(shaderName);
            if (shader == null)
            {
                Debug.LogError($"[Vertex Paint] Shader '{shaderName}' was not found.");
                return;
            }

            var material = new Material(shader) { name = materialName };
            string folder = CurrentFolder();
            string path = AssetDatabase.GenerateUniqueAssetPath($"{folder}/{materialName}.mat");

            AssetDatabase.CreateAsset(material, path);
            AssetDatabase.SaveAssetIfDirty(material);

            Selection.activeObject = material;
            EditorGUIUtility.PingObject(material);
        }

        static string CurrentFolder()
        {
            foreach (var obj in Selection.objects)
            {
                string path = AssetDatabase.GetAssetPath(obj);
                if (!string.IsNullOrEmpty(path) && AssetDatabase.IsValidFolder(path))
                    return path;
            }

            return "Assets";
        }
    }
}
