Shader "Hidden/CoreSRP/Tests/DepthAndBasis"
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
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Common.hlsl"
            float4 unity_SHAr, unity_SHAg, unity_SHAb, unity_SHBr, unity_SHBg, unity_SHBb, unity_SHC;
            float4 unity_WorldTransformParams;
            #define UNITY_MATRIX_M float4x4(1,0,0,0, 0,1,0,0, 0,0,1,0, 0,0,0,1)
            #define UNITY_MATRIX_I_M UNITY_MATRIX_M
            #define UNITY_PREV_MATRIX_M UNITY_MATRIX_M
            #define UNITY_PREV_MATRIX_I_M UNITY_MATRIX_M
            #define UNITY_MATRIX_V float4x4(0,0,2,0, 0,1,0,0, -1,0,0,0, 0,0,0,1)
            #define UNITY_MATRIX_I_V float4x4(0,0,-1,0, 0,1,0,0, 0.5,0,0,0, 0,0,0,1)
            #define UNITY_MATRIX_P UNITY_MATRIX_M
            #define UNITY_MATRIX_VP UNITY_MATRIX_V
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/SpaceTransforms.hlsl"
            #include "Packages/com.unity.render-pipelines.core/Runtime/Lighting/ProbeVolume/ProbeVolume.hlsl"
            static const float4 _RTHandleScale = float4(0.625, 0.75, 1, 1);
            static const float4 _ScreenSize = float4(16, 8, 1.0 / 16, 1.0 / 8);
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/DynamicScalingClamping.hlsl"
            TEXTURE2D(_PublishedDepth);
            float _Operation;
            float4 Vertex(uint id : SV_VertexID) : SV_Position
            {
                return GetFullScreenTriangleVertexPosition(id);
            }
            float4 Measure(float4 p : SV_Position) : SV_Target
            {
                float2 f = (floor(p.xy) - float2(32,16)) / float2(32,16);
                if (_Operation == 0)
                {
                    // Integer coordinates keep the independent CPU reference
                    // insensitive to contraction of the noise dot product.
                    float2 screen = float2(floor(p.x), 0);
                    float3 dir = float3(0, 0, 1);
                    return float4(AddNoiseToSamplingPosition(0, screen, dir), 1);
                }

                if (_Operation == 7) return float4(0.375, 0, 0, 1);
                if (_Operation == 8)
                {
                    float raw = LOAD_TEXTURE2D(_PublishedDepth, int2(1, 1)).r;
                    float eye = LinearEyeDepth(raw, float4(7, 1, 0.875, 0.125));
                    return float4(raw, eye, saturate(eye - (1.5 + f.y)), 1);
                }
                if (_Operation == 5)
                {
                    // A depth discontinuity at the edge of the active viewport.
                    // The unused part of the allocation has a different depth.
                    float2 uv = f + 0.5;
                    float2 sampleUV = ClampAndScaleUVForBilinear(uv);
                    float depth = sampleUV.x < 0.625 && sampleUV.y < 0.75 ? 0.375 : 0.875;
                    float distance = LinearEyeDepth(depth, float4(7, 1, 0.875, 0.125));
                    float fade = saturate(distance - (1.5 + f.y));
                    return float4(sampleUV, fade, 1);
                }
                if (_Operation == 6)
                {
                    float2 uv = f + 0.5;
                    float2 texel = float2(0.125, 0.25);
                    return float4(ClampUVForBilinear(uv, texel), ClampAndScaleUVForPoint(uv).y, 1);
                }

                // Include mirrored, skewed, scaled and orthonormal frames.
                float signX = f.x < 0 ? -1 : 1;
                float3x3 basis = float3x3(signX, f.y, 0, 0, 1, f.x, 0, 0, 1 + f.x * 0.5);
                float3 direction = float3(f.x, f.y, 1);
                if (_Operation == 1) return float4(TransformWorldToTangent(direction, basis), 1);
                if (_Operation == 2) return float4(TransformWorldToTangent(direction, basis, false), 1);
                if (_Operation == 3) return float4(TransformTangentToWorldDir(direction, basis), 1);
                return float4(TransformWorldToTangentDir(direction, basis), 1);
            }
            ENDHLSL
        }
    }
}
