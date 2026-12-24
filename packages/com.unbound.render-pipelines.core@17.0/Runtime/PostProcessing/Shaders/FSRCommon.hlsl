// Clean-room FSR EASU / RCAS entry points for Runtime/PostProcessing/Shaders/FSRCommon.hlsl.
#ifndef UNBOUND_CORE_RUNTIME_POSTPROCESSING_SHADERS_FSRCOMMON_HLSL_INCLUDED
#define UNBOUND_CORE_RUNTIME_POSTPROCESSING_SHADERS_FSRCOMMON_HLSL_INCLUDED

#include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Common.hlsl"
#include "Packages/com.unity.render-pipelines.core/Runtime/PostProcessing/Shaders/ffx_fsr1.hlsl"

#ifndef FSR_INPUT_TEXTURE
#define FSR_INPUT_TEXTURE _BlitTexture
#endif
#ifndef FSR_INPUT_SAMPLER
#define FSR_INPUT_SAMPLER sampler_LinearClamp
#endif

float3 ApplyEASU(uint2 ip, float4 con0, float4 con1, float4 con2, float4 con3)
{
    float2 pp = float2(ip) * con0.xy + con0.zw;
    float2 fp = floor(pp);
    float2 f = pp - fp;
    float2 baseUV = fp * con1.xy + con1.zw;
    float2 texel = con1.xy;

    float3 c00 = SAMPLE_TEXTURE2D_LOD(FSR_INPUT_TEXTURE, FSR_INPUT_SAMPLER, baseUV, 0.0).rgb;
    float3 c10 = SAMPLE_TEXTURE2D_LOD(FSR_INPUT_TEXTURE, FSR_INPUT_SAMPLER, baseUV + float2(texel.x, 0.0), 0.0).rgb;
    float3 c01 = SAMPLE_TEXTURE2D_LOD(FSR_INPUT_TEXTURE, FSR_INPUT_SAMPLER, baseUV + float2(0.0, texel.y), 0.0).rgb;
    float3 c11 = SAMPLE_TEXTURE2D_LOD(FSR_INPUT_TEXTURE, FSR_INPUT_SAMPLER, baseUV + texel, 0.0).rgb;
    float3 cL  = SAMPLE_TEXTURE2D_LOD(FSR_INPUT_TEXTURE, FSR_INPUT_SAMPLER, baseUV - float2(texel.x, 0.0), 0.0).rgb;
    float3 cR  = SAMPLE_TEXTURE2D_LOD(FSR_INPUT_TEXTURE, FSR_INPUT_SAMPLER, baseUV + float2(texel.x * 2.0, 0.0), 0.0).rgb;
    float3 cT  = SAMPLE_TEXTURE2D_LOD(FSR_INPUT_TEXTURE, FSR_INPUT_SAMPLER, baseUV - float2(0.0, texel.y), 0.0).rgb;
    float3 cB  = SAMPLE_TEXTURE2D_LOD(FSR_INPUT_TEXTURE, FSR_INPUT_SAMPLER, baseUV + float2(0.0, texel.y * 2.0), 0.0).rgb;

    return _UnboundApplyEasuCore(c00, c10, c01, c11, cL, cR, cT, cB, f);
}

float3 ApplyEASU(float2 positionSS)
{
    float2 uv = (positionSS + 0.5) * _BlitTexture_TexelSize.xy;
    float2 texel = _BlitTexture_TexelSize.xy;
    float2 f = frac(positionSS);

    float3 c00 = SAMPLE_TEXTURE2D_LOD(FSR_INPUT_TEXTURE, FSR_INPUT_SAMPLER, uv, 0.0).rgb;
    float3 c10 = SAMPLE_TEXTURE2D_LOD(FSR_INPUT_TEXTURE, FSR_INPUT_SAMPLER, uv + float2(texel.x, 0.0), 0.0).rgb;
    float3 c01 = SAMPLE_TEXTURE2D_LOD(FSR_INPUT_TEXTURE, FSR_INPUT_SAMPLER, uv + float2(0.0, texel.y), 0.0).rgb;
    float3 c11 = SAMPLE_TEXTURE2D_LOD(FSR_INPUT_TEXTURE, FSR_INPUT_SAMPLER, uv + texel, 0.0).rgb;
    float3 cL  = SAMPLE_TEXTURE2D_LOD(FSR_INPUT_TEXTURE, FSR_INPUT_SAMPLER, uv - float2(texel.x, 0.0), 0.0).rgb;
    float3 cR  = SAMPLE_TEXTURE2D_LOD(FSR_INPUT_TEXTURE, FSR_INPUT_SAMPLER, uv + float2(texel.x, 0.0), 0.0).rgb;
    float3 cT  = SAMPLE_TEXTURE2D_LOD(FSR_INPUT_TEXTURE, FSR_INPUT_SAMPLER, uv - float2(0.0, texel.y), 0.0).rgb;
    float3 cB  = SAMPLE_TEXTURE2D_LOD(FSR_INPUT_TEXTURE, FSR_INPUT_SAMPLER, uv + float2(0.0, texel.y), 0.0).rgb;

    return _UnboundApplyEasuCore(c00, c10, c01, c11, cL, cR, cT, cB, f);
}

float3 ApplyRCAS(uint2 ip, float sharpness)
{
    int2 p = int2(ip);
    float3 e = LOAD_TEXTURE2D_LOD(FSR_INPUT_TEXTURE, p, 0).rgb;
    float3 b = LOAD_TEXTURE2D_LOD(FSR_INPUT_TEXTURE, p + int2(0, -1), 0).rgb;
    float3 d = LOAD_TEXTURE2D_LOD(FSR_INPUT_TEXTURE, p + int2(-1, 0), 0).rgb;
    float3 f = LOAD_TEXTURE2D_LOD(FSR_INPUT_TEXTURE, p + int2(1, 0), 0).rgb;
    float3 h = LOAD_TEXTURE2D_LOD(FSR_INPUT_TEXTURE, p + int2(0, 1), 0).rgb;

    float3 mn = min(min(b, d), min(f, h));
    float3 mx = max(max(b, d), max(f, h));
    float3 hitMin = min(mn, e) / max(4.0 * mx, float3(FLT_EPS, FLT_EPS, FLT_EPS));
    float3 hitMax = (1.0 - max(mx, e)) / max(4.0 * mn - 4.0, float3(-FLT_EPS, -FLT_EPS, -FLT_EPS));
    float3 lobeRGB = max(-hitMin, hitMax);
    float lobe = max(-0.1875, min(max(lobeRGB.r, max(lobeRGB.g, lobeRGB.b)), 0.0)) * saturate(sharpness);
    return (lobe * (b + d + f + h) + e) / (4.0 * lobe + 1.0);
}

#endif
