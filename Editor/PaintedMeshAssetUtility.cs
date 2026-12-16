using System.IO;
using UnityEditor;
using UnityEngine;

namespace VertexPaintTool
{
    internal static class PaintedMeshAssetUtility
    {
        public const string RootFolder = "Assets/VertexPaintTool";
        public const string PaintedFolder = RootFolder + "/PaintedMeshes";

        public static bool EnsureFolder()
        {
            if (!AssetDatabase.IsValidFolder(RootFolder))
                AssetDatabase.CreateFolder("Assets", "VertexPaintTool");

            if (!AssetDatabase.IsValidFolder(PaintedFolder))
                AssetDatabase.CreateFolder(RootFolder, "PaintedMeshes");

            return AssetDatabase.IsValidFolder(PaintedFolder);
        }

        public static Mesh CreatePaintedMeshAsset(Mesh source)
        {
            if (source == null)
                return null;

            EnsureFolder();

            var mesh = Object.Instantiate(source);
            mesh.name = SanitizeFileName(source.name) + "_painted";

            string path = AssetDatabase.GenerateUniqueAssetPath($"{PaintedFolder}/{mesh.name}.asset");
            AssetDatabase.CreateAsset(mesh, path);
            AssetDatabase.SaveAssetIfDirty(mesh);

            return mesh;
        }

        public static bool IsUsableAsset(Mesh painted, Mesh source)
        {
            if (painted == null || source == null)
                return false;

            if (painted.vertexCount != source.vertexCount)
                return false;

            return AssetDatabase.Contains(painted);
        }

        public static void Save(Mesh mesh)
        {
            if (mesh == null)
                return;

            EditorUtility.SetDirty(mesh);
            AssetDatabase.SaveAssetIfDirty(mesh);
        }

        public static bool IsPaintedMeshShared(VertexPaintData data, Mesh painted)
        {
            if (data == null || painted == null)
                return false;

            var components = Object.FindObjectsByType<VertexPaintData>(FindObjectsInactive.Include);
            foreach (var other in components)
            {
                if (other != null && other != data && other.PaintedMesh == painted)
                    return true;
            }

            return false;
        }

        public static bool ConvertToBaked(VertexPaintData data)
        {
            if (data == null || data.SourceMesh == null)
                return false;

            var painted = data.PaintedMesh;
            if (!IsUsableAsset(painted, data.SourceMesh))
            {
                painted = CreatePaintedMeshAsset(data.SourceMesh);
                if (painted == null)
                    return false;
                data.SetPaintedMesh(painted);
            }

            data.SetStorageMode(VertexPaintData.StorageMode.BakedAsset);
            data.ApplyToMesh();
            EditorUtility.SetDirty(data);
            return true;
        }

        public static void RestoreSourceMesh(VertexPaintData data)
        {
            if (data == null)
                return;

            var filter = data.GetComponent<MeshFilter>();
            if (filter != null && data.SourceMesh != null && filter.sharedMesh != data.SourceMesh)
            {
                Undo.RecordObject(filter, "Restore Source Mesh");
                filter.sharedMesh = data.SourceMesh;
                EditorUtility.SetDirty(filter);
            }
        }

        static string SanitizeFileName(string name)
        {
            if (string.IsNullOrEmpty(name))
                return "Mesh";

            foreach (char invalid in Path.GetInvalidFileNameChars())
                name = name.Replace(invalid, '_');

            return name;
        }
    }
}
