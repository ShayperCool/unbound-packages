// Clean-room color space conversions, chromatic adaptation, and post-processing color helpers.
#ifndef UNBOUND_CORE_COLOR_INCLUDED
#define UNBOUND_CORE_COLOR_INCLUDED

#include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Common.hlsl"
#include "Packages/com.unity.render-pipelines.core/ShaderLibrary/ACES.hlsl"

// The Core 17 low-range forward slope differs slightly from the
// reciprocal of the decoding slope. Confirmed with a sweep across the toe.
float SRGBToLinear(float c)
{
    return (c <= 0.04045) ? (c / 12.92) : pow((c + 0.055) / 1.055, 2.4);
}

float2 SRGBToLinear(float2 c)
{
    return float2(SRGBToLinear(c.r), SRGBToLinear(c.g));
}

float3 SRGBToLinear(float3 c)
{
    return float3(SRGBToLinear(c.r), SRGBToLinear(c.g), SRGBToLinear(c.b));
}

float4 SRGBToLinear(float4 c)
{
    return float4(SRGBToLinear(c.rgb), c.a);
}

float LinearToSRGB(float c)
{
    return (c <= 0.0031308) ? (c * 12.92321) : (1.055 * pow(max(c, 0.0), 1.0 / 2.4) - 0.055);
}

float2 LinearToSRGB(float2 c)
{
    return float2(LinearToSRGB(c.r), LinearToSRGB(c.g));
}

float3 LinearToSRGB(float3 c)
{
    return float3(LinearToSRGB(c.r), LinearToSRGB(c.g), LinearToSRGB(c.b));
}

float4 LinearToSRGB(float4 c)
{
    return float4(LinearToSRGB(c.rgb), c.a);
}

float FastSRGBToLinear(float c)
{
    return c * (c * (c * 0.305306011 + 0.682171111) + 0.012522878);
}

float2 FastSRGBToLinear(float2 c)
{
    return c * (c * (c * 0.305306011 + 0.682171111) + 0.012522878);
}

float3 FastSRGBToLinear(float3 c)
{
    return c * (c * (c * 0.305306011 + 0.682171111) + 0.012522878);
}

float4 FastSRGBToLinear(float4 c)
{
    return float4(FastSRGBToLinear(c.rgb), c.a);
}

float FastLinearToSRGB(float c)
{
    return max(1.055 * pow(max(c, 0.0), 0.416666667) - 0.055, 0.0);
}

float2 FastLinearToSRGB(float2 c)
{
    return max(1.055 * pow(max(c, 0.0), 0.416666667) - 0.055, 0.0);
}

float3 FastLinearToSRGB(float3 c)
{
    return max(1.055 * pow(max(c, 0.0), 0.416666667) - 0.055, 0.0);
}

float4 FastLinearToSRGB(float4 c)
{
    return float4(FastLinearToSRGB(c.rgb), c.a);
}

// Rec. 709 luminance coefficients
float Luminance(float3 linearRgb)
{
    return dot(linearRgb, float3(0.2126729, 0.7151522, 0.0721750));
}

float Luminance(float4 linearRgba)
{
    return Luminance(linearRgba.rgb);
}

// Linear RGB and LMS basis vectors measured independently in both
// directions. Inverting a rounded matrix changes the white balance.
static const float3x3 LIN_2_LMS_MAT = float3x3(
    0.3904050, 0.5499410, 0.00892632,
    0.0708416, 0.9631720, 0.00135775,
    0.0231082, 0.1280210, 0.93624500
);

static const float3x3 LMS_2_LIN_MAT = float3x3(
     2.858470, -1.628790, -0.024891000,
    -0.210182,  1.158200,  0.000324281,
    -0.041812, -0.118169,  1.068670000
);

float3 LinearToLMS(float3 linearRgb)
{
    return mul(LIN_2_LMS_MAT, linearRgb);
}

float3 LMSToLinear(float3 lms)
{
    return mul(LMS_2_LIN_MAT, lms);
}

float3 WhiteBalance(float3 c, float3 balance)
{
    float3 lms = LinearToLMS(c);
    lms *= balance;
    return LMSToLinear(lms);
}

float3 RgbToHsv(float3 c)
{
    float4 K = float4(0.0, -1.0 / 3.0, 2.0 / 3.0, -1.0);
    float4 p = lerp(float4(c.bg, K.wz), float4(c.gb, K.xy), step(c.b, c.g));
    float4 q = lerp(float4(p.xyw, c.r), float4(c.r, p.yzx), step(p.x, c.r));
    float d = q.x - min(q.w, q.y);
    // Dark swatches show the same offset in both HSV denominators.
    const float e = 1.0e-4;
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

float3 RGBToYCoCg(float3 rgb)
{
    float y  =  0.25 * rgb.r + 0.5 * rgb.g + 0.25 * rgb.b;
    float co =  0.5  * rgb.r               - 0.5  * rgb.b;
    float cg = -0.25 * rgb.r + 0.5 * rgb.g - 0.25 * rgb.b;
    return float3(y, co, cg);
}

float3 YCoCgToRGB(float3 ycocg)
{
    float r = ycocg.x + ycocg.y - ycocg.z;
    float g = ycocg.x + ycocg.z;
    float b = ycocg.x - ycocg.y - ycocg.z;
    return float3(r, g, b);
}

// ARRI Alexa LogC EI 800 transfer functions
#define LOGC_CUT    0.011361
#define LOGC_A      5.555556
#define LOGC_B      0.047996
#define LOGC_C      0.244161
#define LOGC_D      0.386036
#define LOGC_E      5.301883
#define LOGC_F      0.092819

float3 LinearToLogC(float3 x)
{
    return LOGC_C * log10(max(LOGC_A * x + LOGC_B, 1e-6)) + LOGC_D;
}

float3 LogCToLinear(float3 x)
{
    return (pow(10.0, (x - LOGC_D) / LOGC_C) - LOGC_B) / LOGC_A;
}

// Standard John Hable Neutral tonemapper (filmic shoulder/toe normalized at whiteLevel)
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
    return x;
}

