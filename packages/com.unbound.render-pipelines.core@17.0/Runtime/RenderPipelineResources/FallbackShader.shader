Shader "Hidden/Core/FallbackError"
{
    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" }
        Pass
        {
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ STEREO_INSTANCING_ON STEREO_MULTIVIEW_ON

            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Common.hlsl"

            float4x4 unity_ObjectToWorld;
            float4x4 unity_MatrixVP;

            struct Attributes
            {
                float3 positionOS : POSITION;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                float4 posWS = mul(unity_ObjectToWorld, float4(input.positionOS, 1.0));
                output.positionCS = mul(unity_MatrixVP, posWS);
                return output;
            }

            float4 Frag(Varyings input) : SV_Target
            {
                return float4(1.0, 0.0, 1.0, 1.0);
            }
            ENDHLSL
        }
    }
}
