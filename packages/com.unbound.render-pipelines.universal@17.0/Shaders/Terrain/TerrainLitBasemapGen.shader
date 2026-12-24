Shader "Hidden/Universal Render Pipeline/Terrain/Lit (Basemap Gen)"
{
    Properties
    {
        _Control ("Control", 2D) = "red" {}
        _Splat0 ("Layer 0", 2D) = "grey" {}
        _Splat1 ("Layer 1", 2D) = "grey" {}
        _Splat2 ("Layer 2", 2D) = "grey" {}
        _Splat3 ("Layer 3", 2D) = "grey" {}
        _Mask0 ("Mask 0", 2D) = "grey" {}
        _Mask1 ("Mask 1", 2D) = "grey" {}
        _Mask2 ("Mask 2", 2D) = "grey" {}
        _Mask3 ("Mask 3", 2D) = "grey" {}
        _Smoothness0 ("Smoothness 0", Range(0.0, 1.0)) = 0.5
        _Smoothness1 ("Smoothness 1", Range(0.0, 1.0)) = 0.5
        _Smoothness2 ("Smoothness 2", Range(0.0, 1.0)) = 0.5
        _Smoothness3 ("Smoothness 3", Range(0.0, 1.0)) = 0.5
        _Metallic0 ("Metallic 0", Range(0.0, 1.0)) = 0.0
        _Metallic1 ("Metallic 1", Range(0.0, 1.0)) = 0.0
        _Metallic2 ("Metallic 2", Range(0.0, 1.0)) = 0.0
        _Metallic3 ("Metallic 3", Range(0.0, 1.0)) = 0.0
        _DstBlend ("DstBlend", Float) = 0.0
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" }

        HLSLINCLUDE
        #pragma target 3.0
        #pragma shader_feature_local _TERRAIN_BLEND_HEIGHT
        #pragma shader_feature_local _MASKMAP
        #include "Packages/com.unity.render-pipelines.universal/Shaders/Terrain/TerrainLitInput.hlsl"

        struct GenIn  { float4 pos : POSITION; float2 uv : TEXCOORD0; };
        struct GenOut { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };

        GenOut GenVert(GenIn v)
        {
            GenOut o;
            o.pos = TransformObjectToHClip(v.pos.xyz);
            o.uv = v.uv;
            return o;
        }
        ENDHLSL

        Pass
        {
            Tags
            {
                "Name" = "_MainTex"
                "Format" = "ARGB32"
                "Size" = "1"
            }
            ZTest Always Cull Off ZWrite Off
            Blend One [_DstBlend]
            HLSLPROGRAM
            #pragma vertex GenVert
            #pragma fragment GenColorFrag

            half4 GenColorFrag(GenOut i) : SV_Target
            {
                half4 w = SAMPLE_TEXTURE2D(_Control, sampler_Control, i.uv);
                float2 uv0 = i.uv * _Splat0_ST.xy + _Splat0_ST.zw;
                float2 uv1 = i.uv * _Splat1_ST.xy + _Splat1_ST.zw;
                float2 uv2 = i.uv * _Splat2_ST.xy + _Splat2_ST.zw;
                float2 uv3 = i.uv * _Splat3_ST.xy + _Splat3_ST.zw;
                half4 s0 = SAMPLE_TEXTURE2D(_Splat0, sampler_Splat0, uv0);
                half4 s1 = SAMPLE_TEXTURE2D(_Splat1, sampler_Splat1, uv1);
                half4 s2 = SAMPLE_TEXTURE2D(_Splat2, sampler_Splat2, uv2);
                half4 s3 = SAMPLE_TEXTURE2D(_Splat3, sampler_Splat3, uv3);
                half4 sm = half4(_Smoothness0, _Smoothness1, _Smoothness2, _Smoothness3);
                #if defined(_MASKMAP)
                    half4 m0 = SAMPLE_TEXTURE2D(_Mask0, sampler_Mask0, uv0);
                    half4 m1 = SAMPLE_TEXTURE2D(_Mask1, sampler_Mask1, uv1);
                    half4 m2 = SAMPLE_TEXTURE2D(_Mask2, sampler_Mask2, uv2);
                    half4 m3 = SAMPLE_TEXTURE2D(_Mask3, sampler_Mask3, uv3);
                    sm = half4(m0.a, m1.a, m2.a, m3.a) * sm;
                #endif
                half3 c = s0.rgb * w.r + s1.rgb * w.g + s2.rgb * w.b + s3.rgb * w.a;
                half smoothness = dot(w, sm);
                return half4(c, smoothness);
            }
            ENDHLSL
        }

        Pass
        {
            Tags
            {
                "Name" = "_MetallicTex"
                "Format" = "R8"
                "Size" = "1/4"
                "EmptyColor" = "FF000000"
            }
            ZTest Always Cull Off ZWrite Off
            Blend One [_DstBlend]
            HLSLPROGRAM
            #pragma vertex GenVert
            #pragma fragment GenMetalFrag

            half4 GenMetalFrag(GenOut i) : SV_Target
            {
                half4 w = SAMPLE_TEXTURE2D(_Control, sampler_Control, i.uv);
                half4 met = half4(_Metallic0, _Metallic1, _Metallic2, _Metallic3);
                half4 sm = half4(_Smoothness0, _Smoothness1, _Smoothness2, _Smoothness3);
                #if defined(_MASKMAP)
                    half4 m0 = SAMPLE_TEXTURE2D(_Mask0, sampler_Mask0, i.uv * _Splat0_ST.xy + _Splat0_ST.zw);
                    half4 m1 = SAMPLE_TEXTURE2D(_Mask1, sampler_Mask1, i.uv * _Splat1_ST.xy + _Splat1_ST.zw);
                    half4 m2 = SAMPLE_TEXTURE2D(_Mask2, sampler_Mask2, i.uv * _Splat2_ST.xy + _Splat2_ST.zw);
                    half4 m3 = SAMPLE_TEXTURE2D(_Mask3, sampler_Mask3, i.uv * _Splat3_ST.xy + _Splat3_ST.zw);
                    met = half4(m0.r, m1.r, m2.r, m3.r);
                    sm = half4(m0.a, m1.a, m2.a, m3.a) * sm;
                #endif
                return half4(dot(w, met), 0.0h, 0.0h, dot(w, sm));
            }
            ENDHLSL
        }
    }
    FallBack "Hidden/Universal Render Pipeline/FallbackError"
}
