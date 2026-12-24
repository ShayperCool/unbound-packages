// MIT License - Permanent regression shader verifying URP 17 ShaderLibrary HLSL includes compile and render.
Shader "Hidden/UnboundTests/UrpHlslIncludeLibraryRegression"
{
    Properties
    {
        _BaseColor ("Base Color", Color) = (0.15, 0.45, 0.9, 1.0)
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }

        Pass
        {
            Name "LibraryForward"
            Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma vertex LibVert
            #pragma fragment LibFrag
            #pragma multi_compile _ _FORWARD_PLUS
            #pragma multi_compile _ _DBUFFER_MRT3
            #pragma multi_compile _ _LIGHT_COOKIES
            #pragma multi_compile _ _LIGHT_LAYERS
            #pragma multi_compile _ LOD_FADE_CROSSFADE
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DOTS.hlsl"
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/ProbeVolumeVariants.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Version.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Clustering.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DBuffer.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DecalInput.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareRenderingLayerTexture.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/LODCrossFade.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/MotionVectorsCommon.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/NormalReconstruction.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/RenderingLayers.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/SSAO.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/ShaderTypes.cs.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/SixWayLighting.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/UnityTypes.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Unlit.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Debug/Debugging3D.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/LightCookie/LightCookie.hlsl"

            #if !VERSION_GREATER_EQUAL(11, 0)
                #error Expected Core RP Version.hlsl VERSION_GREATER_EQUAL(11, 0) to evaluate true for URP 17
            #endif
            #if !VERSION_EQUAL(17, 0) || VERSION_EQUAL(17, 1)
                #error Expected Core RP Version.hlsl VERSION_EQUAL boundary checks to match 17.0
            #endif
            #if !VERSION_GREATER(16, 9) || VERSION_GREATER(17, 0)
                #error Expected Core RP Version.hlsl VERSION_GREATER boundary checks to match 17.0
            #endif
            #if !VERSION_GREATER_EQUAL(17, 0) || VERSION_GREATER_EQUAL(17, 1)
                #error Expected Core RP Version.hlsl VERSION_GREATER_EQUAL boundary checks to match 17.0
            #endif
            #if !VERSION_LOWER(17, 1) || VERSION_LOWER(17, 0)
                #error Expected Core RP Version.hlsl VERSION_LOWER boundary checks to match 17.0
            #endif
            #if !VERSION_LOWER_EQUAL(17, 0) || VERSION_LOWER_EQUAL(16, 9)
                #error Expected Core RP Version.hlsl VERSION_LOWER_EQUAL boundary checks to match 17.0
            #endif
            #if VERSION_GREATER_EQUAL(11, 0) && !defined(UNITY_SHADER_VARIABLES_FUNCTIONS_DEPRECATED_INCLUDED)
                #error Expected URP ShaderVariablesFunctions.hlsl to include ShaderVariablesFunctions.deprecated.hlsl
            #endif

            struct Attr
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
            };

            struct Vary
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS   : TEXCOORD1;
                float4 screenPos  : TEXCOORD2;
                float4 grabPos    : TEXCOORD3;
            };

            Vary LibVert(Attr input)
            {
                Vary output;
                VertexPositionInputs pi = GetVertexPositionInputs(input.positionOS.xyz);
                output.positionCS = pi.positionCS;
                output.positionWS = pi.positionWS;
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.screenPos = ComputeScreenPos(pi.positionCS);
                output.grabPos = ComputeGrabScreenPos(pi.positionCS);
                return output;
            }

            half4 LibFrag(Vary input) : SV_Target
            {
                LODFadeCrossFade(input.positionCS);
                float2 uv = GetNormalizedScreenSpaceUV(input.positionCS);
                ClusterIterator it = ClusterInit(uv, input.positionWS, 0);
                uint lightIdx;
                half clusterPulse = ClusterNext(it, lightIdx) ? 0.05h : 0.0h;

                half3 cookie = SampleMainLightCookie(input.positionWS);
                half layerGain = IsMatchingLightLayer(DEFAULT_LIGHT_LAYERS, GetMeshRenderingLayerDefault()) ? 1.0h : 0.0h;
                half3 nWS = NormalizeNormalPerPixel((half3)input.normalWS);
                Light mainLight = GetMainLight();
                half3 diff = LightingLambert(mainLight.color, mainLight.direction, nWS);

                SurfaceData s;
                s.albedo = _BaseColor.rgb * cookie * layerGain;
                s.specular = half3(0.0h, 0.0h, 0.0h);
                s.metallic = 0.0h;
                s.smoothness = 0.5h;
                s.normalTS = half3(0.0h, 0.0h, 1.0h);
                s.emission = half3(clusterPulse, clusterPulse, clusterPulse);
                s.occlusion = 1.0h;
                s.alpha = 1.0h;
                s.clearCoatMask = 0.0h;
                s.clearCoatSmoothness = 0.0h;

                InputData id;
                id.positionWS = input.positionWS;
                id.positionCS = input.positionCS;
                id.normalWS = nWS;
                id.viewDirectionWS = GetWorldSpaceNormalizeViewDir(input.positionWS);
                id.shadowCoord = TransformWorldToShadowCoord(input.positionWS);
                id.fogCoord = 0.0h;
                id.vertexLighting = half3(0.0h, 0.0h, 0.0h);
                id.bakedGI = half3(0.25h, 0.25h, 0.25h);
                id.normalizedScreenSpaceUV = uv;
                id.shadowMask = half4(1.0h, 1.0h, 1.0h, 1.0h);
                id.tangentToWorld = half3x3(1,0,0, 0,1,0, 0,0,1);
                ApplyDecalToSurfaceData(input.positionCS, s, id);

                half3 shaded = s.albedo * (diff + id.bakedGI) + s.emission;
                half spGuard = (input.screenPos.w > 0.0 && input.grabPos.w > 0.0) ? 1.0h : 0.0h;
                return half4(shaded * spGuard, 1.0h);
            }
            ENDHLSL
        }
        Pass
        {
            Name "MotionVectors"
            Tags { "LightMode" = "MotionVectors" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/ObjectMotionVectors.hlsl"
            ENDHLSL
        }
    }
    FallBack "Hidden/Universal Render Pipeline/FallbackError"
}
