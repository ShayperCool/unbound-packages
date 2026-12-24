Shader "Hidden/VFX/Empty"
{
    SubShader
    {
        Tags { "Queue"="Geometry" }
        Pass
        {
            Tags { "LightMode"="None" }
            Cull Off
            ZWrite Off
            ZTest Always
            ColorMask 0
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            float4 Vert(float4 pos : POSITION) : SV_POSITION { return float4(0, 0, 0, 1); }
            half4 Frag() : SV_Target { return half4(0, 0, 0, 0); }
            ENDHLSL
        }
    }
}
