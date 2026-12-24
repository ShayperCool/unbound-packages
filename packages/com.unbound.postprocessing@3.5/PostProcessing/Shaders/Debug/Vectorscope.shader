Shader "Hidden/PostProcessing/Debug/Vectorscope"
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

            float4 _Params;
            float4 Frag(VaryingsDefault i) : SV_Target
            {
                return float4(0.08, 0.08, 0.08, 1.0);
            }
            ENDHLSL
        }
    }
}
