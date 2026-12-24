Shader "Hidden/CoreSRP/Tests/MipSampling"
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

            TEXTURE2D(_Mips);
            SAMPLER(sampler_Mips);
            float4 Transfer(float4 p : SV_Position) : SV_Target
            {
                float2 uv = p.xy / 16.0;
                float ordinary = SAMPLE_TEXTURE2D(_Mips, sampler_Mips, uv).r;
                float fixedLod = SAMPLE_TEXTURE2D_LOD(_Mips, sampler_Mips, uv, 3.0).r;
                // A pipeline can adjust only *implicit* samples when these
                // platform hooks are present. Use a full octave for clarity.
                #if defined(PLATFORM_SAMPLE_TEXTURE2D_BIAS) && defined(PLATFORM_SAMPLE_TEXTURE2D_GRAD)
                    float biased = PLATFORM_SAMPLE_TEXTURE2D_BIAS(_Mips, sampler_Mips, uv, -1.0).r;
                    float gradient = PLATFORM_SAMPLE_TEXTURE2D_GRAD(_Mips, sampler_Mips, uv, ddx(uv) * 0.5, ddy(uv) * 0.5).r;
                #else
                    float biased = ordinary, gradient = ordinary;
                #endif
                return float4(ordinary, biased, gradient, fixedLod);
            }
            ENDHLSL
        }
    }
}
