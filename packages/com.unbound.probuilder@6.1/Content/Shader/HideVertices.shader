Shader "Hidden/ProBuilder/HideVertices"
{
    Properties {}
    SubShader
    {
        Tags { "Queue"="Geometry" "RenderType"="Opaque" }
        ColorMask 0
        ZWrite On
        Pass {}
    }
}
