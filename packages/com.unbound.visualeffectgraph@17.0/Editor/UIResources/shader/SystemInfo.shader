Shader "Hidden/VFX/SystemInfo"
{
    Properties
    {
        _Color ("Color", Color) = (0.5, 0.2, 0, 1)
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" }
        Pass
        {
            Cull Off
            ZWrite Off
            Blend SrcAlpha OneMinusSrcAlpha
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
