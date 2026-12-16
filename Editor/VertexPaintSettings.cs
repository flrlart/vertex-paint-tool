using UnityEditor;
using UnityEngine;

namespace VertexPaintTool
{
    [System.Serializable]
    internal sealed class VertexPaintBrushSettings
    {
        public VertexPaintMode Mode = VertexPaintMode.Red;
        public float Radius = 0.35f;
        public float Strength = 0.5f;
        public float Flow = 0.35f;
        public float Hardness = 0.25f;
        public bool FrontFacesOnly = true;
        public bool Exclusive = true;

        public float FaceAngleLimit = 90f;
    }

    internal static class VertexPaintSettings
    {
        const string kPrefix = "VertexPaintTool.";

        public static readonly VertexPaintBrushSettings Brush = new VertexPaintBrushSettings();

        public static bool PaintEnabled;
        public static bool DebugPreview;
        public static bool AutoSaveAsset = true;
        public static int DebugViewMode;

        static bool s_Loaded;

        public static void Load()
        {
            if (s_Loaded)
                return;
            s_Loaded = true;

            Brush.Mode = (VertexPaintMode)EditorPrefs.GetInt(kPrefix + "Mode", (int)Brush.Mode);
            Brush.Radius = EditorPrefs.GetFloat(kPrefix + "Radius", Brush.Radius);
            Brush.Strength = EditorPrefs.GetFloat(kPrefix + "Strength", Brush.Strength);
            Brush.Flow = EditorPrefs.GetFloat(kPrefix + "Flow", Brush.Flow);
            Brush.Hardness = EditorPrefs.GetFloat(kPrefix + "Hardness", Brush.Hardness);
            Brush.FrontFacesOnly = EditorPrefs.GetBool(kPrefix + "FrontFaces", Brush.FrontFacesOnly);
            Brush.Exclusive = EditorPrefs.GetBool(kPrefix + "Exclusive", Brush.Exclusive);
            Brush.FaceAngleLimit = EditorPrefs.GetFloat(kPrefix + "FaceAngle", Brush.FaceAngleLimit);

            PaintEnabled = EditorPrefs.GetBool(kPrefix + "PaintEnabled", PaintEnabled);
            AutoSaveAsset = EditorPrefs.GetBool(kPrefix + "AutoSave", AutoSaveAsset);
            DebugViewMode = EditorPrefs.GetInt(kPrefix + "DebugView", DebugViewMode);

            Brush.Radius = Mathf.Max(0.001f, Brush.Radius);
        }

        public static void Save()
        {
            EditorPrefs.SetInt(kPrefix + "Mode", (int)Brush.Mode);
            EditorPrefs.SetFloat(kPrefix + "Radius", Brush.Radius);
            EditorPrefs.SetFloat(kPrefix + "Strength", Brush.Strength);
            EditorPrefs.SetFloat(kPrefix + "Flow", Brush.Flow);
            EditorPrefs.SetFloat(kPrefix + "Hardness", Brush.Hardness);
            EditorPrefs.SetBool(kPrefix + "FrontFaces", Brush.FrontFacesOnly);
            EditorPrefs.SetBool(kPrefix + "Exclusive", Brush.Exclusive);
            EditorPrefs.SetFloat(kPrefix + "FaceAngle", Brush.FaceAngleLimit);

            EditorPrefs.SetBool(kPrefix + "PaintEnabled", PaintEnabled);
            EditorPrefs.SetBool(kPrefix + "AutoSave", AutoSaveAsset);
            EditorPrefs.SetInt(kPrefix + "DebugView", DebugViewMode);
        }
    }
}
