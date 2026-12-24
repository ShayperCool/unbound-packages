// MIT License - Clean-room Unbound Universal RP Temporal Anti-Aliasing pass.
#ifndef UNBOUND_URP_TEMPORAL_AA_INCLUDED
#define UNBOUND_URP_TEMPORAL_AA_INCLUDED

#include "Packages/com.unity.render-pipelines.universal/Shaders/PostProcessing/Common.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"

TEXTURE2D(_TaaAccumulationTex);
TEXTURE2D(_CameraMotionVectorsTexture);
float4 _TaaFilterWeights[2];
float _TaaFrameInfluence;
float _TaaVarianceClampScale;

half3 TaaRGBToYCoCg(half3 rgb)
{
    half y  =  0.25h * rgb.r + 0.5h * rgb.g + 0.25h * rgb.b;
    half co =  0.5h  * rgb.r                - 0.5h  * rgb.b;
    half cg = -0.25h * rgb.r + 0.5h * rgb.g - 0.25h * rgb.b;
    return half3(y, co, cg);
}

half3 TaaYCoCgToRGB(half3 ycocg)
{
    half tmp = ycocg.x - ycocg.z;
    half r = tmp + ycocg.y;
    half g = ycocg.x + ycocg.z;
    half b = tmp - ycocg.y;
    return max(half3(r, g, b), half3(0.0h, 0.0h, 0.0h));
}

half4 EvaluateTemporalAA(float2 uv)
{
    float2 texel = (_BlitTexture_TexelSize.x > 0.0) ? _BlitTexture_TexelSize.xy : float2(1.0 / 1920.0, 1.0 / 1080.0);
    float2 motion = SAMPLE_TEXTURE2D(_CameraMotionVectorsTexture, sampler_PointClamp, uv).xy;
    float2 prevUV = uv - motion;

    half4 centerRGBA = (half4)SAMPLE_TEXTURE2D(_BlitTexture, sampler_LinearClamp, uv);
    if (prevUV.x < 0.0 || prevUV.x > 1.0 || prevUV.y < 0.0 || prevUV.y > 1.0)
        return centerRGBA;

    half3 m1 = half3(0.0h, 0.0h, 0.0h);
    half3 m2 = half3(0.0h, 0.0h, 0.0h);
    for (int y = -1; y <= 1; ++y)
    {
        for (int x = -1; x <= 1; ++x)
        {
            half3 c = TaaRGBToYCoCg((half3)SAMPLE_TEXTURE2D(_BlitTexture, sampler_LinearClamp, uv + float2(x, y) * texel).rgb);
            m1 += c;
            m2 += c * c;
        }
    }
    half3 mean = m1 * (1.0h / 9.0h);
    half3 stdDev = sqrt(max(m2 * (1.0h / 9.0h) - mean * mean, half3(0.0h, 0.0h, 0.0h)));
    half gamma = (_TaaVarianceClampScale > 0.0) ? (half)_TaaVarianceClampScale : 1.0h;
    half3 minBox = mean - stdDev * gamma;
    half3 maxBox = mean + stdDev * gamma;

    half3 historyYCoCg = TaaRGBToYCoCg((half3)SAMPLE_TEXTURE2D(_TaaAccumulationTex, sampler_LinearClamp, prevUV).rgb);
    historyYCoCg = clamp(historyYCoCg, minBox, maxBox);
    half3 clampedHistory = TaaYCoCgToRGB(historyYCoCg);

    half blend = (_TaaFrameInfluence > 0.0) ? saturate((half)_TaaFrameInfluence) : 0.1h;
    half3 resolved = lerp(clampedHistory, centerRGBA.rgb, blend);
    return half4(resolved, centerRGBA.a);
}

PostProcessVaryings VertTAA(PostProcessAttributes input)
{
    return FullscreenVert(input);
}

half4 FragTAA(PostProcessVaryings input) : SV_Target
{
    return EvaluateTemporalAA(input.texcoord);
}

#endif
