Shader "Hidden/PostProcessing/Editor/CurveGrid"
{
    SubShader
    {
        Cull Off ZWrite Off ZTest Always
        Pass
        {
            HLSLPROGRAM
            #pragma vertex VertDefault
            #pragma fragment Frag
            #include "../StdLib.hlsl"

            float4 Frag(VaryingsDefault i) : SV_Target
            {
                return float4(0.18, 0.18, 0.18, 1.0);
            }
            ENDHLSL
        }
    }
}
