Shader "Hidden/CoreSRP/Tests/LightingKernels"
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
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Shadow/ShadowSamplingTent.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Packing.hlsl"

            float _Operation;

            float4 Vertex(uint id : SV_VertexID) : SV_Position
            {
                return GetFullScreenTriangleVertexPosition(id);
            }

            float4 Transfer(float4 p : SV_Position) : SV_Target
            {
                if (_Operation >= 8)
                {
                    float2 xy = p.xy / float2(128, 16) - 1.0;
                    float3 dirWS = float3(xy, float(uint(p.x) % 33u) - 16.0);
                    if (_Operation == 8) return float4(PackNormalOctRectEncode(dirWS), 0, 1);
                    if (_Operation == 9) return float4(UnpackNormalOctRectEncode(xy), 1);
                    float4x4 view = float4x4(1,0,0,0, 0,1,0,0, 0,1,1,0, 0,0,0,1);
                    return float4(LinearEyeDepth(dirWS, view), 0, 0, 1);
                }
                if (_Operation < 2)
                {
                    float4 packed = float4(1, p.y / 32, 0.8, (uint(p.x) % 64u + 0.5) / 64);
                    float strength = floor(p.x / 64) * 0.75;
                    float3 normal = _Operation == 0 ? UnpackNormalAG(packed, strength)
                                                     : UnpackNormalRGB(packed, strength);
                    return float4(normal, 1);
                }
                uint i = uint(p.x) % 16u;
                float2 center = float2(16.0 + floor(p.x / 16.0) / 16.0, 31.0 + floor(p.y) / 32.0);
                float4 texel = float4(1.0 / 64, 1.0 / 128, 64, 128);
                float2 uv = center * texel.xy;

                if (_Operation == 3)
                {
                    float w[4];
                    float2 pos[4];
                    SampleShadow_ComputeSamples_Tent_3x3(texel, uv, w, pos);
                    i = min(i, 3u);
                    return float4(w[i], pos[i] * texel.zw - center, 1);
                }

                if (_Operation == 5)
                {
                    float w[9];
                    float2 pos[9];
                    SampleShadow_ComputeSamples_Tent_5x5(texel, uv, w, pos);
                    i = min(i, 8u);
                    return float4(w[i], pos[i] * texel.zw - center, 1);
                }

                if (_Operation == 7)
                {
                    float w[16];
                    float2 pos[16];
                    SampleShadow_ComputeSamples_Tent_7x7(texel, uv, w, pos);
                    i = min(i, 15u);
                    return float4(w[i], pos[i] * texel.zw - center, 1);
                }

                return 0;
            }
            ENDHLSL
        }
    }
}
