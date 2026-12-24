Shader "Hidden/Shadow2DUnshadowSprite"
{
    Properties
    {
        _MainTex ("_MainTex", 2D) = "white" {}
        _Color ("_Color", Color) = (1, 1, 1, 1)
        _ShadowColorMask ("_ShadowColorMask", Int) = 15
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent" }
        Pass
        {
            Name "Shadow2DUnshadowSprite"
            Cull Off
            ZWrite Off
            ZTest Always
            Blend Off

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
            float4 _UnshadowUVRect;
            float _UnshadowAlphaCutoff;

            struct Attributes
            {
                float3 pos : POSITION;
                float2 uv  : TEXCOORD0;
            };

            struct Varyings
            {
                float4 pos : SV_POSITION;
                float2 uv  : TEXCOORD0;
            };

            Varyings Vert(Attributes v)
            {
                Varyings o;
                o.pos = TransformObjectToHClip(v.pos);
                o.pos.z = 0.5 * o.pos.w;
                o.uv = v.uv * _UnshadowUVRect.zw + _UnshadowUVRect.xy;
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                half alpha = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv).a;
                clip(alpha - max((half)_UnshadowAlphaCutoff, 0.01h));
                return half4(1.0h, 1.0h, 1.0h, 1.0h);
            }
            ENDHLSL
        }
    }
    FallBack "Hidden/Universal Render Pipeline/FallbackError"
}
