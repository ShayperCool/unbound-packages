Shader "Universal Render Pipeline/Baked Lit"
{
    Properties
    {
        _BaseMap ("_BaseMap", 2D) = "white" {}
        _BaseColor ("_BaseColor", Color) = (1, 1, 1, 1)
        _Cutoff ("_Cutoff", Range(0.0, 1.0)) = 0.5
        _BumpMap ("_BumpMap", 2D) = "bump" {}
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
        _AlphaToMask ("_AlphaToMask", Float) = 0.0
        _AddPrecomputedVelocity ("_AddPrecomputedVelocity", Float) = 0.0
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
            #include "Packages/com.unity.render-pipelines.universal/Shaders/BakedLitInput.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/Shaders/BakedLitDepthNormalsPass.hlsl"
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
            #include "Packages/com.unity.render-pipelines.universal/Shaders/BakedLitInput.hlsl"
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
            #include "Packages/com.unity.render-pipelines.universal/Shaders/BakedLitInput.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/ObjectMotionVectors.hlsl"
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
            Cull [_Cull]
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #pragma shader_feature_local _ALPHATEST_ON
            #include "Packages/com.unity.render-pipelines.universal/Shaders/BakedLitInput.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/Shaders/ForwardOnlySurface.hlsl"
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
