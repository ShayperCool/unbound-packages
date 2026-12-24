// Clean-room AMPAS ACES 1.0.3 color transforms, RRT, and ODT (RGBmonitor 100 nits dim).
// Based on the public AMPAS aces-dev v1.0.3 specification (S-2014-003 / S-2014-004 / RRT / ODT).
#ifndef UNBOUND_CORE_ACES_INCLUDED
#define UNBOUND_CORE_ACES_INCLUDED

#ifndef PI
#define PI 3.14159265358979323846
#endif

#ifndef HALF_MAX
#define HALF_MAX 65504.0
#endif

#define ACEScc_MAX      1.4679964
#define ACEScc_MIDGRAY  0.4135884
#define ACES_MIN        0.0
#define ACES_MAX        65504.0

// Rec.709 / sRGB D65 -> CIE 1931 XYZ
static const float3x3 sRGB_2_XYZ_MAT = float3x3(
    0.4124564, 0.3575761, 0.1804375,
    0.2126729, 0.7151522, 0.0721750,
    0.0193339, 0.1191920, 0.9503041
);

// CIE 1931 XYZ -> Rec.709 / sRGB D65
static const float3x3 XYZ_2_sRGB_MAT = float3x3(
     3.2409699419, -1.5373831776, -0.4986107603,
    -0.9692436363,  1.8759675015,  0.0415550574,
     0.0556300797, -0.2039769589,  1.0569715142
);

// Bradford chromatic adaptation D65 <-> ACES D60
static const float3x3 D65_2_D60_CAT = float3x3(
     1.01303,    0.00610531, -0.014971,
     0.00769823, 0.998165,   -0.00503203,
    -0.00284131, 0.00468516,  0.924507
);

static const float3x3 D60_2_D65_CAT = float3x3(
     0.987224,   -0.00611327, 0.0159533,
    -0.00759836,  1.00186,    0.00533002,
     0.00307257, -0.00509595, 1.08168
);

// CIE XYZ <-> ACES AP0 (AMPAS S-2014-004)
static const float3x3 XYZ_2_AP0_MAT = float3x3(
     1.0498110175,  0.0000000000, -0.0000974845,
    -0.4959030231,  1.3733130458,  0.0982400361,
     0.0000000000,  0.0000000000,  0.9912520182
);

static const float3x3 AP0_2_XYZ_MAT = float3x3(
     0.9525523959,  0.0000000000,  0.0000936786,
     0.3439664498,  0.7281660966, -0.0721325464,
     0.0000000000,  0.0000000000,  1.0088251844
);

// CIE XYZ <-> ACES AP1 (ACEScg)
static const float3x3 XYZ_2_AP1_MAT = float3x3(
     1.6410233797, -0.3248032942, -0.2364246952,
    -0.6636628587,  1.6153315917,  0.0167563477,
     0.0117218943, -0.0082844420,  0.9883948585
);

static const float3x3 AP1_2_XYZ_MAT = float3x3(
     0.6624541811,  0.1340042065,  0.1561876870,
     0.2722287168,  0.6740817658,  0.0536895174,
    -0.0055746495,  0.0040607335,  1.0103391003
);

// ACES AP0 <-> ACES AP1 (ACEScg)
static const float3x3 AP0_2_AP1_MAT = float3x3(
     1.4514393161, -0.2365107469, -0.2149285693,
    -0.0765537734,  1.1762296998, -0.0996759264,
     0.0083161484, -0.0060324498,  0.9977163014
);

static const float3x3 AP1_2_AP0_MAT = float3x3(
     0.6954522414,  0.1406786965,  0.1638690622,
     0.0447945634,  0.8596711185,  0.0955343182,
    -0.0055258826,  0.0040252103,  1.0015006723
);

// Rec.709 / sRGB D65 -> ACES AP0 D60 (XYZ_2_AP0 * D65_2_D60_CAT * sRGB_2_XYZ)
static const float3x3 sRGB_2_AP0_MAT = float3x3(
    0.4397010, 0.3829780, 0.1773350,
    0.0897923, 0.8134230, 0.0967616,
    0.0175440, 0.1115440, 0.8707040
);

