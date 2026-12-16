using System.Collections.Generic;
using UnityEngine;

namespace VertexPaintTool
{
    internal struct PaintBrushParameters
    {
        public VertexPaintMode Mode;
        public float Radius;
        public float Strength;
        public float Flow;
        public float Hardness;
        public bool FrontFacesOnly;
        public bool Exclusive;

        public float FaceAngleLimit;
    }

    internal static class PaintBrush
    {
        const float kMinAmount = 1f / 255f;

        public static int Apply(
            in PaintBrushParameters parameters,
            Color32[] colors,
            List<int> candidates,
            Vector3[] worldPositions,
            Vector3[] worldNormals,
            Vector3 center,
            Vector3 referenceNormal,
            Vector3 viewDirection)
        {
            if (colors == null || candidates == null || candidates.Count == 0)
                return 0;

            float radius = Mathf.Max(parameters.Radius, 1e-5f);
            float coreRadius = radius * Mathf.Clamp01(parameters.Hardness);
            int channel = VertexPaintUtility.ChannelIndex(parameters.Mode);
            float strength = Mathf.Clamp01(parameters.Strength);
            float flow = Mathf.Clamp01(parameters.Flow);

            if (strength <= 0f || flow <= 0f)
                return 0;

            viewDirection = viewDirection.sqrMagnitude > 1e-8f ? viewDirection.normalized : Vector3.forward;

            bool useAngleLimit = parameters.FaceAngleLimit < 179.5f && parameters.FaceAngleLimit > 0f;
            float minNormalDot = -1f;

            if (useAngleLimit)
            {
                referenceNormal = referenceNormal.sqrMagnitude > 1e-8f ? referenceNormal.normalized : Vector3.zero;
                useAngleLimit = referenceNormal.sqrMagnitude > 1e-8f;
                minNormalDot = Mathf.Cos(Mathf.Clamp(parameters.FaceAngleLimit, 0.5f, 180f) * Mathf.Deg2Rad);
            }

            int changed = 0;

            for (int c = 0; c < candidates.Count; c++)
            {
                int index = candidates[c];
                if ((uint)index >= (uint)colors.Length)
                    continue;

                Vector3 position = worldPositions[index];
                float distance = Vector3.Distance(position, center);
                if (distance > radius)
                    continue;

                if (parameters.FrontFacesOnly && worldNormals != null && index < worldNormals.Length)
                {
                    if (Vector3.Dot(worldNormals[index], viewDirection) > 0f)
                        continue;
                }

                if (useAngleLimit && worldNormals != null && index < worldNormals.Length)
                {
                    Vector3 vertexNormal = worldNormals[index];

                    if (vertexNormal.sqrMagnitude > 1e-8f &&
                        Vector3.Dot(vertexNormal, referenceNormal) < minNormalDot)
                        continue;
                }

                float t = Mathf.InverseLerp(coreRadius, radius, distance);
                float weight = 1f - Mathf.SmoothStep(0f, 1f, t);
                float amount = weight * strength * flow;

                if (amount <= 0f)
                    continue;

                amount = Mathf.Clamp01(Mathf.Max(amount, kMinAmount));

                Color32 current = colors[index];
                float r = current.r / 255f;
                float g = current.g / 255f;
                float b = current.b / 255f;

                if (channel < 0)
                {
                    float keep = 1f - amount;
                    r *= keep;
                    g *= keep;
                    b *= keep;
                }
                else
                {
                    if (channel == 0)
                        r = Mathf.Min(1f, r + amount);
                    else if (channel == 1)
                        g = Mathf.Min(1f, g + amount);
                    else
                        b = Mathf.Min(1f, b + amount);

                    if (parameters.Exclusive)
                    {
                        float keep = 1f - amount;
                        if (channel != 0) r *= keep;
                        if (channel != 1) g *= keep;
                        if (channel != 2) b *= keep;
                    }
                }

                Color32 next = new Color32(
                    (byte)Mathf.RoundToInt(Mathf.Clamp01(r) * 255f),
                    (byte)Mathf.RoundToInt(Mathf.Clamp01(g) * 255f),
                    (byte)Mathf.RoundToInt(Mathf.Clamp01(b) * 255f),
                    255);

                if (next.r == current.r && next.g == current.g && next.b == current.b)
                    continue;

                colors[index] = next;
                changed++;
            }

            return changed;
        }
    }
}
