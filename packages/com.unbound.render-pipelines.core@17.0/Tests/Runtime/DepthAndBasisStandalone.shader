Shader "Hidden/CoreSRP/Tests/StandaloneScaling"
{
    SubShader
    {
        Pass
        {
            ZTest Always Cull Off ZWrite Off
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vertex
            #pragma fragment Measure
            // A standalone consumer has no camera constants or RTHandle.
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/DynamicScaling.hlsl"
            float4 Vertex(uint id : SV_VertexID) : SV_Position
            {
                return GetFullScreenTriangleVertexPosition(id);
            }
            float4 Measure(float4 p : SV_Position) : SV_Target
            {
                float2 uv = floor(p.xy) / float2(32, 16) - 0.5;
                float2 texel = float2(0.125, 0.25);
                float2 a = ClampUVForBilinear(uv, texel);
                float2 b = ClampAndScaleUVForBilinear(uv, texel);
                float2 c = ClampAndScaleUVForBilinear(uv);
                float2 d = ClampAndScaleUVForPoint(uv);
                return float4(a.x, b.y, c.x + d.y, 1);
            }
            ENDHLSL
        }
    }
}