// Inverse: ACES AP0 D60 -> Rec.709 / sRGB D65
static const float3x3 AP0_2_sRGB_MAT = float3x3(
     2.5216861867, -1.1341309882, -0.3875551985,
    -0.2764799142,  1.3727190877, -0.0962391734,
    -0.0153780649, -0.1529753359,  1.1683534008
);

// Rec.2020 D65 -> ACES AP0 D60
static const float3x3 Rec2020_2_AP0_MAT = float3x3(
    0.6790856347, 0.1577009146, 0.1632134507,
    0.0460020030, 0.8590546730, 0.0949433240,
   -0.0005739432, 0.0284677684, 0.9721061748
);

// AP1 luminance weights
static const float3 AP1_RGB2Y = float3(0.2722287168, 0.6740817658, 0.0536895174);

// RRT desaturation matrix (factor = 0.96 in AP1)
static const float3x3 RRT_SAT_MAT = float3x3(
    0.9708891487, 0.0269632706, 0.0021475807,
    0.0108891487, 0.9869632706, 0.0021475807,
    0.0108891487, 0.0269632706, 0.9621475807
);

// ODT desaturation matrix (factor = 0.93 in AP1)
static const float3x3 ODT_SAT_MAT = float3x3(
    0.9490560102, 0.0471857236, 0.0037582662,
    0.0190560102, 0.9771857236, 0.0037582662,
    0.0190560102, 0.0471857236, 0.9337582662
);

// Quadratic B-spline basis matrix for AMPAS segmented tonescale splines
static const float3x3 ACES_SPLINE_M = float3x3(
     0.5, -1.0, 0.5,
    -1.0,  1.0, 0.0,
     0.5,  0.5, 0.0
);

float3 unity_to_ACES(float3 x)
{
    return mul(sRGB_2_AP0_MAT, x);
}

float3 ACES_to_unity(float3 x)
{
    return mul(AP0_2_sRGB_MAT, x);
}

float3 ACES_to_ACEScg(float3 aces)
{
    return mul(AP0_2_AP1_MAT, aces);
}

float3 ACEScg_to_ACES(float3 acescg)
{
    return mul(AP1_2_AP0_MAT, acescg);
}

float3 LinearToACES(float3 x)
{
    return unity_to_ACES(x);
}

float3 ACESToLinear(float3 x)
{
    return ACES_to_unity(x);
}

float AcesLuminance(float3 acescg)
{
    return dot(acescg, AP1_RGB2Y);
}

// AMPAS S-2014-003 ACEScc <-> ACES AP0
float _aces_lin_to_acescc(float x)
{
    if (x <= 0.0)
        return -0.3584474886; // (log2(2^-16) + 9.72) / 17.52
    else if (x < 0.000030517578125) // 2^-15
        return (log2(0.0000152587890625 + x * 0.5) + 9.72) / 17.52;
    else
        return (log2(x) + 9.72) / 17.52;
}

float _acescc_to_lin(float x)
{
    if (x < -0.3013698630) // (9.72 - 15) / 17.52
        return (exp2(x * 17.52 - 9.72) - 0.0000152587890625) * 2.0;
    else if (x < ACEScc_MAX)
        return exp2(x * 17.52 - 9.72);
    else
        return HALF_MAX;
}

// Grading treats the log transfer and the basis change as separate operations.
// Applying a second matrix here changes saturation when contrast is non-unit.
float3 ACES_to_ACEScc(float3 aces)
{
    float3 v = clamp(aces, 0.0, HALF_MAX);
    return float3(_aces_lin_to_acescc(v.r), _aces_lin_to_acescc(v.g), _aces_lin_to_acescc(v.b));
}

float3 ACEScc_to_ACES(float3 v)
{
    return float3(_acescc_to_lin(v.r), _acescc_to_lin(v.g), _acescc_to_lin(v.b));
}

float3 ACEScg_to_ACEScc(float3 acescg) { return ACES_to_ACEScc(acescg); }
float3 ACEScc_to_ACEScg(float3 acescc) { return ACEScc_to_ACES(acescc); }

// --- AMPAS ACES 1.0.3 RRT helpers ---

