Shader "Hidden/VoxelizeShader"
{
    SubShader
    {
        Tags { "Queue"="Geometry" }
        Pass
        {
            Cull Off
            ZWrite Off
            ZTest Always
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            float4 Vert(float4 pos : POSITION) : SV_POSITION { return pos; }
            half4 Frag() : SV_Target { return half4(1, 1, 1, 1); }
            ENDHLSL
        }
    }
}
