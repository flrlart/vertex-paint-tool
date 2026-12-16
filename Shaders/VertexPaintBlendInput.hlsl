#ifndef VERTEX_PAINT_BLEND_INPUT_INCLUDED
#define VERTEX_PAINT_BLEND_INPUT_INCLUDED


#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include "Packages/com.unity.render-pipelines.core/ShaderLibrary/CommonMaterial.hlsl"

CBUFFER_START(UnityPerMaterial)
    float4 _BaseMap_ST;
    half4 _BaseColor;
    half _BaseNormalScale;
    half _BaseMetallic;
    half _BaseSmoothness;
    half _OcclusionStrength;

    float4 _RedMap_ST;
    half4 _RedColor;
    half _RedNormalScale;
    half _RedMetallic;
    half _RedSmoothness;
    half _RedAlbedoOn;
    half _RedNormalOn;
    half _RedMaskOn;

    float4 _BlueMap_ST;
    half4 _BlueColor;
    half _BlueNormalScale;
    half _BlueMetallic;
    half _BlueSmoothness;
    half _BlueAlbedoOn;
    half _BlueNormalOn;
    half _BlueMaskOn;

    float4 _GreenMap_ST;
    half4 _GreenColor;
    half _GreenNormalScale;
    half _GreenMetallic;
    half _GreenSmoothness;
    half _GreenAlbedoOn;
    half _GreenNormalOn;
    half _GreenMaskOn;

    half _BlendSharpness;
    half _DebugView;
CBUFFER_END

TEXTURE2D(_BaseMap);        SAMPLER(sampler_BaseMap);
TEXTURE2D(_BaseNormalMap);  SAMPLER(sampler_BaseNormalMap);
TEXTURE2D(_BaseMaskMap);    SAMPLER(sampler_BaseMaskMap);

TEXTURE2D(_RedMap);         SAMPLER(sampler_RedMap);
TEXTURE2D(_RedNormalMap);   SAMPLER(sampler_RedNormalMap);
TEXTURE2D(_RedMaskMap);     SAMPLER(sampler_RedMaskMap);

TEXTURE2D(_BlueMap);        SAMPLER(sampler_BlueMap);
TEXTURE2D(_BlueNormalMap);  SAMPLER(sampler_BlueNormalMap);
TEXTURE2D(_BlueMaskMap);    SAMPLER(sampler_BlueMaskMap);

TEXTURE2D(_GreenMap);       SAMPLER(sampler_GreenMap);
TEXTURE2D(_GreenNormalMap); SAMPLER(sampler_GreenNormalMap);
TEXTURE2D(_GreenMaskMap);   SAMPLER(sampler_GreenMaskMap);

struct VPLayerData
{
    half3 albedo;
    half3 normalTS;
    half metallic;
    half smoothness;
    half occlusion;
};

inline VPLayerData VPSampleBaseLayer(float2 uv)
{
    VPLayerData data;

    data.albedo = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, uv).rgb * _BaseColor.rgb;
    data.normalTS = UnpackNormalScale(SAMPLE_TEXTURE2D(_BaseNormalMap, sampler_BaseNormalMap, uv), _BaseNormalScale);

    half4 mask = SAMPLE_TEXTURE2D(_BaseMaskMap, sampler_BaseMaskMap, uv);
    data.metallic = mask.r * _BaseMetallic;
    data.smoothness = mask.a * _BaseSmoothness;
    data.occlusion = mask.g;

    return data;
}

#define VP_SAMPLE_LAYER(data, uv, MAP, NORMALMAP, MASKMAP, TINT, NORMSCALE, METAL, SMOOTH, ALBEDO_ON, NORMAL_ON, MASK_ON) \
    if ((ALBEDO_ON) > 0.5h) \
        (data).albedo = SAMPLE_TEXTURE2D(MAP, sampler##MAP, uv).rgb * (TINT).rgb; \
    if ((NORMAL_ON) > 0.5h) \
        (data).normalTS = UnpackNormalScale(SAMPLE_TEXTURE2D(NORMALMAP, sampler##NORMALMAP, uv), (NORMSCALE)); \
    if ((MASK_ON) > 0.5h) \
    { \
        half4 vpLayerMask = SAMPLE_TEXTURE2D(MASKMAP, sampler##MASKMAP, uv); \
        (data).metallic = vpLayerMask.r * (METAL); \
        (data).smoothness = vpLayerMask.a * (SMOOTH); \
        (data).occlusion = vpLayerMask.g; \
    }

inline half4 VPComputeWeights(half3 vertexColor, half sharpness)
{
    half3 zones = saturate(vertexColor);
    half baseWeight = saturate(1.0h - min(zones.r + zones.g + zones.b, 1.0h));

    half sharp = max(sharpness, 0.01h);
    zones = pow(zones, sharp);
    baseWeight = pow(baseWeight, sharp);

    half total = max(zones.r + zones.g + zones.b + baseWeight, 1e-5h);
    return half4(zones.r, zones.g, zones.b, baseWeight) / total;
}

inline void VPAccumulate(inout VPLayerData accumulator, VPLayerData source, half weight)
{
    accumulator.albedo += source.albedo * weight;
    accumulator.normalTS += source.normalTS * weight;
    accumulator.metallic += source.metallic * weight;
    accumulator.smoothness += source.smoothness * weight;
    accumulator.occlusion += source.occlusion * weight;
}

inline void VPFinalize(inout VPLayerData data)
{
    data.normalTS = normalize(data.normalTS);
    data.albedo = max(data.albedo, half3(0.0h, 0.0h, 0.0h));
    data.metallic = saturate(data.metallic);
    data.smoothness = saturate(data.smoothness);
    data.occlusion = saturate(data.occlusion);
}

inline half3 VPDebugColor(half debugView, half4 vertexColor, half4 weights)
{
    if (debugView < 1.5h) return vertexColor.rgb;
    if (debugView < 2.5h) return weights.r.xxx;
    if (debugView < 3.5h) return weights.b.xxx;
    if (debugView < 4.5h) return weights.g.xxx;
    return weights.a.xxx;
}

#endif
