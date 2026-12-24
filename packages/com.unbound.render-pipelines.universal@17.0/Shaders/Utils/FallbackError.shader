Shader "Hidden/Universal Render Pipeline/FallbackError"
{
    SubShader
    {
        // Intentionally omit "RenderPipeline" tag so Built-in RP executes this fallback cleanly and renders solid magenta.
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" }
        Pass
        {
            Name "FallbackError"
            Cull Off
            ZWrite On
            ZTest LEqual

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag

            float4x4 unity_ObjectToWorld;
            float4x4 unity_MatrixVP;

            struct Attributes
            {
                float4 positionOS : POSITION;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
            };

            Varyings Vert(Attributes v)
            {
                Varyings o;
                float4 posWS = mul(unity_ObjectToWorld, float4(v.positionOS.xyz, 1.0));
                o.positionCS = mul(unity_MatrixVP, posWS);
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                return half4(1.0h, 0.0h, 1.0h, 1.0h);
            }
            ENDHLSL
        }
    }
    Fallback Off
}
