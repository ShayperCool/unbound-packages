Shader "Hidden/Universal Render Pipeline/Terrain/Lit (Base Pass)"
{
    Properties
    {
        _MainTex ("Base (RGB) Smoothness (A)", 2D) = "white" {}
        _MetallicTex ("Metallic (R)", 2D) = "black" {}
        _TerrainHolesTexture ("Holes", 2D) = "white" {}
    }
    SubShader
    {
        Tags { "Queue" = "Geometry-100" "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" }

        Pass
        {
            Name "TerrainBaseLit"
            Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma vertex BaseVert
            #pragma fragment BaseFrag
            #pragma multi_compile_instancing
            #pragma instancing_options assumeuniformscaling nomatrices nolightprobe nolightmap
            #pragma multi_compile_fog
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile _ _SHADOWS_SOFT
            #pragma multi_compile _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile _ _REFLECTION_PROBE_BLENDING
            #pragma multi_compile _ LIGHTMAP_ON
            #pragma multi_compile _ DIRLIGHTMAP_COMBINED
            #pragma shader_feature_local _ALPHATEST_ON
            #include "Packages/com.unity.render-pipelines.universal/Shaders/Terrain/TerrainLitInput.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
            TEXTURE2D(_MetallicTex); SAMPLER(sampler_MetallicTex);

            struct BaseIn
            {
                float4 pos : POSITION;
                float3 norm : NORMAL;
                float2 uv : TEXCOORD0;
            #if defined(UNBOUND_TERRAIN_MANUAL_INSTANCE_ID)
                uint instanceID : SV_InstanceID;
            #endif
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };
            struct BaseOut { float4 posCS : SV_POSITION; float2 uv : TEXCOORD0; float3 posWS : TEXCOORD1; float3 normWS : TEXCOORD2; float2 lmUV : TEXCOORD3; half fog : TEXCOORD4; UNITY_VERTEX_INPUT_INSTANCE_ID };

            BaseOut BaseVert(BaseIn v)
            {
                BaseOut o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_TRANSFER_INSTANCE_ID(v, o);
                float3 p = v.pos.xyz; float3 n = v.norm; float2 uv = v.uv;
            #if defined(UNBOUND_TERRAIN_MANUAL_INSTANCE_ID)
                uint instId = v.instanceID;
            #else
                uint instId = 0;
            #endif
                ApplyTerrainInstancingVertex(p, n, uv, instId);
                VertexPositionInputs pi = GetVertexPositionInputs(p);
                o.posCS = pi.positionCS;
                o.posWS = pi.positionWS;
                o.normWS = TransformObjectToWorldNormal(n);
                o.uv = uv;
                o.lmUV = uv * unity_LightmapST.xy + unity_LightmapST.zw;
                o.fog = (half)ComputeFogFactorZ0ToFar(max(0.0, -pi.positionVS.z));
                return o;
            }

            half4 BaseFrag(BaseOut i) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i);
                #ifdef _ALPHATEST_ON
                    half hole = SAMPLE_TEXTURE2D(_TerrainHolesTexture, sampler_TerrainHolesTexture, i.uv).r;
                    clip(hole - 0.5h);
                #endif
                half4 baseSample = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv);
                half met = SAMPLE_TEXTURE2D(_MetallicTex, sampler_MetallicTex, i.uv).r;
                SurfaceData s;
                s.albedo = baseSample.rgb; s.specular = 0; s.metallic = met; s.smoothness = baseSample.a;
                s.normalTS = half3(0,0,1); s.emission = 0; s.occlusion = 1; s.alpha = 1; s.clearCoatMask = 0; s.clearCoatSmoothness = 0;
                half3 nWS = NormalizeNormalPerPixel((half3)i.normWS);
                InputData id;
                id.positionWS = i.posWS; id.positionCS = i.posCS; id.normalWS = nWS;
                id.viewDirectionWS = GetWorldSpaceNormalizeViewDir(i.posWS);
                id.shadowCoord = TransformWorldToShadowCoord(i.posWS);
                id.fogCoord = i.fog; id.vertexLighting = 0; id.bakedGI = SampleLightmap(i.lmUV, nWS);
                id.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.posCS);
                id.shadowMask = 1; id.tangentToWorld = half3x3(half3(1,0,0), half3(0,1,0), nWS);
                half4 c = UniversalFragmentPBR(id, s);
                c.rgb = MixFog(c.rgb, id.fogCoord);
                return half4(c.rgb, 1.0h);
            }
            ENDHLSL
        }

        Pass
        {
            Name "GBuffer"
            Tags { "LightMode" = "UniversalGBuffer" }
            HLSLPROGRAM
            #pragma vertex BaseGBufVert
            #pragma fragment BaseGBufFrag
            #pragma multi_compile_instancing
            #pragma instancing_options assumeuniformscaling nomatrices nolightprobe nolightmap
            #pragma multi_compile _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile _ _GBUFFER_NORMALS_OCT
            #pragma multi_compile _ _REFLECTION_PROBE_BLENDING
            #pragma multi_compile _ LIGHTMAP_ON
            #pragma multi_compile _ DIRLIGHTMAP_COMBINED
            #pragma shader_feature_local _ALPHATEST_ON
            #include "Packages/com.unity.render-pipelines.universal/Shaders/Terrain/TerrainLitInput.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/UnityGBuffer.hlsl"

            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
            TEXTURE2D(_MetallicTex); SAMPLER(sampler_MetallicTex);

            struct BaseIn
            {
                float4 pos : POSITION;
                float3 norm : NORMAL;
                float2 uv : TEXCOORD0;
            #if defined(UNBOUND_TERRAIN_MANUAL_INSTANCE_ID)
                uint instanceID : SV_InstanceID;
            #endif
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };
            struct BaseOut { float4 posCS : SV_POSITION; float2 uv : TEXCOORD0; float3 posWS : TEXCOORD1; float3 normWS : TEXCOORD2; float2 lmUV : TEXCOORD3; UNITY_VERTEX_INPUT_INSTANCE_ID };

            BaseOut BaseGBufVert(BaseIn v)
            {
                BaseOut o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_TRANSFER_INSTANCE_ID(v, o);
                float3 p = v.pos.xyz; float3 n = v.norm; float2 uv = v.uv;
            #if defined(UNBOUND_TERRAIN_MANUAL_INSTANCE_ID)
                uint instId = v.instanceID;
            #else
                uint instId = 0;
            #endif
                ApplyTerrainInstancingVertex(p, n, uv, instId);
                VertexPositionInputs pi = GetVertexPositionInputs(p);
                o.posCS = pi.positionCS;
                o.posWS = pi.positionWS;
                o.normWS = TransformObjectToWorldNormal(n);
                o.uv = uv;
                o.lmUV = uv * unity_LightmapST.xy + unity_LightmapST.zw;
                return o;
            }

            FragmentOutput BaseGBufFrag(BaseOut i)
            {
                UNITY_SETUP_INSTANCE_ID(i);
                #ifdef _ALPHATEST_ON
                    half hole = SAMPLE_TEXTURE2D(_TerrainHolesTexture, sampler_TerrainHolesTexture, i.uv).r;
                    clip(hole - 0.5h);
                #endif
                half4 baseSample = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv);
                half met = SAMPLE_TEXTURE2D(_MetallicTex, sampler_MetallicTex, i.uv).r;
                SurfaceData s;
                s.albedo = baseSample.rgb; s.specular = 0; s.metallic = met; s.smoothness = baseSample.a;
                s.normalTS = half3(0,0,1); s.emission = 0; s.occlusion = 1; s.alpha = 1; s.clearCoatMask = 0; s.clearCoatSmoothness = 0;
                half3 nWS = NormalizeNormalPerPixel((half3)i.normWS);
                InputData id;
                id.positionWS = i.posWS; id.positionCS = i.posCS; id.normalWS = nWS;
                id.viewDirectionWS = GetWorldSpaceNormalizeViewDir(i.posWS);
                id.shadowCoord = TransformWorldToShadowCoord(i.posWS);
                id.fogCoord = 0; id.vertexLighting = 0; id.bakedGI = SampleLightmap(i.lmUV, nWS);
                id.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.posCS);
                id.shadowMask = 1; id.tangentToWorld = half3x3(half3(1,0,0), half3(0,1,0), nWS);
                return UniversalFragmentGBuffer(id, s);
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }
            ZWrite On ColorMask 0
            HLSLPROGRAM
            #pragma vertex TerrainShadowVert
            #pragma fragment TerrainShadowFrag
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #pragma multi_compile_instancing
            #pragma instancing_options assumeuniformscaling nomatrices nolightprobe nolightmap
            #pragma shader_feature_local _ALPHATEST_ON
            #include "Packages/com.unity.render-pipelines.universal/Shaders/Terrain/TerrainLitPasses.hlsl"
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ZWrite On ColorMask 0
            HLSLPROGRAM
            #pragma vertex TerrainVertexCommon
            #pragma fragment TerrainDepthFrag
            #pragma multi_compile_instancing
            #pragma instancing_options assumeuniformscaling nomatrices nolightprobe nolightmap
            #pragma shader_feature_local _ALPHATEST_ON
            #include "Packages/com.unity.render-pipelines.universal/Shaders/Terrain/TerrainLitPasses.hlsl"
            ENDHLSL
        }
    }
    FallBack "Hidden/Universal Render Pipeline/FallbackError"
}
