Shader "Hidden/CoreSRP/Tests/ColorBasis"
{
    SubShader
    {
        Pass
        {
            ZTest Always Cull Off ZWrite Off
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vertex
            #pragma fragment Transfer
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Common.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"

            float _Operation;

            float4 Vertex(uint id : SV_VertexID) : SV_Position
            {
                return GetFullScreenTriangleVertexPosition(id);
            }

            float4 Transfer(float4 p : SV_Position) : SV_Target
            {
                uint i = (uint(p.x) / 8u) % 4u;
                float3 axis = float3(i == 0u, i == 1u, i == 2u);
                if (_Operation == 0)
                    return float4(LinearToLMS(i == 3u ? float3(2, .5, .0625) : axis), 1);
                if (_Operation == 1)
                    return float4(LMSToLinear(i == 3u ? float3(.75, .5, .25) : axis), 1);
                if (_Operation == 2)
                {
                    float3 low = i == 0u ? float3(.003, .001, .002) : float3(.00313, .00314, .02);
                    float3 high = i == 2u ? float3(.125, .25, 1) : float3(-.001, 0, .001);
                    return float4(LinearToSRGB(i < 2u ? low : high), 1);
                }
                float3 dim = i == 0u ? float3(.0004, .0001, .0002) : float3(.0003, .0007, .0001);
                float3 bright = i == 2u ? float3(.1, .25, .75) : float3(.5, .5, .5);
                return float4(RgbToHsv(i < 2u ? dim : bright), 1);
            }
            ENDHLSL
        }
    }
}
