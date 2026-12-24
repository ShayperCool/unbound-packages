#ifndef UNBOUND_POSTFX_COLORS_HLSL
#define UNBOUND_POSTFX_COLORS_HLSL

#include "ACES.hlsl"

#define LUT_SPACE_ENCODE(x) LinearToLogC(x)
#define LUT_SPACE_DECODE(x) LogCToLinear(x)

static const float3 LumaCoeff = float3(0.2126729, 0.7151522, 0.0721750);

float Luminance(float3 linearRgb)
{
    return dot(linearRgb, LumaCoeff);
}

float3 LinearToSRGB(float3 c)
{
    float3 lo = c * 12.92;
    float3 hi = 1.055 * PositivePow(c, 1.0 / 2.4) - 0.055;
    return lerp(hi, lo, step(c, 0.0031308));
}

float3 SRGBToLinear(float3 c)
{
    float3 lo = c / 12.92;
    float3 hi = PositivePow((c + 0.055) / 1.055, 2.4);
    return lerp(hi, lo, step(c, 0.04045));
}

float3 LinearToLogC(float3 x)
{
    x = max(x, 0.0);
    // ARRI LogC3 (EI 800) with linear toe below cut = 0.011361
    float3 lo = 5.301883 * x + 0.092819;
    float3 hi = 0.244161 * log10(max(5.555556 * x + 0.047996, 1e-6)) + 0.386036;
    return lerp(lo, hi, step(0.011361, x));
}

float3 LogCToLinear(float3 x)
{
    // Inverse ARRI LogC3 (EI 800), cut_log = 5.301883 * 0.011361 + 0.092819 = 0.153054
    float3 lo = (x - 0.092819) / 5.301883;
    float3 hi = (pow(10.0, (x - 0.386036) / 0.244161) - 0.047996) / 5.555556;
    return max(lerp(lo, hi, step(0.153054, x)), 0.0);
}

float3 RgbToHsv(float3 c)
{
    float4 K = float4(0.0, -1.0 / 3.0, 2.0 / 3.0, -1.0);
    float4 p = lerp(float4(c.bg, K.wz), float4(c.gb, K.xy), step(c.b, c.g));
    float4 q = lerp(float4(p.xyw, c.r), float4(c.r, p.yzx), step(p.x, c.r));
    float d = q.x - min(q.w, q.y);
    float e = 1.0e-10;
    return float3(abs(q.z + (q.w - q.y) / (6.0 * d + e)), d / (q.x + e), q.x);
}

float3 HsvToRgb(float3 c)
{
    float4 K = float4(1.0, 2.0 / 3.0, 1.0 / 3.0, 3.0);
    float3 p = abs(frac(c.xxx + K.xyz) * 6.0 - K.www);
    return c.z * lerp(K.xxx, saturate(p - K.xxx), c.y);
}

float RotateHue(float value, float low, float hi)
{
    return (value < low) ? value + hi : (value > hi) ? value - hi : value;
}

float3 WhiteBalance(float3 c, float3 balance)
{
    // Linear sRGB -> CAT02 LMS -> scale -> Linear sRGB (explicit row dots)
    float3 lms = float3(
        dot(float3(0.3904054, 0.5499412, 0.0089263), c),
        dot(float3(0.0708415, 0.9631718, 0.0013578), c),
        dot(float3(0.0231082, 0.1280217, 0.9362454), c)
    );
    lms *= balance;
    return float3(
        dot(float3( 2.8584787, -1.6287924, -0.0248910), lms),
        dot(float3(-0.2101826,  1.1582004,  0.0003243), lms),
        dot(float3(-0.0418120, -0.1181689,  1.0686740), lms)
    );
}

float3 NeutralCurve(float3 x, float a, float b, float c, float d, float e, float f)
{
    return ((x * (a * x + c * b) + d * e) / (x * (a * x + b) + d * f)) - e / f;
}

float3 NeutralTonemap(float3 x)
{
    const float a = 0.2;
    const float b = 0.29;
    const float c = 0.24;
    const float d = 0.272;
    const float e = 0.02;
    const float f = 0.3;
    const float whiteLevel = 5.3;
    const float whiteClip = 1.0;

    float3 whiteScale = (1.0).xxx / NeutralCurve(whiteLevel, a, b, c, d, e, f);
    x = NeutralCurve(x * whiteScale, a, b, c, d, e, f);
    x *= whiteScale;
    x /= whiteClip.xxx;
    return saturate(x);
}

float EvalHableSegment(float x, float4 segA, float4 segB)
{
    float x0 = (x - segA.x) * segA.z;
    float y0 = (x0 > 0.0) ? exp(segB.x + segB.y * log(x0)) : 0.0;
    return y0 * segA.w + segA.y;
}

float3 CustomTonemap(float3 x, float4 curve, float4 toeA, float4 toeB, float4 midA, float4 midB, float4 shoA, float4 shoB)
{
    float3 normX = max(x, 0.0) * curve.x;
    float3 o;
    o.r = normX.r < curve.y ? EvalHableSegment(normX.r, toeA, toeB) : (normX.r < curve.z ? EvalHableSegment(normX.r, midA, midB) : EvalHableSegment(normX.r, shoA, shoB));
    o.g = normX.g < curve.y ? EvalHableSegment(normX.g, toeA, toeB) : (normX.g < curve.z ? EvalHableSegment(normX.g, midA, midB) : EvalHableSegment(normX.g, shoA, shoB));
    o.b = normX.b < curve.y ? EvalHableSegment(normX.b, toeA, toeB) : (normX.b < curve.z ? EvalHableSegment(normX.b, midA, midB) : EvalHableSegment(normX.b, shoA, shoB));
    return saturate(o);
}

float3 ApplyLut2D(TEXTURE2D_ARGS(tex, samplerTex), float3 uvw, float3 scaleOffset)
{
    // uvw in [0,1]^3, scaleOffset = (1/width, 1/height, height - 1)
    uvw.z *= scaleOffset.z;
    float shift = floor(uvw.z);
    uvw.xy = uvw.xy * scaleOffset.z * scaleOffset.xy + scaleOffset.xy * 0.5;
    uvw.x += shift * scaleOffset.y;
    float3 c0 = SAMPLE_TEXTURE2D_LOD(tex, samplerTex, uvw.xy, 0).rgb;
    float3 c1 = SAMPLE_TEXTURE2D_LOD(tex, samplerTex, uvw.xy + float2(scaleOffset.y, 0.0), 0).rgb;
    return lerp(c0, c1, uvw.z - shift);
}

float3 ApplyLut3D(TEXTURE3D_ARGS(tex, samplerTex), float3 uvw, float2 scaleOffset)
{
    uvw = uvw * ((scaleOffset.y) / (scaleOffset.y + 1.0)) + 0.5 * scaleOffset.x;
    return SAMPLE_TEXTURE3D_LOD(tex, samplerTex, uvw, 0).rgb;
}

float3 QuadraticThreshold(float3 color, float threshold, float3 curve)
{
    float br = Max3(color.r, color.g, color.b);
    float rq = clamp(br - curve.x, 0.0, curve.y);
    rq = curve.z * rq * rq;
    color *= max(rq, br - threshold) / max(br, EPSILON);
    return color;
}

#endif
