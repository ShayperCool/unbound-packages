Shader "Hidden/CoreSRP/Tests/Identity"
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

            // Some raster pipelines supply their own transform constants.
            static const float4x4 k_identity4x4 = float4x4(
                1,0,0,0, 0,1,0,0, 0,0,1,0, 0,0,0,1);
            float4 Vertex(uint id : SV_VertexID) : SV_Position
            {
                return GetFullScreenTriangleVertexPosition(id);
            }

            float4 Transfer(float4 p : SV_Position) : SV_Target
            {
                float4 input = float4(-0.5, 0.25, 2.0, 0.75);
                return p.x < 16.0 ? mul(k_identity4x4, input) : input;
            }
            ENDHLSL
        }
    }
}