float rgb_2_saturation(float3 rgb)
{
    float minrgb = min(min(rgb.r, rgb.g), rgb.b);
    float maxrgb = max(max(rgb.r, rgb.g), rgb.b);
    return (max(maxrgb, 1e-10) - max(minrgb, 1e-10)) / max(maxrgb, 1e-2);
}

float rgb_2_yc(float3 rgb, float ycRadiusWeight = 1.75)
{
    float r = rgb.r;
    float g = rgb.g;
    float b = rgb.b;
    float chroma = sqrt(max(b * (b - g) + g * (g - r) + r * (r - b), 0.0));
    return (b + g + r + ycRadiusWeight * chroma) / 3.0;
}

float rgb_2_hue(float3 rgb)
{
    float hue;
    if (rgb.r == rgb.g && rgb.g == rgb.b)
    {
        hue = 0.0;
    }
    else
    {
        hue = (180.0 / PI) * atan2(sqrt(3.0) * (rgb.g - rgb.b), 2.0 * rgb.r - rgb.g - rgb.b);
        if (hue < 0.0)
            hue += 360.0;
    }
    return hue;
}

float center_hue(float hue, float centerH)
{
    float hueCentered = hue - centerH;
    if (hueCentered < -180.0)
        hueCentered += 360.0;
    else if (hueCentered > 180.0)
        hueCentered -= 360.0;
    return hueCentered;
}

float sigmoid_shaper(float x)
{
    float t = max(1.0 - abs(x * 0.5), 0.0);
    float y = 1.0 + sign(x) * (1.0 - t * t);
    return y * 0.5;
}

float glow_fwd(float ycIn, float glowGainIn, float glowMid)
{
    if (ycIn <= (2.0 / 3.0) * glowMid)
        return glowGainIn;
    else if (ycIn >= 2.0 * glowMid)
        return 0.0;
    else
        return glowGainIn * (glowMid / ycIn - 0.5);
}

// 4th-order cubic B-spline shaper over width w centered at 0
float cubic_basis_shaper(float x, float w)
{
    float halfW = 0.5 * w;
    float qW = 0.25 * w;
    float knots[5] = { -halfW, -qW, 0.0, qW, halfW };

    float y = 0.0;
    if (x > knots[0] && x < knots[4])
    {
        float knotCoord = (x - knots[0]) * 4.0 / w;
        int j = (int)floor(knotCoord);
        float t = knotCoord - (float)j;

        float t2 = t * t;
        float t3 = t2 * t;
        if (j == 3)
            y = (-t3 + 3.0 * t2 - 3.0 * t + 1.0) / 6.0;
        else if (j == 2)
            y = (3.0 * t3 - 6.0 * t2 + 4.0) / 6.0;
        else if (j == 1)
            y = (-3.0 * t3 + 3.0 * t2 + 3.0 * t + 1.0) / 6.0;
        else if (j == 0)
            y = t3 / 6.0;
    }
    return y * 1.5;
}

// AMPAS 1.0.3 RRT Segmented Spline C5 (log10 domain -> OCES nits)
float segmented_spline_c5_fwd(float x)
{
    static const float coefsLow[6]  = { -4.0000000000, -4.0000000000, -3.1573765773, -0.4852499958, 1.8477324706, 1.8477324706 };
    static const float coefsHigh[6] = { -0.7185482425,  2.0810307172,  3.6681241237,  4.0000000000, 4.0000000000, 4.0000000000 };

    static const float2 minPoint = float2(-5.2601597, -4.0);         // log10(0.18 * 2^-15), log10(0.0001)
    static const float2 midPoint = float2(-0.74472749, 0.68124124); // log10(0.18),         log10(4.8)
    static const float2 maxPoint = float2( 4.6738124,  4.0);        // log10(0.18 * 2^18),  log10(10000.0)

    float logx = log10(max(x, 1e-10));
    float logy;

    if (logx <= minPoint.x)
    {
        logy = minPoint.y;
    }
    else if (logx < midPoint.x)
    {
        float knotCoord = 3.0 * (logx - minPoint.x) / (midPoint.x - minPoint.x);
        int j = min((int)floor(knotCoord), 2);
        float t = knotCoord - (float)j;
        float3 cf = float3(coefsLow[j], coefsLow[j + 1], coefsLow[j + 2]);
        float3 m = mul(ACES_SPLINE_M, cf);
        logy = t * t * m.x + t * m.y + m.z;
    }
    else if (logx < maxPoint.x)
    {
        float knotCoord = 3.0 * (logx - midPoint.x) / (maxPoint.x - midPoint.x);
        int j = min((int)floor(knotCoord), 2);
        float t = knotCoord - (float)j;
        float3 cf = float3(coefsHigh[j], coefsHigh[j + 1], coefsHigh[j + 2]);
        float3 m = mul(ACES_SPLINE_M, cf);
        logy = t * t * m.x + t * m.y + m.z;
    }
    else
    {
        logy = maxPoint.y;
    }

    return pow(10.0, logy);
}

