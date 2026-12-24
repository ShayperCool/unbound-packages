Shader "Hidden/Checkerboard"
{
    Properties
    {
        _CheckerColorA ("Color A", Color) = (0.35, 0.35, 0.35, 1.0)
        _CheckerColorB ("Color B", Color) = (0.55, 0.55, 0.55, 1.0)
        _CheckerScale ("Scale", Float) = 8.0
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" }
        Pass
        {
            ZTest Always
            Cull Off
            ZWrite Off

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag

            float4 _CheckerColorA;
            float4 _CheckerColorB;
            float _CheckerScale;

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionCS = float4(input.uv * 2.0f - 1.0f, 0.0f, 1.0f);
                output.uv = input.uv;
                return output;
            }

            float4 Frag(Varyings input) : SV_Target
            {
                float scale = max(_CheckerScale, 1.0f);
                float2 cell = floor(input.uv * scale);
                float parity = fmod(abs(cell.x + cell.y), 2.0f);
                return lerp(_CheckerColorA, _CheckerColorB, step(0.5f, parity));
            }
            ENDHLSL
        }
    }
}
