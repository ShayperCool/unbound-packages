Shader "Universal Render Pipeline/Nature/SpeedTree9_URP"
{
    Properties
    {
        _MainTex ("Albedo (RGB) Alpha (A)", 2D) = "white" {}
        _Color ("Color", Color) = (1, 1, 1, 1)
        _NormalMap ("Normal Map", 2D) = "bump" {}
        [Toggle] _NormalMapKwToggle ("Use Normal Map", Float) = 1.0
        _ExtraTex ("Extra (R=Smoothness, G=Metallic, B=AO)", 2D) = "white" {}
        [Toggle(EFFECT_EXTRA_TEX)] EFFECT_EXTRA_TEX ("Use Extra Tex", Float) = 1.0
        _Glossiness ("Smoothness", Range(0.0, 1.0)) = 0.5
        _Metallic ("Metallic", Range(0.0, 1.0)) = 0.0
        _SubsurfaceTex ("Subsurface Map", 2D) = "white" {}
        _SubsurfaceColor ("Subsurface Color", Color) = (1, 1, 1, 1)
        _SubsurfaceIndirect ("Subsurface Indirect", Range(0.0, 1.0)) = 0.25
        [Toggle] _SubsurfaceKwToggle ("Use Subsurface", Float) = 0.0
        _HueVariationColor ("Hue Variation Color", Color) = (1.0, 0.5, 0.0, 0.2)
        [Toggle] _HueVariationKwToggle ("Use Hue Variation", Float) = 1.0
        Backface_Normal_Mode ("Backface Normal Mode", Float) = 0.0
        [Toggle] _BillboardKwToggle ("Billboard", Float) = 0.0
        _AlphaClipThreshold ("Alpha Clip Threshold", Range(0.0, 1.0)) = 0.1
    }

    SubShader
    {
        Tags
        {
            "RenderPipeline" = "UniversalPipeline"
            "RenderType" = "Opaque"
            "Queue" = "AlphaTest"
            "UniversalMaterialType" = "Lit"
        }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

        TEXTURE2D(_MainTex);       SAMPLER(sampler_MainTex);
        TEXTURE2D(_NormalMap);     SAMPLER(sampler_NormalMap);
        TEXTURE2D(_ExtraTex);      SAMPLER(sampler_ExtraTex);
        TEXTURE2D(_SubsurfaceTex); SAMPLER(sampler_SubsurfaceTex);

        CBUFFER_START(UnityPerMaterial)
            float4 _MainTex_ST;
            half4  _Color;
            half   _NormalMapKwToggle;
            half   EFFECT_EXTRA_TEX;
            half   _Glossiness;
            half   _Metallic;
            half4  _SubsurfaceColor;
            half   _SubsurfaceIndirect;
            half   _SubsurfaceKwToggle;
            half4  _HueVariationColor;
            half   _HueVariationKwToggle;
            half   Backface_Normal_Mode;
            half   _BillboardKwToggle;
            half   _AlphaClipThreshold;
        CBUFFER_END

        half ComputeSpeedTree9HueVariation(float3 objOriginWS)
        {
            float sum = frac(objOriginWS.x + objOriginWS.y + objOriginWS.z);
            return saturate((half)(abs(sum * 2.0 - 1.0)) * _HueVariationColor.a);
        }
        ENDHLSL

        Pass
        {
            Name "Universal Forward"
            Tags { "LightMode" = "UniversalForward" }
            Cull Off
            ZWrite On
            ZTest LEqual

            HLSLPROGRAM
            #pragma vertex ST9Vert
            #pragma fragment ST9Frag
            #pragma multi_compile_instancing
            #pragma multi_compile_fog
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile _ _SHADOWS_SOFT
            #pragma multi_compile _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile _ _REFLECTION_PROBE_BLENDING
            #pragma multi_compile _ _FORWARD_PLUS
            #pragma multi_compile _ PROBE_VOLUMES_L1 PROBE_VOLUMES_L2
            #pragma multi_compile _ USE_LEGACY_LIGHTMAPS
            #pragma multi_compile _ LIGHTMAP_ON
            #pragma multi_compile _ DIRLIGHTMAP_COMBINED
            #pragma multi_compile _ LOD_FADE_CROSSFADE
            #pragma shader_feature _ _SHARED_MOTION
            #pragma shader_feature _ _RIPPLE_MOTION
            #pragma shader_feature _ _SHIMMER_MOTION
            #pragma shader_feature _ _BRANCH1_MOTION
            #pragma shader_feature _ _BRANCH2_MOTION

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                float4 tangentOS  : TANGENT;
                float2 uv         : TEXCOORD0;
                float2 lightmapUV : TEXCOORD1;
                half4  color      : COLOR;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS  : SV_POSITION;
                float2 uv          : TEXCOORD0;
                float3 positionWS  : TEXCOORD1;
                half3  normalWS    : TEXCOORD2;
                half4  tangentWS   : TEXCOORD3;
                float2 lightmapUV  : TEXCOORD4;
                half   fogFactor   : TEXCOORD5;
                half   hueAmount   : TEXCOORD6;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            Varyings ST9Vert(Attributes v)
            {
                Varyings o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_TRANSFER_INSTANCE_ID(v, o);
                VertexPositionInputs pi = GetVertexPositionInputs(v.positionOS.xyz);
                VertexNormalInputs ni = GetVertexNormalInputs(v.normalOS, v.tangentOS);
                o.positionCS = pi.positionCS;
                o.positionWS = pi.positionWS;
                o.normalWS = (half3)ni.normalWS;
                o.tangentWS = half4((half3)ni.tangentWS, (half)(v.tangentOS.w * GetOddNegativeScale()));
                o.uv = TRANSFORM_TEX(v.uv, _MainTex);
                o.lightmapUV = v.lightmapUV * unity_LightmapST.xy + unity_LightmapST.zw;
                o.fogFactor = ComputeFogFactor(pi.positionCS.z);
                float3 originWS = float3(UNITY_MATRIX_M[0][3], UNITY_MATRIX_M[1][3], UNITY_MATRIX_M[2][3]);
                o.hueAmount = _HueVariationKwToggle > 0.5h ? ComputeSpeedTree9HueVariation(originWS) : 0.0h;
                return o;
            }

            half4 ST9Frag(Varyings i, half facing : VFACE) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i);
                half4 albedoAlpha = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv) * _Color;
                clip(albedoAlpha.a - _AlphaClipThreshold);

                half3 albedo = albedoAlpha.rgb;
                if (i.hueAmount > 0.001h)
                    albedo = lerp(albedo, albedo * _HueVariationColor.rgb * 2.0h, i.hueAmount);

                half smoothness = _Glossiness;
                half metallic = _Metallic;
                half occlusion = 1.0h;
                if (EFFECT_EXTRA_TEX > 0.5h)
                {
                    half4 extra = SAMPLE_TEXTURE2D(_ExtraTex, sampler_ExtraTex, i.uv);
                    smoothness = extra.r * _Glossiness;
                    metallic = extra.g * _Metallic;
                    occlusion = extra.b;
                }

                half3 normalWS = (half3)SafeNormalize(i.normalWS);
                if (_NormalMapKwToggle > 0.5h)
                {
                    half3 normalTS = UnpackNormal(SAMPLE_TEXTURE2D(_NormalMap, sampler_NormalMap, i.uv));
                    half3 bitangentWS = cross(normalWS, i.tangentWS.xyz) * i.tangentWS.w;
                    normalWS = (half3)SafeNormalize(normalTS.x * i.tangentWS.xyz + normalTS.y * bitangentWS + normalTS.z * normalWS);
                }
                if (facing < 0.0h && Backface_Normal_Mode > 0.5h)
                    normalWS = -normalWS;

                InputData inputData = (InputData)0;
                inputData.positionWS = i.positionWS;
                inputData.positionCS = i.positionCS;
                inputData.normalWS = normalWS;
                inputData.viewDirectionWS = GetWorldSpaceNormalizeViewDir(i.positionWS);
                inputData.shadowCoord = TransformWorldToShadowCoord(i.positionWS);
                inputData.fogCoord = i.fogFactor;
                inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.positionCS);
                inputData.bakedGI = SAMPLE_GI(i.lightmapUV, SampleSH(normalWS), normalWS);
                inputData.shadowMask = half4(1, 1, 1, 1);

                SurfaceData surfaceData = (SurfaceData)0;
                surfaceData.albedo = albedo;
                surfaceData.metallic = metallic;
                surfaceData.smoothness = smoothness;
                surfaceData.occlusion = occlusion;
                surfaceData.alpha = albedoAlpha.a;

                half4 col = UniversalFragmentPBR(inputData, surfaceData);

                if (_SubsurfaceKwToggle > 0.5h)
                {
                    half3 sssTex = SAMPLE_TEXTURE2D(_SubsurfaceTex, sampler_SubsurfaceTex, i.uv).rgb;
                    Light mainLight = GetMainLight(inputData.shadowCoord, i.positionWS, half4(1, 1, 1, 1));
                    half backLight = saturate(dot(inputData.viewDirectionWS, -mainLight.direction)) * 0.5h + _SubsurfaceIndirect;
                    col.rgb += albedo * sssTex * _SubsurfaceColor.rgb * mainLight.color * (mainLight.shadowAttenuation * backLight * 0.35h);
                }

                col.rgb = MixFog(col.rgb, inputData.fogCoord);
                return half4(col.rgb, 1.0h);
            }
            ENDHLSL
        }

        Pass
        {
            Name "GBuffer"
            Tags { "LightMode" = "UniversalGBuffer" }
            Cull Off
            ZWrite On
            ZTest LEqual

            HLSLPROGRAM
            #pragma vertex ST9GBufVert
            #pragma fragment ST9GBufFrag
            #pragma multi_compile_instancing
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile _ _SHADOWS_SOFT
            #pragma multi_compile _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile _ _GBUFFER_NORMALS_OCT
            #pragma multi_compile _ _REFLECTION_PROBE_BLENDING
            #pragma multi_compile _ _RENDER_PASS_ENABLED
            #pragma multi_compile _ PROBE_VOLUMES_L1 PROBE_VOLUMES_L2
            #pragma multi_compile _ USE_LEGACY_LIGHTMAPS
            #pragma multi_compile _ LIGHTMAP_ON
            #pragma multi_compile _ DIRLIGHTMAP_COMBINED
            #pragma multi_compile _ LOD_FADE_CROSSFADE
            #pragma shader_feature _ _SHARED_MOTION
            #pragma shader_feature _ _RIPPLE_MOTION
            #pragma shader_feature _ _SHIMMER_MOTION
            #pragma shader_feature _ _BRANCH1_MOTION
            #pragma shader_feature _ _BRANCH2_MOTION

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float4 tangentOS : TANGENT; float2 uv : TEXCOORD0; float2 lightmapUV : TEXCOORD1; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; float3 positionWS : TEXCOORD1; half3 normalWS : TEXCOORD2; half4 tangentWS : TEXCOORD3; float2 lightmapUV : TEXCOORD4; half hueAmount : TEXCOORD5; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct GBufferOut { half4 g0 : SV_Target0; half4 g1 : SV_Target1; half4 g2 : SV_Target2; half4 g3 : SV_Target3; };

            Varyings ST9GBufVert(Attributes v)
            {
                Varyings o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_TRANSFER_INSTANCE_ID(v, o);
                VertexPositionInputs pi = GetVertexPositionInputs(v.positionOS.xyz);
                VertexNormalInputs ni = GetVertexNormalInputs(v.normalOS, v.tangentOS);
                o.positionCS = pi.positionCS;
                o.positionWS = pi.positionWS;
                o.normalWS = (half3)ni.normalWS;
                o.tangentWS = half4((half3)ni.tangentWS, (half)(v.tangentOS.w * GetOddNegativeScale()));
                o.uv = TRANSFORM_TEX(v.uv, _MainTex);
                o.lightmapUV = v.lightmapUV * unity_LightmapST.xy + unity_LightmapST.zw;
                float3 originWS = float3(UNITY_MATRIX_M[0][3], UNITY_MATRIX_M[1][3], UNITY_MATRIX_M[2][3]);
                o.hueAmount = _HueVariationKwToggle > 0.5h ? ComputeSpeedTree9HueVariation(originWS) : 0.0h;
                return o;
            }

            GBufferOut ST9GBufFrag(Varyings i, half facing : VFACE)
            {
                UNITY_SETUP_INSTANCE_ID(i);
                half4 albedoAlpha = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv) * _Color;
                clip(albedoAlpha.a - _AlphaClipThreshold);
                half3 albedo = albedoAlpha.rgb;
                if (i.hueAmount > 0.001h)
                    albedo = lerp(albedo, albedo * _HueVariationColor.rgb * 2.0h, i.hueAmount);
                half smoothness = _Glossiness;
                half metallic = _Metallic;
                half occlusion = 1.0h;
                if (EFFECT_EXTRA_TEX > 0.5h)
                {
                    half4 extra = SAMPLE_TEXTURE2D(_ExtraTex, sampler_ExtraTex, i.uv);
                    smoothness = extra.r * _Glossiness;
                    metallic = extra.g * _Metallic;
                    occlusion = extra.b;
                }
                half3 normalWS = (half3)SafeNormalize(i.normalWS);
                if (_NormalMapKwToggle > 0.5h)
                {
                    half3 normalTS = UnpackNormal(SAMPLE_TEXTURE2D(_NormalMap, sampler_NormalMap, i.uv));
                    half3 bitangentWS = cross(normalWS, i.tangentWS.xyz) * i.tangentWS.w;
                    normalWS = (half3)SafeNormalize(normalTS.x * i.tangentWS.xyz + normalTS.y * bitangentWS + normalTS.z * normalWS);
                }
                if (facing < 0.0h && Backface_Normal_Mode > 0.5h)
                    normalWS = -normalWS;
                half3 viewDirWS = GetWorldSpaceNormalizeViewDir(i.positionWS);
                BRDFData brdf;
                half alpha = 1.0h;
                InitializeBRDFData(albedo, metallic, half3(0,0,0), smoothness, alpha, brdf);
                #if defined(LIGHTMAP_ON)
                    half3 bakedGI = SampleLightmap(i.lightmapUV, normalWS);
                #elif defined(PROBE_VOLUMES_L1) || defined(PROBE_VOLUMES_L2)
                    half3 bakedGI = SampleProbeVolumePixel(SampleSH(normalWS), i.positionWS, normalWS, viewDirWS, i.positionCS.xy, GetMeshRenderingLayer());
                #else
                    half3 bakedGI = SampleSH(normalWS);
                #endif
                half3 gi = GlobalIllumination(brdf, bakedGI, occlusion, i.positionWS, normalWS, viewDirWS);
                GBufferOut o;
                o.g0 = half4(brdf.diffuse, 1.0h);
                o.g1 = half4(brdf.specular, occlusion);
                o.g2 = half4(UrpPackGBufferNormal(normalWS), smoothness);
                o.g3 = half4(gi, 1.0h);
                return o;
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }
            ZWrite On ZTest LEqual ColorMask 0 Cull Off
            HLSLPROGRAM
            #pragma vertex ST9ShadowVert
            #pragma fragment ST9ShadowFrag
            #pragma multi_compile_instancing
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #pragma multi_compile _ LOD_FADE_CROSSFADE
            #pragma shader_feature _ _SHARED_MOTION
            #pragma shader_feature _ _RIPPLE_MOTION
            #pragma shader_feature _ _SHIMMER_MOTION
            #pragma shader_feature _ _BRANCH1_MOTION
            #pragma shader_feature _ _BRANCH2_MOTION

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };

            Varyings ST9ShadowVert(Attributes v)
            {
                Varyings o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_TRANSFER_INSTANCE_ID(v, o);
                float3 posWS = TransformObjectToWorld(v.positionOS.xyz);
                float3 nWS = TransformObjectToWorldNormal(v.normalOS);
                #if _CASTING_PUNCTUAL_LIGHT_SHADOW
                    float3 lightDirectionWS = normalize(_LightPosition.xyz - posWS);
                #else
                    float3 lightDirectionWS = _LightDirection;
                #endif
                o.positionCS = ApplyShadowClamping(TransformWorldToHClip(ApplyShadowBias(posWS, nWS, lightDirectionWS)));
                o.uv = TRANSFORM_TEX(v.uv, _MainTex);
                return o;
            }
            half4 ST9ShadowFrag(Varyings i) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i);
                half a = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv).a * _Color.a;
                clip(a - _AlphaClipThreshold);
                return 0;
            }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ZWrite On ColorMask 0 Cull Off
            HLSLPROGRAM
            #pragma vertex ST9DepthVert
            #pragma fragment ST9DepthFrag
            #pragma multi_compile_instancing
            #pragma multi_compile _ LOD_FADE_CROSSFADE
            #pragma shader_feature _ _SHARED_MOTION
            #pragma shader_feature _ _RIPPLE_MOTION
            #pragma shader_feature _ _SHIMMER_MOTION
            #pragma shader_feature _ _BRANCH1_MOTION
            #pragma shader_feature _ _BRANCH2_MOTION

            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            Varyings ST9DepthVert(Attributes v) { Varyings o; UNITY_SETUP_INSTANCE_ID(v); UNITY_TRANSFER_INSTANCE_ID(v, o); o.positionCS = TransformObjectToHClip(v.positionOS.xyz); o.uv = TRANSFORM_TEX(v.uv, _MainTex); return o; }
            half4 ST9DepthFrag(Varyings i) : SV_Target { UNITY_SETUP_INSTANCE_ID(i); clip(SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv).a * _Color.a - _AlphaClipThreshold); return 0; }
            ENDHLSL
        }

        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormals" }
            ZWrite On Cull Off
            HLSLPROGRAM
            #pragma vertex ST9DNVert
            #pragma fragment ST9DNFrag
            #pragma multi_compile_instancing
            #pragma multi_compile _ LOD_FADE_CROSSFADE
            #pragma shader_feature _ _SHARED_MOTION
            #pragma shader_feature _ _RIPPLE_MOTION
            #pragma shader_feature _ _SHIMMER_MOTION
            #pragma shader_feature _ _BRANCH1_MOTION
            #pragma shader_feature _ _BRANCH2_MOTION

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; half3 normalWS : TEXCOORD1; UNITY_VERTEX_INPUT_INSTANCE_ID };
            Varyings ST9DNVert(Attributes v) { Varyings o; UNITY_SETUP_INSTANCE_ID(v); UNITY_TRANSFER_INSTANCE_ID(v, o); o.positionCS = TransformObjectToHClip(v.positionOS.xyz); o.normalWS = (half3)TransformObjectToWorldNormal(v.normalOS); o.uv = TRANSFORM_TEX(v.uv, _MainTex); return o; }
            half4 ST9DNFrag(Varyings i) : SV_Target { UNITY_SETUP_INSTANCE_ID(i); clip(SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv).a * _Color.a - _AlphaClipThreshold); half3 n = (half3)SafeNormalize(i.normalWS); return half4(n, 0.0h); }
            ENDHLSL
        }

        Pass
        {
            Name "Meta"
            Tags { "LightMode" = "Meta" }
            Cull Off
            HLSLPROGRAM
            #pragma vertex ST9MetaVert
            #pragma fragment ST9MetaFrag
            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; };
            Varyings ST9MetaVert(Attributes v) { Varyings o; o.positionCS = TransformObjectToHClip(v.positionOS.xyz); o.uv = TRANSFORM_TEX(v.uv, _MainTex); return o; }
            half4 ST9MetaFrag(Varyings i) : SV_Target { return SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv) * _Color; }
            ENDHLSL
        }

        Pass
        {
            Name "MotionVectors"
            Tags { "LightMode" = "MotionVectors" }
            ZWrite On Cull Off
            HLSLPROGRAM
            #pragma vertex ST9MVVert
            #pragma fragment ST9MVFrag
            #pragma multi_compile_instancing
            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
                float3 positionOld : TEXCOORD4;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float4 positionCSNoJitter : TEXCOORD0;
                float4 prevPositionCSNoJitter : TEXCOORD1;
                float2 uv : TEXCOORD2;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };
            Varyings ST9MVVert(Attributes v)
            {
                Varyings o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_TRANSFER_INSTANCE_ID(v, o);
                float3 posWS = TransformObjectToWorld(v.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(posWS);
                o.positionCSNoJitter = mul(_NonJitteredViewProjMatrix, float4(posWS, 1.0));
                float3 prevPosWS = mul(UNITY_PREV_MATRIX_M, float4(v.positionOS.xyz, 1.0)).xyz;
                o.prevPositionCSNoJitter = mul(_PrevViewProjMatrix, float4(prevPosWS, 1.0));
                o.uv = TRANSFORM_TEX(v.uv, _MainTex);
                return o;
            }
            half4 ST9MVFrag(Varyings i) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i);
                clip(SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv).a * _Color.a - _AlphaClipThreshold);
                float2 curNdc = i.positionCSNoJitter.xy / max(abs(i.positionCSNoJitter.w), 1e-6) * (i.positionCSNoJitter.w < 0.0 ? -1.0 : 1.0);
                float2 prevNdc = i.prevPositionCSNoJitter.xy / max(abs(i.prevPositionCSNoJitter.w), 1e-6) * (i.prevPositionCSNoJitter.w < 0.0 ? -1.0 : 1.0);
                float2 vel = (curNdc - prevNdc) * 0.5;
                #if UNITY_UV_STARTS_AT_TOP
                    vel.y = -vel.y;
                #endif
                return half4((half2)vel, 0.0h, 1.0h);
            }
            ENDHLSL
        }
    }
    FallBack "Hidden/Universal Render Pipeline/FallbackError"
}
