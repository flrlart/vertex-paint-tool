Shader "VertexPaint/Blend (URP)"
{
    Properties
    {
        [MainTexture] _BaseMap("Base Albedo", 2D) = "white" {}
        [MainColor] _BaseColor("Base Tint", Color) = (1, 1, 1, 1)
        [Normal][NoScaleOffset] _BaseNormalMap("Base Normal", 2D) = "bump" {}
        _BaseNormalScale("Base Normal Scale", Range(0, 2)) = 1
        [NoScaleOffset] _BaseMaskMap("Base Mask (R Metallic, G Occlusion, A Smoothness)", 2D) = "white" {}
        _BaseMetallic("Base Metallic", Range(0, 1)) = 0
        _BaseSmoothness("Base Smoothness", Range(0, 1)) = 0.5
        _OcclusionStrength("Occlusion Strength", Range(0, 1)) = 1

        [Header(Red Layer vertex color R)]
        _RedMap("Red Albedo", 2D) = "white" {}
        _RedColor("Red Tint", Color) = (1, 1, 1, 1)
        [Normal][NoScaleOffset] _RedNormalMap("Red Normal", 2D) = "bump" {}
        _RedNormalScale("Red Normal Scale", Range(0, 2)) = 1
        [NoScaleOffset] _RedMaskMap("Red Mask (R Metallic, G Occlusion, A Smoothness)", 2D) = "white" {}
        _RedMetallic("Red Metallic", Range(0, 1)) = 0.5
        _RedSmoothness("Red Smoothness", Range(0, 1)) = 0.5
        [ToggleUI] _RedAlbedoOn("Red: Own Albedo", Float) = 0
        [ToggleUI] _RedNormalOn("Red: Own Normal", Float) = 0
        [ToggleUI] _RedMaskOn("Red: Own Metallic/Smoothness", Float) = 0

        [Header(Blue Layer vertex color B)]
        _BlueMap("Blue Albedo", 2D) = "white" {}
        _BlueColor("Blue Tint", Color) = (1, 1, 1, 1)
        [Normal][NoScaleOffset] _BlueNormalMap("Blue Normal", 2D) = "bump" {}
        _BlueNormalScale("Blue Normal Scale", Range(0, 2)) = 1
        [NoScaleOffset] _BlueMaskMap("Blue Mask (R Metallic, G Occlusion, A Smoothness)", 2D) = "white" {}
        _BlueMetallic("Blue Metallic", Range(0, 1)) = 0.5
        _BlueSmoothness("Blue Smoothness", Range(0, 1)) = 0.5
        [ToggleUI] _BlueAlbedoOn("Blue: Own Albedo", Float) = 0
        [ToggleUI] _BlueNormalOn("Blue: Own Normal", Float) = 0
        [ToggleUI] _BlueMaskOn("Blue: Own Metallic/Smoothness", Float) = 0

        [Header(Green Layer vertex color G)]
        _GreenMap("Green Albedo", 2D) = "white" {}
        _GreenColor("Green Tint", Color) = (1, 1, 1, 1)
        [Normal][NoScaleOffset] _GreenNormalMap("Green Normal", 2D) = "bump" {}
        _GreenNormalScale("Green Normal Scale", Range(0, 2)) = 1
        [NoScaleOffset] _GreenMaskMap("Green Mask (R Metallic, G Occlusion, A Smoothness)", 2D) = "white" {}
        _GreenMetallic("Green Metallic", Range(0, 1)) = 0.5
        _GreenSmoothness("Green Smoothness", Range(0, 1)) = 0.5
        [ToggleUI] _GreenAlbedoOn("Green: Own Albedo", Float) = 0
        [ToggleUI] _GreenNormalOn("Green: Own Normal", Float) = 0
        [ToggleUI] _GreenMaskOn("Green: Own Metallic/Smoothness", Float) = 0

        [Header(Blending)]
        _BlendSharpness("Blend Sharpness", Range(0.05, 4)) = 1
        [Enum(Off, 0, VertexColor, 1, RedWeight, 2, BlueWeight, 3, GreenWeight, 4, BaseWeight, 5)] _DebugView("Debug View", Float) = 0

        [Enum(UnityEngine.Rendering.CullMode)] _Cull("Cull", Float) = 2
    }

    CustomEditor "VertexPaintTool.VertexPaintBlendShaderGUI"

    SubShader
    {
        Tags
        {
            "RenderType" = "Opaque"
            "RenderPipeline" = "UniversalPipeline"
            "UniversalMaterialType" = "Lit"
            "IgnoreProjector" = "True"
            "Queue" = "Geometry"
        }
        LOD 300

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }

            Blend One Zero
            ZWrite On
            Cull [_Cull]

            HLSLPROGRAM
            #pragma target 3.5

            #pragma vertex VPBlendVertex
            #pragma fragment VPBlendFragment

            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile _ EVALUATE_SH_MIXED EVALUATE_SH_VERTEX
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_BLENDING
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_BOX_PROJECTION
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile_fragment _ _SCREEN_SPACE_IRRADIANCE
            #pragma multi_compile_fragment _ _LIGHT_COOKIES
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP

            #pragma multi_compile _ LIGHTMAP_SHADOW_MIXING
            #pragma multi_compile _ SHADOWS_SHADOWMASK
            #pragma multi_compile _ DIRLIGHTMAP_COMBINED
            #pragma multi_compile _ LIGHTMAP_ON
            #pragma multi_compile _ DYNAMICLIGHTMAP_ON
            #pragma multi_compile _ USE_LEGACY_LIGHTMAPS
            #pragma multi_compile _ LOD_FADE_CROSSFADE
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Fog.hlsl"
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/ProbeVolumeVariants.hlsl"

            #pragma multi_compile_instancing

            #include "VertexPaintBlendInput.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            #if defined(LOD_FADE_CROSSFADE)
                #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/LODCrossFade.hlsl"
            #endif

            struct Attributes
            {
                float4 positionOS        : POSITION;
                float3 normalOS          : NORMAL;
                float4 tangentOS         : TANGENT;
                float2 texcoord          : TEXCOORD0;
                float2 staticLightmapUV  : TEXCOORD1;
                float2 dynamicLightmapUV : TEXCOORD2;
                half4  color             : COLOR;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float2 uv                       : TEXCOORD0;
                float3 positionWS               : TEXCOORD1;
                float3 normalWS                 : TEXCOORD2;
                half4  tangentWS                : TEXCOORD3;
                half4  color                    : TEXCOORD4;

                #ifdef _ADDITIONAL_LIGHTS_VERTEX
                half4 fogFactorAndVertexLight   : TEXCOORD5;
                #else
                half  fogFactor                 : TEXCOORD5;
                #endif

                #if defined(REQUIRES_VERTEX_SHADOW_COORD_INTERPOLATOR)
                float4 shadowCoord              : TEXCOORD6;
                #endif

                DECLARE_LIGHTMAP_OR_SH(staticLightmapUV, vertexSH, 7);

                #ifdef DYNAMICLIGHTMAP_ON
                float2 dynamicLightmapUV        : TEXCOORD8;
                #endif

                #ifdef USE_APV_PROBE_OCCLUSION
                float4 probeOcclusion           : TEXCOORD9;
                #endif

                float4 positionCS               : SV_POSITION;

                UNITY_VERTEX_INPUT_INSTANCE_ID
                UNITY_VERTEX_OUTPUT_STEREO
            };

            void VPInitializeInputData(Varyings input, half3 normalTS, out InputData inputData)
            {
                inputData = (InputData)0;

                inputData.positionWS = input.positionWS;
                inputData.positionCS = input.positionCS;

                half3 viewDirWS = GetWorldSpaceNormalizeViewDir(input.positionWS);
                half3 tangentWS = input.tangentWS.xyz;
                half3 normalWS = input.normalWS;

                if (dot(tangentWS, tangentWS) > 1e-6h)
                {
                    float3 bitangent = input.tangentWS.w * cross(normalWS, tangentWS);
                    half3x3 tangentToWorld = half3x3(tangentWS, bitangent, normalWS);
                    inputData.tangentToWorld = tangentToWorld;
                    inputData.normalWS = TransformTangentToWorld(normalTS, tangentToWorld);
                }
                else
                {
                    inputData.normalWS = normalWS;
                }

                inputData.normalWS = NormalizeNormalPerPixel(inputData.normalWS);
                inputData.viewDirectionWS = viewDirWS;

                #if defined(REQUIRES_VERTEX_SHADOW_COORD_INTERPOLATOR)
                inputData.shadowCoord = input.shadowCoord;
                #elif defined(MAIN_LIGHT_CALCULATE_SHADOWS)
                inputData.shadowCoord = TransformWorldToShadowCoord(input.positionWS);
                #else
                inputData.shadowCoord = float4(0, 0, 0, 0);
                #endif

                #ifdef _ADDITIONAL_LIGHTS_VERTEX
                inputData.fogCoord = InitializeInputDataFog(float4(input.positionWS, 1.0), input.fogFactorAndVertexLight.x);
                inputData.vertexLighting = input.fogFactorAndVertexLight.yzw;
                #else
                inputData.fogCoord = InitializeInputDataFog(float4(input.positionWS, 1.0), input.fogFactor);
                #endif

                inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(input.positionCS);
            }

            void VPInitializeBakedGIData(Varyings input, inout InputData inputData)
            {
                #if defined(_SCREEN_SPACE_IRRADIANCE)
                inputData.bakedGI = SAMPLE_GI(_ScreenSpaceIrradiance, input.positionCS.xy, inputData.normalWS);
                #elif defined(DYNAMICLIGHTMAP_ON)
                inputData.bakedGI = SAMPLE_GI(input.staticLightmapUV, input.dynamicLightmapUV, input.vertexSH, inputData.normalWS);
                inputData.shadowMask = SAMPLE_SHADOWMASK(input.staticLightmapUV);
                #elif !defined(LIGHTMAP_ON) && (defined(PROBE_VOLUMES_L1) || defined(PROBE_VOLUMES_L2))
                inputData.bakedGI = SAMPLE_GI(input.vertexSH,
                    GetAbsolutePositionWS(inputData.positionWS),
                    inputData.normalWS,
                    inputData.viewDirectionWS,
                    input.positionCS.xy,
                    input.probeOcclusion,
                    inputData.shadowMask);
                #else
                inputData.bakedGI = SAMPLE_GI(input.staticLightmapUV, input.vertexSH, inputData.normalWS);
                inputData.shadowMask = SAMPLE_SHADOWMASK(input.staticLightmapUV);
                #endif
            }

            Varyings VPBlendVertex(Attributes input)
            {
                Varyings output = (Varyings)0;

                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);

                VertexPositionInputs vertexInput = GetVertexPositionInputs(input.positionOS.xyz);
                VertexNormalInputs normalInput = GetVertexNormalInputs(input.normalOS, input.tangentOS);

                half3 vertexLight = VertexLighting(vertexInput.positionWS, normalInput.normalWS);

                half fogFactor = 0;
                #if !defined(_FOG_FRAGMENT)
                fogFactor = ComputeFogFactor(vertexInput.positionCS.z);
                #endif

                output.uv = input.texcoord;
                output.normalWS = normalInput.normalWS;

                real sign = input.tangentOS.w * GetOddNegativeScale();
                output.tangentWS = half4(normalInput.tangentWS.xyz, sign);

                output.color = input.color;

                OUTPUT_LIGHTMAP_UV(input.staticLightmapUV, unity_LightmapST, output.staticLightmapUV);
                #ifdef DYNAMICLIGHTMAP_ON
                output.dynamicLightmapUV = input.dynamicLightmapUV.xy * unity_DynamicLightmapST.xy + unity_DynamicLightmapST.zw;
                #endif

                OUTPUT_SH4(vertexInput.positionWS, output.normalWS.xyz, GetWorldSpaceNormalizeViewDir(vertexInput.positionWS), output.vertexSH, output.probeOcclusion);

                #ifdef _ADDITIONAL_LIGHTS_VERTEX
                output.fogFactorAndVertexLight = half4(fogFactor, vertexLight);
                #else
                output.fogFactor = fogFactor;
                #endif

                output.positionWS = vertexInput.positionWS;

                #if defined(REQUIRES_VERTEX_SHADOW_COORD_INTERPOLATOR)
                output.shadowCoord = GetShadowCoord(vertexInput);
                #endif

                output.positionCS = vertexInput.positionCS;

                return output;
            }

            void VPBlendFragment(Varyings input, out half4 outColor : SV_Target0)
            {
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);

                float2 uv = input.uv;
                float2 uvBase = uv * _BaseMap_ST.xy + _BaseMap_ST.zw;
                float2 uvRed = uv * _RedMap_ST.xy + _RedMap_ST.zw;
                float2 uvBlue = uv * _BlueMap_ST.xy + _BlueMap_ST.zw;
                float2 uvGreen = uv * _GreenMap_ST.xy + _GreenMap_ST.zw;

                VPLayerData baseLayer = VPSampleBaseLayer(uvBase);

                VPLayerData redLayer = baseLayer;
                VP_SAMPLE_LAYER(redLayer, uvRed, _RedMap, _RedNormalMap, _RedMaskMap, _RedColor,
                    _RedNormalScale, _RedMetallic, _RedSmoothness, _RedAlbedoOn, _RedNormalOn, _RedMaskOn);

                VPLayerData blueLayer = baseLayer;
                VP_SAMPLE_LAYER(blueLayer, uvBlue, _BlueMap, _BlueNormalMap, _BlueMaskMap, _BlueColor,
                    _BlueNormalScale, _BlueMetallic, _BlueSmoothness, _BlueAlbedoOn, _BlueNormalOn, _BlueMaskOn);

                VPLayerData greenLayer = baseLayer;
                VP_SAMPLE_LAYER(greenLayer, uvGreen, _GreenMap, _GreenNormalMap, _GreenMaskMap, _GreenColor,
                    _GreenNormalScale, _GreenMetallic, _GreenSmoothness, _GreenAlbedoOn, _GreenNormalOn, _GreenMaskOn);

                half4 weights = VPComputeWeights(input.color.rgb, _BlendSharpness);

                if (_DebugView > 0.5h)
                {
                    outColor = half4(VPDebugColor(_DebugView, input.color, weights), 1.0h);
                    return;
                }

                VPLayerData blended = (VPLayerData)0;
                VPAccumulate(blended, baseLayer, weights.a);
                VPAccumulate(blended, redLayer, weights.r);
                VPAccumulate(blended, blueLayer, weights.b);
                VPAccumulate(blended, greenLayer, weights.g);
                VPFinalize(blended);

                SurfaceData surfaceData = (SurfaceData)0;
                surfaceData.albedo = blended.albedo;
                surfaceData.specular = half3(0.0h, 0.0h, 0.0h);
                surfaceData.metallic = blended.metallic;
                surfaceData.smoothness = blended.smoothness;
                surfaceData.normalTS = blended.normalTS;
                surfaceData.emission = half3(0.0h, 0.0h, 0.0h);
                surfaceData.occlusion = LerpWhiteTo(blended.occlusion, _OcclusionStrength);
                surfaceData.alpha = 1.0h;
                surfaceData.clearCoatMask = 0.0h;
                surfaceData.clearCoatSmoothness = 0.0h;

                #ifdef LOD_FADE_CROSSFADE
                LODFadeCrossFade(input.positionCS);
                #endif

                InputData inputData;
                VPInitializeInputData(input, surfaceData.normalTS, inputData);
                VPInitializeBakedGIData(input, inputData);

                half4 color = UniversalFragmentPBR(inputData, surfaceData);
                color.rgb = MixFog(color.rgb, inputData.fogCoord);
                color.a = 1.0h;

                outColor = color;
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }

            ZWrite On
            ZTest LEqual
            ColorMask 0
            Cull [_Cull]

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex ShadowPassVertex
            #pragma fragment ShadowPassFragment

            #pragma multi_compile_instancing
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #pragma multi_compile _ LOD_FADE_CROSSFADE

            #include "VertexPaintBlendInput.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/Shaders/ShadowCasterPass.hlsl"
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }

            ZWrite On
            ColorMask R
            Cull [_Cull]

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex DepthOnlyVertex
            #pragma fragment DepthOnlyFragment

            #pragma multi_compile_instancing
            #pragma multi_compile _ LOD_FADE_CROSSFADE

            #include "VertexPaintBlendInput.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/Shaders/DepthOnlyPass.hlsl"
            ENDHLSL
        }

        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormals" }

            ZWrite On
            Cull [_Cull]

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex VPDepthNormalsVertex
            #pragma fragment VPDepthNormalsFragment

            #pragma multi_compile_instancing

            #include "VertexPaintBlendInput.hlsl"

            struct DepthNormalsAttributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct DepthNormalsVaryings
            {
                float4 positionCS : SV_POSITION;
                half3  normalWS   : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
                UNITY_VERTEX_OUTPUT_STEREO
            };

            DepthNormalsVaryings VPDepthNormalsVertex(DepthNormalsAttributes input)
            {
                DepthNormalsVaryings output = (DepthNormalsVaryings)0;

                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);

                VertexPositionInputs positionInputs = GetVertexPositionInputs(input.positionOS.xyz);
                output.positionCS = positionInputs.positionCS;
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);

                return output;
            }

            half4 VPDepthNormalsFragment(DepthNormalsVaryings input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);

                return half4(NormalizeNormalPerPixel(input.normalWS), 0.0h);
            }
            ENDHLSL
        }
    }

    FallBack "Hidden/Universal Render Pipeline/FallbackError"
}