// AMPAS 1.0.3 ODT 48-nit Segmented Spline C9 (OCES nits -> display nits [0.02..48.0])
float segmented_spline_c9_fwd(float x)
{
    static const float coefsLow[10] = {
        -1.6989700043, -1.6989700043, -1.4779000000, -1.2291000000, -0.8648000000,
        -0.4480000000,  0.0051800000,  0.4511080334,  0.9113744414,  0.9113744414
    };
    static const float coefsHigh[10] = {
         0.5154386965,  0.8470437783,  1.1358000000,  1.3802000000,  1.5197000000,
         1.5985000000,  1.6467000000,  1.6746091357,  1.6878733390,  1.6878733390
    };

    // log10(c5(0.18 * 2^-6.5)) = -2.5406236, log10(0.02) = -1.6989700
    // log10(4.8) = 0.68124124
    // log10(c5(0.18 * 2^+6.5)) =  3.0024768, log10(48.0) =  1.68124124
    static const float2 minPoint = float2(-2.5406236, -1.6989700);
    static const float2 midPoint = float2( 0.68124124, 0.68124124);
    static const float2 maxPoint = float2( 3.0024768,  1.68124124);
    static const float slopeHigh = 0.04;

    float logx = log10(max(x, 1e-10));
    float logy;

    if (logx <= minPoint.x)
    {
        logy = minPoint.y;
    }
    else if (logx < midPoint.x)
    {
        float knotCoord = 7.0 * (logx - minPoint.x) / (midPoint.x - minPoint.x);
        int j = min((int)floor(knotCoord), 6);
        float t = knotCoord - (float)j;
        float3 cf = float3(coefsLow[j], coefsLow[j + 1], coefsLow[j + 2]);
        float3 m = mul(ACES_SPLINE_M, cf);
        logy = t * t * m.x + t * m.y + m.z;
    }
    else if (logx < maxPoint.x)
    {
        float knotCoord = 7.0 * (logx - midPoint.x) / (maxPoint.x - midPoint.x);
        int j = min((int)floor(knotCoord), 6);
        float t = knotCoord - (float)j;
        float3 cf = float3(coefsHigh[j], coefsHigh[j + 1], coefsHigh[j + 2]);
        float3 m = mul(ACES_SPLINE_M, cf);
        logy = t * t * m.x + t * m.y + m.z;
    }
    else
    {
        logy = logx * slopeHigh + (maxPoint.y - slopeHigh * maxPoint.x);
    }

    return pow(10.0, logy);
}

float3 Y_2_linCV(float3 Y, float Ymax, float Ymin)
{
    return (Y - Ymin) / (Ymax - Ymin);
}

float3 XYZ_2_xyY(float3 XYZ)
{
    float divisor = max(XYZ.x + XYZ.y + XYZ.z, 1e-10);
    return float3(XYZ.x / divisor, XYZ.y / divisor, XYZ.y);
}

float3 xyY_2_XYZ(float3 xyY)
{
    float y = max(xyY.y, 1e-10);
    float X = xyY.x * xyY.z / y;
    float Y = xyY.z;
    float Z = (1.0 - xyY.x - xyY.y) * xyY.z / y;
    return float3(X, Y, Z);
}

