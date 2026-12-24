Shader "Hidden/PostProcessing/SubpixelMorphologicalAntialiasing"
{
    SubShader
    {
        Cull Off ZWrite Off ZTest Always
        Pass { HLSLPROGRAM
           
            #pragma vertex VertDefault
            #pragma fragment FragEdgeLow
            #include "SubpixelMorphologicalAntialiasingBridge.hlsl"
            ENDHLSL
         }
        Pass { HLSLPROGRAM
           
            #pragma vertex VertDefault
            #pragma fragment FragEdgeMed
            #include "SubpixelMorphologicalAntialiasingBridge.hlsl"
            ENDHLSL
         }
        Pass { HLSLPROGRAM
           
            #pragma vertex VertDefault
            #pragma fragment FragEdgeHigh
            #include "SubpixelMorphologicalAntialiasingBridge.hlsl"
            ENDHLSL
         }
        Pass { HLSLPROGRAM
           
            #pragma vertex VertDefault
            #pragma fragment FragBlendWeight
            #include "SubpixelMorphologicalAntialiasingBridge.hlsl"
            ENDHLSL
         }
        Pass { HLSLPROGRAM
           
            #pragma vertex VertDefault
            #pragma fragment FragBlendWeight
            #include "SubpixelMorphologicalAntialiasingBridge.hlsl"
            ENDHLSL
         }
        Pass { HLSLPROGRAM
           
            #pragma vertex VertDefault
            #pragma fragment FragBlendWeight
            #include "SubpixelMorphologicalAntialiasingBridge.hlsl"
            ENDHLSL
         }
        Pass { HLSLPROGRAM
           
            #pragma vertex VertDefault
            #pragma fragment FragNeighbor
            #include "SubpixelMorphologicalAntialiasingBridge.hlsl"
            ENDHLSL
         }
    }
}