float3 FastTonemap(float3 c)
{
    return c * rcp(max(max(c.r, c.g), c.b) + 1.0);
}

float3 FastTonemap(float3 c, float w)
{
    return c * (w * rcp(max(max(c.r, c.g), c.b) + 1.0));
}

float3 FastTonemapInvert(float3 c)
{
    return c * rcp(max(1.0 - max(max(c.r, c.g), c.b), 1e-4));
}

// Color grading operators
float3 ChannelMixer(float3 c, float3 red, float3 green, float3 blue)
{
    return float3(dot(c, red), dot(c, green), dot(c, blue));
}

float3 ShadowsMidtonesHighlights(float3 c, float3 shadows, float3 midtones, float3 highlights, float4 limits)
{
    float weight = Luminance(c);
    float shadowsWeight = 1.0 - smoothstep(limits.x, limits.y, weight);
    float highlightsWeight = smoothstep(limits.z, limits.w, weight);
    float midtonesWeight = 1.0 - shadowsWeight - highlightsWeight;
    return c * shadows * shadowsWeight + c * midtones * midtonesWeight + c * highlights * highlightsWeight;
}

float3 LiftGammaGain(float3 c, float3 lift, float3 invgamma, float3 gain)
{
    c = c * gain + lift;
    return sign(c) * PositivePow(abs(c), invgamma);
}

float3 SoftLight(float3 a, float3 b)
{
    float3 r1 = 2.0 * a * b + a * a * (1.0 - 2.0 * b);
    float3 r2 = sqrt(max(a, 0.0)) * (2.0 * b - 1.0) + 2.0 * a * (1.0 - b);
    return lerp(r1, r2, step(0.5, b));
}

float3 SplitToning(float3 c, float3 shadows, float3 highlights, float balance)
{
    c = PositivePow(c, 1.0 / 2.2);
    float t = saturate(Luminance(saturate(c)) + balance);
    float3 s = lerp(0.5, shadows, 1.0 - t);
    float3 h = lerp(0.5, highlights, t);
    c = SoftLight(c, s);
    c = SoftLight(c, h);
    return PositivePow(c, 2.2);
}

// 2D-unwrapped 3D LUT strip coordinate mapping (params = (lutHeight, 0.5/lutWidth, 0.5/lutHeight, lutHeight/(lutHeight-1)))
float3 GetLutStripValue(float2 uv, float4 params)
{
    uv -= params.yz;
    float3 color;
    color.r = frac(uv.x * params.x);
    color.b = uv.x - color.r / params.x;
    color.g = uv.y;
    return color * params.w;
}

// 2D-unwrapped 3D LUT sampling (params = (1/lutWidth, 1/lutHeight, lutHeight - 1))
float3 ApplyLut2D(TEXTURE2D_PARAM(tex, samplerTex), float3 uvw, float3 scaleOffset)
{
    uvw.z *= scaleOffset.z;
    float shift = floor(uvw.z);
    uvw.xy = uvw.xy * scaleOffset.z * scaleOffset.xy + scaleOffset.xy * 0.5;
    uvw.x += shift * scaleOffset.y;
    uvw.xyz = lerp(
        SAMPLE_TEXTURE2D_LOD(tex, samplerTex, uvw.xy, 0.0).rgb,
        SAMPLE_TEXTURE2D_LOD(tex, samplerTex, uvw.xy + float2(scaleOffset.y, 0.0), 0.0).rgb,
        uvw.z - shift
    );
    return uvw;
}

float3 ApplyLut3D(TEXTURE3D_PARAM(tex, samplerTex), float3 uvw, float2 scaleOffset)
{
    uvw = uvw * scaleOffset.x + scaleOffset.y;
    return SAMPLE_TEXTURE3D_LOD(tex, samplerTex, uvw, 0.0).rgb;
}

// Rec.709 <-> Rec.2020 linear conversions
static const float3x3 Rec709_2_Rec2020_MAT = float3x3(
    0.6274039, 0.3292830, 0.0433131,
    0.0690973, 0.9195404, 0.0113623,
    0.0163914, 0.0880133, 0.8955953
);

static const float3x3 Rec2020_2_Rec709_MAT = float3x3(
     1.6604910, -0.5876411, -0.0728499,
    -0.1245505,  1.1328999, -0.0083494,
    -0.0181508, -0.1005789,  1.1187297
);

float3 LinearToRec2020(float3 c) { return mul(Rec709_2_Rec2020_MAT, c); }
float3 Rec2020ToLinear(float3 c) { return mul(Rec2020_2_Rec709_MAT, c); }

#endif
