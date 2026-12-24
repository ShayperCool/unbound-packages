#ifndef UNBOUND_POSTFX_SMAA_HLSL
#define UNBOUND_POSTFX_SMAA_HLSL

float4 SmaaEdgeDetect(TEXTURE2D_ARGS(tex, samplerTex), float2 uv, float2 texelSize, float threshold)
{
    float3 c  = SAMPLE_TEXTURE2D(tex, samplerTex, uv).rgb;
    float3 cL = SAMPLE_TEXTURE2D(tex, samplerTex, uv - float2(texelSize.x, 0.0)).rgb;
    float3 cT = SAMPLE_TEXTURE2D(tex, samplerTex, uv - float2(0.0, texelSize.y)).rgb;
    float dL = max(max(abs(c.r - cL.r), abs(c.g - cL.g)), abs(c.b - cL.b));
    float dT = max(max(abs(c.r - cT.r), abs(c.g - cT.g)), abs(c.b - cT.b));
    return float4(step(threshold, dL), step(threshold, dT), 0.0, 1.0);
}

float SmaaSearchAxis(TEXTURE2D_ARGS(edgesTex, samplerEdges), float2 uv, float2 stepDir, int maxSteps, int channel)
{
    float dist = 0.0;
    for (int s = 1; s <= maxSteps; s++)
    {
        float2 e = SAMPLE_TEXTURE2D_LOD(edgesTex, samplerEdges, uv + stepDir * float(s), 0).rg;
        float val = channel == 0 ? e.r : e.g;
        if (val < 0.5)
            break;
        dist = float(s);
    }
    return dist;
}

float4 SmaaBlendWeights(TEXTURE2D_ARGS(edgesTex, samplerEdges), TEXTURE2D_ARGS(areaTex, samplerArea), TEXTURE2D_ARGS(searchTex, samplerSearch), float2 uv, float2 texelSize)
{
    float2 e = SAMPLE_TEXTURE2D(edgesTex, samplerEdges, uv).rg;
    float4 w = float4(0.0, 0.0, 0.0, 0.0);
    if (e.g > 0.0)
    {
        float dL = SmaaSearchAxis(TEXTURE2D_PARAM(edgesTex, samplerEdges), uv, float2(-texelSize.x, 0.0), 8, 1);
        float dR = SmaaSearchAxis(TEXTURE2D_PARAM(edgesTex, samplerEdges), uv, float2( texelSize.x, 0.0), 8, 1);
        float e1 = SAMPLE_TEXTURE2D_LOD(edgesTex, samplerEdges, uv - float2((dL + 1.0) * texelSize.x, 0.0), 0).r;
        float e2 = SAMPLE_TEXTURE2D_LOD(edgesTex, samplerEdges, uv + float2((dR + 1.0) * texelSize.x, 0.0), 0).r;
        float2 areaUv = float2((dL / 16.0 + floor(e1 * 3.0 + 0.5) * 0.2), (dR / 16.0 + floor(e2 * 3.0 + 0.5) * 0.2));
        w.rg = SAMPLE_TEXTURE2D_LOD(areaTex, samplerArea, saturate(areaUv), 0).rg;
    }
    if (e.r > 0.0)
    {
        float dU = SmaaSearchAxis(TEXTURE2D_PARAM(edgesTex, samplerEdges), uv, float2(0.0, -texelSize.y), 8, 0);
        float dD = SmaaSearchAxis(TEXTURE2D_PARAM(edgesTex, samplerEdges), uv, float2(0.0,  texelSize.y), 8, 0);
        float e1 = SAMPLE_TEXTURE2D_LOD(edgesTex, samplerEdges, uv - float2(0.0, (dU + 1.0) * texelSize.y), 0).g;
        float e2 = SAMPLE_TEXTURE2D_LOD(edgesTex, samplerEdges, uv + float2(0.0, (dD + 1.0) * texelSize.y), 0).g;
        float2 areaUv = float2((dU / 16.0 + floor(e1 * 3.0 + 0.5) * 0.2), (dD / 16.0 + floor(e2 * 3.0 + 0.5) * 0.2));
        float sHint = SAMPLE_TEXTURE2D_LOD(searchTex, samplerSearch, saturate(float2(dU / 8.0, dD / 8.0)), 0).r;
        w.ba = SAMPLE_TEXTURE2D_LOD(areaTex, samplerArea, saturate(areaUv), 0).rg * (0.5 + 0.5 * sHint);
    }
    return w;
}

float4 SmaaNeighborhoodBlend(TEXTURE2D_ARGS(colorTex, samplerColor), TEXTURE2D_ARGS(blendTex, samplerBlend), float2 uv, float2 texelSize)
{
    float4 a;
    a.x = SAMPLE_TEXTURE2D(blendTex, samplerBlend, uv + float2(texelSize.x, 0.0)).a;
    a.y = SAMPLE_TEXTURE2D(blendTex, samplerBlend, uv + float2(0.0, texelSize.y)).g;
    a.wz = SAMPLE_TEXTURE2D(blendTex, samplerBlend, uv).xz;
    if (dot(a, float4(1.0, 1.0, 1.0, 1.0)) < 1e-5)
        return SAMPLE_TEXTURE2D(colorTex, samplerColor, uv);

    bool horiz = max(a.x, a.z) > max(a.y, a.w);
    float2 offset = horiz ? float2(texelSize.x, 0.0) : float2(0.0, texelSize.y);
    float2 weights = horiz ? a.xz : a.yw;
    float sum = max(weights.x + weights.y, 1e-5);
    weights /= sum;
    float4 c1 = SAMPLE_TEXTURE2D(colorTex, samplerColor, uv + offset * weights.x);
    float4 c2 = SAMPLE_TEXTURE2D(colorTex, samplerColor, uv - offset * weights.y);
    return lerp(c1, c2, 0.5);
}

#endif
