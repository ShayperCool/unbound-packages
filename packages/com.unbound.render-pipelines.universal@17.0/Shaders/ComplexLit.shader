Shader "Universal Render Pipeline/Complex Lit"
{
    Properties
    {
        _WorkflowMode ("_WorkflowMode", Float) = 1.0
        _BaseMap ("_BaseMap", 2D) = "white" {}
        _BaseColor ("_BaseColor", Color) = (1, 1, 1, 1)
        _Cutoff ("_Cutoff", Range(0.0, 1.0)) = 0.5
        _Smoothness ("_Smoothness", Range(0.0, 1.0)) = 0.5
        _SmoothnessTextureChannel ("_SmoothnessTextureChannel", Float) = 0.0
        _Metallic ("_Metallic", Range(0.0, 1.0)) = 0.0
        _MetallicGlossMap ("_MetallicGlossMap", 2D) = "white" {}
        _SpecColor ("_SpecColor", Color) = (0.2, 0.2, 0.2, 1.0)
        _SpecGlossMap ("_SpecGlossMap", 2D) = "white" {}
        _SpecularHighlights ("_SpecularHighlights", Float) = 1.0
        _EnvironmentReflections ("_EnvironmentReflections", Float) = 1.0
        _BumpScale ("_BumpScale", Float) = 1.0
        _BumpMap ("_BumpMap", 2D) = "bump" {}
        _Parallax ("_Parallax", Range(0.0, 1.0)) = 0.005
        _ParallaxMap ("_ParallaxMap", 2D) = "black" {}
        _OcclusionStrength ("_OcclusionStrength", Range(0.0, 1.0)) = 1.0
        _OcclusionMap ("_OcclusionMap", 2D) = "white" {}
        [HDR] _EmissionColor ("_EmissionColor", Color) = (0, 0, 0, 1.0)
        _EmissionMap ("_EmissionMap", 2D) = "white" {}
        _DetailMask ("_DetailMask", 2D) = "white" {}
        _DetailAlbedoMapScale ("_DetailAlbedoMapScale", Range(0.0, 1.0)) = 1.0
        _DetailAlbedoMap ("_DetailAlbedoMap", 2D) = "linearGrey" {}
        _DetailNormalMapScale ("_DetailNormalMapScale", Range(0.0, 1.0)) = 1.0
        _DetailNormalMap ("_DetailNormalMap", 2D) = "bump" {}
        _ClearCoat ("_ClearCoat", Float) = 0.0
        _ClearCoatMap ("_ClearCoatMap", 2D) = "white" {}
        _ClearCoatMask ("_ClearCoatMask", Range(0.0, 1.0)) = 0.0
        _ClearCoatSmoothness ("_ClearCoatSmoothness", Range(0.0, 1.0)) = 1.0
        _Surface ("_Surface", Float) = 0.0
        _Blend ("_Blend", Float) = 0.0
        _Cull ("_Cull", Float) = 2.0
        _AlphaClip ("_AlphaClip", Float) = 0.0
        _BlendOp ("_BlendOp", Float) = 0.0
        _SrcBlend ("_SrcBlend", Float) = 1.0
        _DstBlend ("_DstBlend", Float) = 0.0
        _SrcBlendAlpha ("_SrcBlendAlpha", Float) = 1.0
        _DstBlendAlpha ("_DstBlendAlpha", Float) = 0.0
        _ZWrite ("_ZWrite", Float) = 1.0
        _BlendModePreserveSpecular ("_BlendModePreserveSpecular", Float) = 1.0
        _AlphaToMask ("_AlphaToMask", Float) = 0.0
        _AddPrecomputedVelocity ("_AddPrecomputedVelocity", Float) = 0.0
        _ReceiveShadows ("_ReceiveShadows", Float) = 1.0
        _QueueOffset ("_QueueOffset", Float) = 0.0
        unity_Lightmaps ("unity_Lightmaps", Float) = 0.0
        unity_LightmapsInd ("unity_LightmapsInd", Float) = 0.0
        unity_ShadowMasks ("unity_ShadowMasks", Float) = 0.0
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }
        Pass
        {
            Name "DepthNormalsOnly"
            Tags { "LightMode" = "DepthNormalsOnly" }
            ZWrite On
            Cull [_Cull]
            HLSLPROGRAM
            #pragma vertex DepthNormalsVertex
            #pragma fragment DepthNormalsFragment
            #pragma multi_compile_instancing
            #pragma shader_feature_local _ALPHATEST_ON
            #pragma shader_feature_local _NORMALMAP
            #pragma multi_compile _ _GBUFFER_NORMALS_OCT
            #include "Packages/com.unity.render-pipelines.universal/Shaders/LitInput.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/Shaders/LitDepthNormalsPass.hlsl"
            ENDHLSL
        }
        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ZWrite On ColorMask 0
            Cull [_Cull]
            HLSLPROGRAM
            #pragma vertex DepthOnlyVertex
            #pragma fragment DepthOnlyFragment
            #pragma multi_compile_instancing
            #pragma shader_feature_local _ALPHATEST_ON
            #include "Packages/com.unity.render-pipelines.universal/Shaders/LitInput.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/Shaders/DepthOnlyPass.hlsl"
            ENDHLSL
        }
        Pass
        {
            Name "Meta"
            Tags { "LightMode" = "Meta" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                half4 _Color;
            CBUFFER_END
            struct Attributes { float4 pos : POSITION; float3 norm : NORMAL; half4 col : COLOR; float2 uv : TEXCOORD0; };
            struct Varyings { float4 pos : SV_POSITION; float3 normWS : TEXCOORD0; half4 col : COLOR; float2 uv : TEXCOORD1; };
            Varyings Vert(Attributes v) { Varyings o; o.pos = TransformObjectToHClip(v.pos.xyz); o.normWS = TransformObjectToWorldNormal(v.norm); o.col = v.col; o.uv = v.uv; return o; }
            half4 Frag(Varyings i) : SV_Target {
                half4 baseTex = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv);
                half4 tint = (length(_BaseColor.rgb) > 0.0001h) ? _BaseColor : ((length(_Color.rgb) > 0.0001h) ? _Color : half4(1,1,1,1));
                half4 c = baseTex * tint;
                Light ml = GetMainLight(); half3 diff = LightingLambert(ml.color, ml.direction, NormalizeNormalPerPixel((half3)i.normWS)); c.rgb *= (diff + SampleSH((half3)i.normWS) + half3(0.1h,0.1h,0.1h));
                return c;
            }
            ENDHLSL
        }
        Pass
        {
            Name "MotionVectors"
            Tags { "LightMode" = "MotionVectors" }
            Cull [_Cull]
            ZWrite Off
            ColorMask RG
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #pragma shader_feature_local _ALPHATEST_ON
            #include "Packages/com.unity.render-pipelines.universal/Shaders/LitInput.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/ObjectMotionVectors.hlsl"
            ENDHLSL
        }
        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }
            ZWrite On ColorMask 0
            Cull [_Cull]
            HLSLPROGRAM
            #pragma vertex ShadowPassVertex
            #pragma fragment ShadowPassFragment
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #pragma multi_compile_instancing
            #pragma shader_feature_local _ALPHATEST_ON
            #include "Packages/com.unity.render-pipelines.universal/Shaders/LitInput.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/Shaders/ShadowCasterPass.hlsl"
            ENDHLSL
        }
        Pass
        {
            Name "Universal2D"
            Tags { "LightMode" = "Universal2D" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                half4 _Color;
            CBUFFER_END
            struct Attributes { float4 pos : POSITION; float3 norm : NORMAL; half4 col : COLOR; float2 uv : TEXCOORD0; };
            struct Varyings { float4 pos : SV_POSITION; float3 normWS : TEXCOORD0; half4 col : COLOR; float2 uv : TEXCOORD1; };
            Varyings Vert(Attributes v) { Varyings o; o.pos = TransformObjectToHClip(v.pos.xyz); o.normWS = TransformObjectToWorldNormal(v.norm); o.col = v.col; o.uv = v.uv; return o; }
            half4 Frag(Varyings i) : SV_Target {
                half4 baseTex = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv);
                half4 tint = (length(_BaseColor.rgb) > 0.0001h) ? _BaseColor : ((length(_Color.rgb) > 0.0001h) ? _Color : half4(1,1,1,1));
                half4 c = baseTex * tint;
                Light ml = GetMainLight(); half3 diff = LightingLambert(ml.color, ml.direction, NormalizeNormalPerPixel((half3)i.normWS)); c.rgb *= (diff + SampleSH((half3)i.normWS) + half3(0.1h,0.1h,0.1h));
                return c;
            }
            ENDHLSL
        }
        Pass
        {
            Name "UniversalForwardOnly"
            Tags { "LightMode" = "UniversalForwardOnly" }
            Blend [_SrcBlend] [_DstBlend]
            ZWrite [_ZWrite]
            Cull [_Cull]

            HLSLPROGRAM
            #pragma vertex LitPassVertex
            #pragma fragment LitPassFragment
            #pragma multi_compile_instancing
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DOTS.hlsl"
            #pragma multi_compile_fog
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile _ _SHADOWS_SOFT
            #pragma multi_compile _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile _ _REFLECTION_PROBE_BLENDING
            #pragma multi_compile _ _REFLECTION_PROBE_BOX_PROJECTION
            #pragma multi_compile _ _FORWARD_PLUS
            #pragma multi_compile _ PROBE_VOLUMES_L1 PROBE_VOLUMES_L2
            #pragma multi_compile _ USE_LEGACY_LIGHTMAPS
            #pragma multi_compile _ LIGHTMAP_ON
            #pragma multi_compile _ DIRLIGHTMAP_COMBINED
            #pragma shader_feature_local _NORMALMAP
            #pragma shader_feature_local _EMISSION
            #pragma shader_feature_local _ALPHATEST_ON
            #pragma shader_feature_local _SURFACE_TYPE_TRANSPARENT
            #pragma shader_feature_local _ALPHAPREMULTIPLY_ON
            #pragma shader_feature_local _SPECULARHIGHLIGHTS_OFF
            #pragma shader_feature_local _ENVIRONMENTREFLECTIONS_OFF
            #pragma shader_feature_local _METALLICSPECGLOSSMAP
            #pragma shader_feature_local _SMOOTHNESS_TEXTURE_ALBEDO_CHANNEL_A
            #pragma shader_feature_local _OCCLUSIONMAP
            #pragma shader_feature_local _SPECULAR_SETUP
            #include "Packages/com.unity.render-pipelines.universal/Shaders/LitInput.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/Shaders/LitForwardPass.hlsl"
            ENDHLSL
        }
        Pass
        {
            Name "UniversalGBuffer"
            Tags { "LightMode" = "UniversalGBuffer" }
            ZWrite [_ZWrite]
            ZTest LEqual
            Cull [_Cull]

            HLSLPROGRAM
            #pragma vertex LitPassVertex
            #pragma fragment LitGBufferPassFragment
            #pragma multi_compile_instancing
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DOTS.hlsl"
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile _ _SHADOWS_SOFT
            #pragma multi_compile _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile _ _REFLECTION_PROBE_BLENDING
            #pragma multi_compile _ _REFLECTION_PROBE_BOX_PROJECTION
            #pragma multi_compile _ _RENDER_PASS_ENABLED
            #pragma multi_compile _ _GBUFFER_NORMALS_OCT
            #pragma multi_compile _ _FORWARD_PLUS
            #pragma multi_compile _ PROBE_VOLUMES_L1 PROBE_VOLUMES_L2
            #pragma multi_compile _ USE_LEGACY_LIGHTMAPS
            #pragma multi_compile _ LIGHTMAP_ON
            #pragma multi_compile _ DIRLIGHTMAP_COMBINED
            #pragma shader_feature_local _NORMALMAP
            #pragma shader_feature_local _EMISSION
            #pragma shader_feature_local _ALPHATEST_ON
            #pragma shader_feature_local _SPECULARHIGHLIGHTS_OFF
            #pragma shader_feature_local _ENVIRONMENTREFLECTIONS_OFF
            #pragma shader_feature_local _METALLICSPECGLOSSMAP
            #pragma shader_feature_local _SMOOTHNESS_TEXTURE_ALBEDO_CHANNEL_A
            #pragma shader_feature_local _OCCLUSIONMAP
            #pragma shader_feature_local _SPECULAR_SETUP
            #include "Packages/com.unity.render-pipelines.universal/Shaders/LitInput.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/Shaders/LitForwardPass.hlsl"
            ENDHLSL
        }
        Pass
        {
            Name "XRMotionVectors"
            Tags { "LightMode" = "XRMotionVectors" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                half4 _Color;
            CBUFFER_END
            struct Attributes { float4 pos : POSITION; float3 norm : NORMAL; half4 col : COLOR; float2 uv : TEXCOORD0; };
            struct Varyings { float4 pos : SV_POSITION; float3 normWS : TEXCOORD0; half4 col : COLOR; float2 uv : TEXCOORD1; };
            Varyings Vert(Attributes v) { Varyings o; o.pos = TransformObjectToHClip(v.pos.xyz); o.normWS = TransformObjectToWorldNormal(v.norm); o.col = v.col; o.uv = v.uv; return o; }
            half4 Frag(Varyings i) : SV_Target {
                half4 baseTex = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv);
                half4 tint = (length(_BaseColor.rgb) > 0.0001h) ? _BaseColor : ((length(_Color.rgb) > 0.0001h) ? _Color : half4(1,1,1,1));
                half4 c = baseTex * tint;
                Light ml = GetMainLight(); half3 diff = LightingLambert(ml.color, ml.direction, NormalizeNormalPerPixel((half3)i.normWS)); c.rgb *= (diff + SampleSH((half3)i.normWS) + half3(0.1h,0.1h,0.1h));
                return c;
            }
            ENDHLSL
        }
    }
    FallBack "Hidden/Universal Render Pipeline/FallbackError"
}
