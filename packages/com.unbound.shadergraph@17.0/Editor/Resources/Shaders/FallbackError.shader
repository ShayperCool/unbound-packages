Shader "Hidden/Shader Graph/FallbackError"
{
    SubShader
    {
        Tags { "RenderType" = "Opaque" }
        Pass
        {
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ STEREO_INSTANCING_ON STEREO_MULTIVIEW_ON UNITY_SINGLE_PASS_STEREO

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

            Varyings Vert(Attributes input)
            {
                Varyings output;
                float4 worldPos = mul(unity_ObjectToWorld, float4(input.positionOS.xyz, 1.0f));
                output.positionCS = mul(unity_MatrixVP, worldPos);
                return output;
            }

            float4 Frag(Varyings input) : SV_Target
            {
                return float4(1.0f, 0.0f, 1.0f, 1.0f);
            }
            ENDHLSL
        }
    }
    Fallback Off
}
