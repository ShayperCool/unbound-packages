Shader "Hidden/PostProcessing/Editor/Trackball"
{
    SubShader
    {
        Cull Off ZWrite Off ZTest Always
        Pass
        {
            HLSLPROGRAM
            #pragma vertex VertDefault
            #pragma fragment Frag
            #include "../StdLib.hlsl"

            float4 Frag(VaryingsDefault i) : SV_Target
            {
                float2 d = i.texcoord * 2.0 - 1.0;
                float r = length(d);
                if (r > 1.0) return float4(0.0, 0.0, 0.0, 0.0);
                return float4(0.5 + 0.5 * d.x, 0.5 + 0.5 * d.y, 1.0 - r, 1.0);
            }
            ENDHLSL
        }
    }
}
