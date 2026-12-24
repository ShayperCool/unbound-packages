Shader "Hidden/PostProcessing/ScreenSpaceReflections"
{
    SubShader
    {
        Cull Off ZWrite Off ZTest Always
        Pass
        {
            HLSLPROGRAM
            #pragma vertex VertDefault
            #pragma fragment FragSSR
            #include "ScreenSpaceReflections.hlsl"
            ENDHLSL
        }
    }
}
