Shader "Hidden/CoreSRP/Tests/ColorTransfer"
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

            float4 Vertex(uint id : SV_VertexID) : SV_Position
            {
                return GetFullScreenTriangleVertexPosition(id);
            }

            float4 Transfer(float4 p : SV_Position) : SV_Target
            {
                // Use x only so readback orientation cannot change which row is tested.
                uint op = uint(p.x) / 8u;
                float exposure = exp2(2.0 * float(uint(p.x) % 8u) - 8.0);
                float3 c = exposure * (op == 0u ? 1.0.xxx : float3(1.0, 0.2, 0.05));
                float3 a = unity_to_ACES(c);
                if (op < 2u) return float4(AcesTonemap(a), 1);
                if (op == 2u) return float4(ACES_to_ACEScc(a), 1);
                if (op == 3u) return float4(ACEScc_to_ACES(ACES_to_ACEScc(a)), 1);
                if (op == 4u) return float4(NeutralTonemap(c), 1);

                // A non-unit w distinguishes a homogeneous input from NDC.
                float4x4 inverseVP = float4x4(1,0,0,0, 0,1,0,0, 0,0,1,0, 0,0,0,1);
                float2 uv = float2(0.3, 0.2);
                float4 clip = ComputeClipSpacePosition(uv, 0.2);
                if (op == 5u) return float4(ComputeWorldSpacePosition(clip * 2.0, inverseVP), 1);
                return float4(ComputeWorldSpacePosition(uv, 0.2, inverseVP), 1);
            }
            ENDHLSL
        }
    }
}
