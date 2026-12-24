Shader "Unlit/Element3DGridShader"
{
    Properties
    {
        _Color ("Color", Color) = (1, 1, 1, 1)
    }
    SubShader
    {
        Tags { "Queue"="Geometry" "RenderType"="Opaque" }
        Pass
        {
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            float4 _Color;
            float4 Vert(float4 pos : POSITION) : SV_POSITION { return pos; }
            half4 Frag() : SV_Target { return (half4)_Color; }
            ENDHLSL
        }
    }
}
