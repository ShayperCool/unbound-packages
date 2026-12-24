Shader "Hidden/CoreSRP/Tests/StandaloneProbe"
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
            #define PROBE_VOLUMES_L1 1
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Common.hlsl"
            float4 unity_SHAr, unity_SHAg, unity_SHAb, unity_SHBr, unity_SHBg, unity_SHBb, unity_SHC;
            #include "Packages/com.unity.render-pipelines.core/Runtime/Lighting/ProbeVolume/ProbeVolume.hlsl"
            float4 Vertex(uint id : SV_VertexID) : SV_Position
            {
                return GetFullScreenTriangleVertexPosition(id);
            }
            float4 Measure(float4 p : SV_Position) : SV_Target
            {
                float2 uv = floor(p.xy) / float2(32, 16) - 0.5;
                float3 pos = float3(uv - 0.5, 0.75);
                return float4(AddNoiseToSamplingPosition(pos, floor(p.xy), float3(0, 0, 1)), 1);
            }
            ENDHLSL
        }
    }
}
