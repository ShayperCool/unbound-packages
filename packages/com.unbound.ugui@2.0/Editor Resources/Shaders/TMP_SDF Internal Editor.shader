// Clean-room Unbound internal editor SDF shader (MIT License)
Shader "Hidden/TMP/Internal/Editor/Distance Field SSD"
{
    Properties
    {
        _FaceColor ("Face Color", Color) = (1, 1, 1, 1)
        _FaceDilate ("Face Dilate", Range(-1, 1)) = 0
        _OutlineColor ("Outline Color", Color) = (0, 0, 0, 1)
        _OutlineWidth ("Outline Thickness", Range(0, 1)) = 0
        _OutlineSoftness ("Outline Softness", Range(0, 1)) = 0
        _UnderlayColor ("Underlay Color", Color) = (0, 0, 0, 0.5)
        _UnderlayOffsetX ("Underlay OffsetX", Range(-1, 1)) = 0
        _UnderlayOffsetY ("Underlay OffsetY", Range(-1, 1)) = 0
        _UnderlayDilate ("Underlay Dilate", Range(-1, 1)) = 0
        _UnderlaySoftness ("Underlay Softness", Range(0, 1)) = 0
        _MainTex ("Font Atlas", 2D) = "white" {}
        _PerspectiveFilter ("Perspective Correction", Range(0, 1)) = 0.875
        _Sharpness ("Sharpness", Range(-1, 1)) = 0
    }

    SubShader
    {
        Tags { "Queue"="Geometry" "IgnoreProjector"="True" "RenderType"="Transparent" }
        Cull Off
        ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex UnboundSdfVert
            #pragma fragment UnboundSdfFrag
            #pragma multi_compile __ OUTLINE_ON
            #pragma multi_compile __ UNDERLAY_ON UNDERLAY_INNER
            #include "TMP_SDF_SSD.cginc"
            ENDCG
        }
    }
}
