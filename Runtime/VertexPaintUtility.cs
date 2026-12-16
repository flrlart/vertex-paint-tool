using UnityEngine;

namespace VertexPaintTool
{
    public enum VertexPaintMode
    {
        Red = 0,
        Green = 1,
        Blue = 2,
        Erase = 3,
    }

    public static class VertexPaintUtility
    {
        public const int ZoneChannelCount = 3;

        public static int ChannelIndex(VertexPaintMode mode)
        {
            switch (mode)
            {
                case VertexPaintMode.Red: return 0;
                case VertexPaintMode.Green: return 1;
                case VertexPaintMode.Blue: return 2;
                default: return -1;
            }
        }

        public static Color32 ToZoneColor(VertexPaintMode mode)
        {
            switch (mode)
            {
                case VertexPaintMode.Red: return new Color32(255, 0, 0, 255);
                case VertexPaintMode.Green: return new Color32(0, 255, 0, 255);
                case VertexPaintMode.Blue: return new Color32(0, 0, 255, 255);
                default: return VertexPaintData.Unpainted;
            }
        }

        public static Color ModeColor(VertexPaintMode mode)
        {
            switch (mode)
            {
                case VertexPaintMode.Red: return new Color(1f, 0.25f, 0.25f);
                case VertexPaintMode.Green: return new Color(0.25f, 1f, 0.35f);
                case VertexPaintMode.Blue: return new Color(0.3f, 0.55f, 1f);
                default: return new Color(0.85f, 0.85f, 0.85f);
            }
        }

        public static int LayerIndex(VertexPaintMode mode)
        {
            switch (mode)
            {
                case VertexPaintMode.Red: return 1;
                case VertexPaintMode.Blue: return 2;
                case VertexPaintMode.Green: return 3;
                default: return 0;
            }
        }
    }
}
