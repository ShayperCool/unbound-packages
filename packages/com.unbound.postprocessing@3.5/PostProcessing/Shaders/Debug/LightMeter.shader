Shader "Hidden/PostProcessing/Debug/LightMeter"
{
    SubShader
    {
        Cull Off ZWrite Off ZTest Always
        Pass
        {
            HLSLPROGRAM
            #pragma vertex VertDefault
            #pragma fragment Frag
            #pragma multi_compile __ AUTO_EXPOSURE
            #pragma multi_compile __ COLOR_GRADING_HDR
            #include "../StdLib.hlsl"

            float4 _ScaleOffsetRes;
            float4 _Params;
            float4 Frag(VaryingsDefault i) : SV_Target
            {
                return float4(0.12, 0.12, 0.14, 1.0);
            }
            ENDHLSL
        }
    }
}
