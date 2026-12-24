#ifndef UNBOUND_URP_NEUTRAL_TONEMAP_INCLUDED
#define UNBOUND_URP_NEUTRAL_TONEMAP_INCLUDED

float3 NeutralCurve(float3 x)
{
    const float a = 0.2, b = 0.29, c = 0.24, d = 0.272, e = 0.02, f = 0.3;
    return (x * (a * x + c * b) + d * e) / (x * (a * x + b) + d * f) - e / f;
}

float3 ApplyNeutralTonemap(float3 color)
{
    const float white = 5.3;
    float scale = rcp(NeutralCurve(white.xxx).x);
    // The reference white scales both axes. Preserve the shoulder above
    // display white in floating point LUTs and clamp at LDR output only.
    return NeutralCurve(max(color, 0.0) * scale) * scale;
}

#endif
