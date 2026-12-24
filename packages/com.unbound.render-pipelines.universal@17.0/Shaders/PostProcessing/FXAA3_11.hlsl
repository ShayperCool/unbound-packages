#ifndef UNBOUND_URP_FXAA_INCLUDED
#define UNBOUND_URP_FXAA_INCLUDED

#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

#ifndef FXAA_EDGE_THRESHOLD
    #define FXAA_EDGE_THRESHOLD 0.166
#endif
#ifndef FXAA_EDGE_THRESHOLD_MIN
    #define FXAA_EDGE_THRESHOLD_MIN 0.0625
#endif
#ifndef FXAA_SUBPIX_TRIM
    // An isolated white texel retains 35% of its value in the final pass.
    #define FXAA_SUBPIX_TRIM 0.65
#endif

float FxaaLuma(float3 rgb)
{
    return dot(rgb, float3(0.299, 0.587, 0.114));
}

float FxaaRead(TEXTURE2D(tex), SAMPLER(smp), float2 uv)
{
    return FxaaLuma(SAMPLE_TEXTURE2D_LOD(tex, smp, uv, 0).rgb);
}

// Walk along the edge, halfway between the two rows or columns that
// straddle it. A quarter of the cross-edge contrast marks an endpoint.
float2 FxaaEnd(TEXTURE2D(tex), SAMPLER(smp), float2 start, float2 stride, float mid, float threshold)
{
    const float distances[5] = { 1, 2.5, 4.5, 8.5, 20.5 };
    float distance = distances[0];
    float delta = FxaaRead(tex, smp, start + stride * distance) - mid;
    [unroll]
    for (int i = 1; i < 5; i++)
    {
        if (abs(delta) < threshold)
        {
            distance = distances[i];
            if (i < 4)
                delta = FxaaRead(tex, smp, start + stride * distance) - mid;
        }
    }
    return float2(distance, delta);
}

float3 FilterFxaa(TEXTURE2D(tex), SAMPLER(smp), float2 uv, float2 pixel, float3 color, float3 source)
{
    float2 x = float2(pixel.x, 0);
    float2 y = float2(0, pixel.y);
    float c = FxaaLuma(color);
    float l = FxaaRead(tex, smp, uv-x);
    float r = FxaaRead(tex, smp, uv+x);
    float t = FxaaRead(tex, smp, uv-y);
    float b = FxaaRead(tex, smp, uv+y);
    float hi = max(c, max(max(l, r), max(t, b)));
    float lo = min(c, min(min(l, r), min(t, b)));
    if (hi - lo < max(FXAA_EDGE_THRESHOLD_MIN, hi * FXAA_EDGE_THRESHOLD))
        return color;

    float tl = FxaaRead(tex, smp, uv-x-y);
    float tr = FxaaRead(tex, smp, uv+x-y);
    float bl = FxaaRead(tex, smp, uv-x+y);
    float br = FxaaRead(tex, smp, uv+x+y);
    float horizontal = abs(tl + bl - 2*l) + 2*abs(t + b - 2*c) + abs(tr + br - 2*r);
    float vertical = abs(tl + tr - 2*t) + 2*abs(l + r - 2*c) + abs(bl + br - 2*b);
    bool alongX = horizontal >= vertical;
    float neg = alongX ? t : l;
    float pos = alongX ? b : r;
    bool useNeg = abs(neg - c) >= abs(pos - c);
    float across = useNeg ? neg : pos;
    float2 normal = (alongX ? y : x) * (useNeg ? -1 : 1);
    float2 tangent = alongX ? x : y;
    float2 start = uv + normal * 0.5;
    float mid = (across + c) * 0.5;
    float threshold = abs(across - c) * 0.25;
    float2 first = FxaaEnd(tex, smp, start, -tangent, mid, threshold);
    float2 last = FxaaEnd(tex, smp, start, tangent, mid, threshold);
    float2 nearEnd = first.x < last.x ? first : last;
    float edge = (nearEnd.y < 0) != (c < mid) ? 0.5 - nearEnd.x / (first.x + last.x) : 0;

    float average = (2*(t + b + l + r) + tl + tr + bl + br) / 12;
    float subpixel = smoothstep(0, hi - lo, abs(average - c));
    float blend = max(edge, FXAA_SUBPIX_TRIM * subpixel * subpixel);
    float3 filtered = SAMPLE_TEXTURE2D_LOD(tex, smp, uv + normal * blend, 0).rgb;
    // The offset fetch includes the original center texel. Replace its
    // contribution with the sharpened center when both filters are active.
    return filtered + (1.0 - blend) * (color - source);
}

half4 ApplyFXAA(TEXTURE2D(tex), SAMPLER(smp), float2 uv, float2 pixel)
{
    half4 center = SAMPLE_TEXTURE2D(tex, smp, uv);
    return half4(FilterFxaa(tex, smp, uv, pixel, center.rgb, center.rgb), center.a);
}

#endif
