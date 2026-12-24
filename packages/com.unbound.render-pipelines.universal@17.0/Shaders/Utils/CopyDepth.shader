Shader "Hidden/Universal Render Pipeline/CopyDepth"
{
    Properties
    {
        _ZWrite ("ZWrite", Float) = 0
        _ColorMask ("ColorMask", Float) = 8
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }
        Pass
        {
            Name "CopyDepth"
            ZTest Always
            ZWrite [_ZWrite]
            ColorMask [_ColorMask]
            Cull Off

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _DEPTH_MSAA_2 _DEPTH_MSAA_4 _DEPTH_MSAA_8
            #pragma multi_compile _ _OUTPUT_DEPTH
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_MainTex);             SAMPLER(sampler_MainTex);
            TEXTURE2D(_CameraDepthAttachment); SAMPLER(sampler_CameraDepthAttachment);

            struct Attributes { float4 pos : POSITION; float2 uv : TEXCOORD0; };
            struct Varyings   { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };

            Varyings Vert(Attributes v)
            {
                Varyings o;
                o.pos = TransformObjectToHClip(v.pos.xyz);
                o.uv = v.uv;
                return o;
            }

            #if defined(_OUTPUT_DEPTH)
            float Frag(Varyings i) : SV_Depth
            {
                return SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv).r;
            }
            #else
            float4 Frag(Varyings i) : SV_Target
            {
                float d = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv).r;
                return float4(d, 0.0, 0.0, 1.0);
            }
            #endif
            ENDHLSL
        }
    }
    FallBack "Hidden/Universal Render Pipeline/FallbackError"
}