float3 darkSurround_to_dimSurround(float3 linearCV)
{
    float3 XYZ = mul(AP1_2_XYZ_MAT, linearCV);
    if (XYZ.y <= 1e-10)
        return float3(0.0, 0.0, 0.0);
    // Algebraically identical to XYZ -> xyY -> Y^0.9811 -> XYZ without 0/0 singularity at black.
    float Y = clamp(XYZ.y, 1e-10, HALF_MAX);
    XYZ *= pow(Y, 0.9811) / Y;
    return mul(XYZ_2_AP1_MAT, XYZ);
}

// AMPAS ACES 1.0.3 Reference Rendering Transform (AP0 linear -> OCES AP1 nits)
float3 PrepareRRT(float3 aces, bool fitted)
{
    // Glow module
    float saturation = rgb_2_saturation(aces);
    float ycIn = rgb_2_yc(aces);
    float s = sigmoid_shaper((saturation - 0.4) / 0.2);
    float addedGlow = 1.0 + glow_fwd(ycIn, 0.05 * s, 0.08);
    aces *= addedGlow;

    // Red modifier
    float hue = rgb_2_hue(aces);
    float centeredHue = center_hue(hue, 0.0);
    float red = smoothstep(0.0, 1.0, 1.0 - abs(centeredHue) / 67.5);
    float hueWeight = fitted ? red * red : cubic_basis_shaper(centeredHue, 135.0);
    aces.r += hueWeight * saturation * (0.03 - aces.r) * (1.0 - 0.82);

    // Clamp negative values, convert AP0 -> AP1, apply RRT desaturation
    aces = clamp(aces, 0.0, HALF_MAX);
    float3 rgbPre = mul(AP0_2_AP1_MAT, aces);
    rgbPre = clamp(rgbPre, 0.0, HALF_MAX);
    return mul(RRT_SAT_MAT, rgbPre);
}

float3 RRT(float3 aces)
{
    float3 rgbPre = PrepareRRT(aces, false);

    // Tonescale C5 spline
    float3 rgbPost;
    rgbPost.r = segmented_spline_c5_fwd(rgbPre.r);
    rgbPost.g = segmented_spline_c5_fwd(rgbPre.g);
    rgbPost.b = segmented_spline_c5_fwd(rgbPre.b);
    return rgbPost;
}

// AMPAS ACES 1.0.3 Output Device Transform (OCES AP1 nits -> linear Rec.709 / sRGB [0, 1])
float3 ODT_RGBmonitor_100nits_dim(float3 ocesAP1)
{
    float3 rgbPost;
    rgbPost.r = segmented_spline_c9_fwd(ocesAP1.r);
    rgbPost.g = segmented_spline_c9_fwd(ocesAP1.g);
    rgbPost.b = segmented_spline_c9_fwd(ocesAP1.b);

    // Normalize 0.02..48.0 nits -> [0, 1] linear CV
    float3 linearCV = Y_2_linCV(rgbPost, 48.0, 0.02);

    // Dim surround compensation
    linearCV = darkSurround_to_dimSurround(linearCV);

    // ODT desaturation
    linearCV = mul(ODT_SAT_MAT, linearCV);

    // AP1 -> XYZ -> D60-to-D65 Bradford CAT -> Rec.709 / sRGB
    float3 XYZ = mul(AP1_2_XYZ_MAT, linearCV);
    XYZ = mul(D60_2_D65_CAT, XYZ);
    float3 output = mul(XYZ_2_sRGB_MAT, XYZ);
    return saturate(output);
}

// Core 17 SDR grading uses the Stephen Hill RRT + ODT rational fit in AP1.
// The full spline helpers above remain available to explicit RRT/ODT callers.
// Preserve out-of-gamut values until the output transform is complete.
float3 AcesTonemap(float3 aces)
{
    float3 x = PrepareRRT(aces, true);
    float3 numerator = x * (x + 0.0245786) - 0.000090537;
    float3 denominator = x * (0.983729 * x + 0.432951) + 0.238081;
    float3 dim = darkSurround_to_dimSurround(numerator / denominator);
    float3 xyz = mul(AP1_2_XYZ_MAT, mul(ODT_SAT_MAT, dim));
    return mul(XYZ_2_sRGB_MAT, mul(D60_2_D65_CAT, xyz));
}

#endif
