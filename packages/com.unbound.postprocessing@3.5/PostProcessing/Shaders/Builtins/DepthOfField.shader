Shader "Hidden/PostProcessing/DepthOfField"
{
    SubShader
    {
        Cull Off ZWrite Off ZTest Always
        Pass { HLSLPROGRAM
           
            #pragma vertex VertDefault
            #pragma fragment FragCoC
            #include "DepthOfField.hlsl"
            ENDHLSL
         }
        Pass { HLSLPROGRAM
           
            #pragma vertex VertDefault
            #pragma fragment FragPrefilter
            #include "DepthOfField.hlsl"
            ENDHLSL
         }
        Pass { HLSLPROGRAM
           
            #pragma vertex VertDefault
            #pragma fragment FragBokeh
            #include "DepthOfField.hlsl"
            ENDHLSL
         }
        Pass { HLSLPROGRAM
           
            #pragma vertex VertDefault
            #pragma fragment FragPostfilter
            #include "DepthOfField.hlsl"
            ENDHLSL
         }
        Pass { HLSLPROGRAM
           
            #pragma vertex VertDefault
            #pragma fragment FragCombine
            #include "DepthOfField.hlsl"
            ENDHLSL
         }
    }
}
