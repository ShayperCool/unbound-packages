// MIT License - Clean-room Unbound Universal RP Subpixel Morphological Anti-Aliasing core passes.
#ifndef UNBOUND_URP_SMAA_CORE_INCLUDED
#define UNBOUND_URP_SMAA_CORE_INCLUDED

#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

#ifndef SMAA_THRESHOLD
    #define SMAA_THRESHOLD 0.1h
#endif
#ifndef SMAA_MAX_SEARCH_STEPS
    #define SMAA_MAX_SEARCH_STEPS 8
#endif

half SmaaLuminance(half3 c)
{
    return dot(c, half3(0.2126h, 0.7152h, 0.0722h));
}

half2 SMAALumaEdgeDetection(float2 uv, float2 texelSize, TEXTURE2D(colorTex), SAMPLER(colorSampler))
{
    half L = SmaaLuminance((half3)SAMPLE_TEXTURE2D(colorTex, colorSampler, uv).rgb);
    half Lleft = SmaaLuminance((half3)SAMPLE_TEXTURE2D(colorTex, colorSampler, uv + float2(-texelSize.x, 0.0)).rgb);
    half Ltop = SmaaLuminance((half3)SAMPLE_TEXTURE2D(colorTex, colorSampler, uv + float2(0.0, -texelSize.y)).rgb);
    half2 delta = abs(half2(L - Lleft, L - Ltop));
    half2 edges = step(SMAA_THRESHOLD, delta);
    return edges;
}

half2 SMAAColorEdgeDetection(float2 uv, float2 texelSize, TEXTURE2D(colorTex), SAMPLER(colorSampler))
{
    half3 C = (half3)SAMPLE_TEXTURE2D(colorTex, colorSampler, uv).rgb;
    half3 Cleft = (half3)SAMPLE_TEXTURE2D(colorTex, colorSampler, uv + float2(-texelSize.x, 0.0)).rgb;
    half3 Ctop = (half3)SAMPLE_TEXTURE2D(colorTex, colorSampler, uv + float2(0.0, -texelSize.y)).rgb;
    half3 tL = abs(C - Cleft);
    half3 tT = abs(C - Ctop);
    half deltaL = max(max(tL.r, tL.g), tL.b);
    half deltaT = max(max(tT.r, tT.g), tT.b);
    return step(SMAA_THRESHOLD, half2(deltaL, deltaT));
}

half4 SMAABlendingWeightCalculation(float2 uv, float2 texelSize, TEXTURE2D(edgesTex), SAMPLER(edgesSampler))
{
    half2 e = (half2)SAMPLE_TEXTURE2D(edgesTex, edgesSampler, uv).rg;
    half4 weights = half4(0.0h, 0.0h, 0.0h, 0.0h);

    if (e.g > 0.0h)
    {
        float leftDist = 0.0;
        float rightDist = 0.0;
        for (int i = 1; i <= SMAA_MAX_SEARCH_STEPS; ++i)
        {
            if (SAMPLE_TEXTURE2D(edgesTex, edgesSampler, uv - float2(texelSize.x * (float)i, 0.0)).g > 0.5)
                leftDist += 1.0;
            if (SAMPLE_TEXTURE2D(edgesTex, edgesSampler, uv + float2(texelSize.x * (float)i, 0.0)).g > 0.5)
                rightDist += 1.0;
        }
        float total = max(leftDist + rightDist + 1.0, 1.0);
        weights.r = (half)saturate(leftDist / (total * 2.0));
        weights.g = (half)saturate(rightDist / (total * 2.0));
    }

    if (e.r > 0.0h)
    {
        float upDist = 0.0;
        float downDist = 0.0;
        for (int j = 1; j <= SMAA_MAX_SEARCH_STEPS; ++j)
        {
            if (SAMPLE_TEXTURE2D(edgesTex, edgesSampler, uv - float2(0.0, texelSize.y * (float)j)).r > 0.5)
                upDist += 1.0;
            if (SAMPLE_TEXTURE2D(edgesTex, edgesSampler, uv + float2(0.0, texelSize.y * (float)j)).r > 0.5)
                downDist += 1.0;
        }
        float total = max(upDist + downDist + 1.0, 1.0);
        weights.b = (half)saturate(upDist / (total * 2.0));
        weights.a = (half)saturate(downDist / (total * 2.0));
    }
    return weights;
}

half4 SMAANeighborhoodBlending(float2 uv, float2 texelSize, TEXTURE2D(colorTex), SAMPLER(colorSampler), TEXTURE2D(blendTex), SAMPLER(blendSampler))
{
    half4 a;
    a.x = (half)SAMPLE_TEXTURE2D(blendTex, blendSampler, uv + float2(texelSize.x, 0.0)).a;
    a.y = (half)SAMPLE_TEXTURE2D(blendTex, blendSampler, uv + float2(0.0, texelSize.y)).g;
    a.wz = (half2)SAMPLE_TEXTURE2D(blendTex, blendSampler, uv).xz;

    half4 center = (half4)SAMPLE_TEXTURE2D(colorTex, colorSampler, uv);
    if (dot(a, half4(1.0h, 1.0h, 1.0h, 1.0h)) < 1e-4h)
        return center;

    bool horizontal = max(a.x, a.z) > max(a.y, a.w);
    float2 offset = horizontal ? float2(texelSize.x, 0.0) : float2(0.0, texelSize.y);
    half2 w = horizontal ? a.xz : a.yw;
    half wSum = max(w.x + w.y, 1e-4h);
    w /= wSum;

    half4 cPos = (half4)SAMPLE_TEXTURE2D(colorTex, colorSampler, uv + offset * (float)w.x);
    half4 cNeg = (half4)SAMPLE_TEXTURE2D(colorTex, colorSampler, uv - offset * (float)w.y);
    return lerp(cNeg, cPos, w.x);
}

#endif
