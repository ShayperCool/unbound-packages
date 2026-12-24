Shader "Hidden/PostProcessing/ScalableAO"
{
    SubShader
    {
        Cull Off ZWrite Off ZTest Always
        Pass
        {
            HLSLPROGRAM
            #pragma vertex VertDefault
            #pragma fragment FragAO
            #pragma multi_compile __ APPLY_FORWARD_FOG
            #pragma multi_compile __ FOG_LINEAR FOG_EXP FOG_EXP2
            #include "ScalableAO.hlsl"
            ENDHLSL
        }
        Pass
        {
            HLSLPROGRAM
            #pragma vertex VertDefault
            #pragma fragment FragBlurH
            #include "ScalableAO.hlsl"
            ENDHLSL
        }
        Pass
        {
            HLSLPROGRAM
            #pragma vertex VertDefault
            #pragma fragment FragBlurV
            #include "ScalableAO.hlsl"
            ENDHLSL
        }
        Pass
        {
            Blend Zero SrcColor
            HLSLPROGRAM
            #pragma vertex VertDefault
            #pragma fragment FragComposite
            #pragma multi_compile __ APPLY_FORWARD_FOG
            #pragma multi_compile __ FOG_LINEAR FOG_EXP FOG_EXP2
            #include "ScalableAO.hlsl"
            ENDHLSL
        }
        Pass
        {
            Blend Zero SrcColor
            HLSLPROGRAM
            #pragma vertex VertDefault
            #pragma fragment FragComposite
            #include "ScalableAO.hlsl"
            ENDHLSL
        }
    }
}
