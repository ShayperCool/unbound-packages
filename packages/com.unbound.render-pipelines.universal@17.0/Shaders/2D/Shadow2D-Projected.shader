Shader "Hidden/ShadowProjected2D"
{
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" }
        Pass
        {
            Name "ShadowProjected2D"
            Cull Off
            ZWrite Off
            ZTest Always
            Blend Off

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes { float3 pos : POSITION; };
            struct Varyings { float4 pos : SV_POSITION; };

            Varyings Vert(Attributes v)
            {
                Varyings o;
                o.pos = TransformObjectToHClip(v.pos);
                o.pos.z = 0.5 * o.pos.w;
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                // 0.0 marks shadowed pixels in the per-light shadow mask RT (cleared to 1.0).
                return half4(0.0h, 0.0h, 0.0h, 1.0h);
            }
            ENDHLSL
        }
    }
    FallBack "Hidden/Universal Render Pipeline/FallbackError"
}
