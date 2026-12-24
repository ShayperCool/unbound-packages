#ifndef UNBOUND_POSTFX_ACES_HLSL
#define UNBOUND_POSTFX_ACES_HLSL

// Clean-room implementation of the published Academy Color Encoding System (ACES 1.0.3)
// Reference Rendering Transform (RRT) + Output Device Transform (ODT Rec.709/sRGB 100-nit dim).
// All 3x3 color-space matrices use explicit row dot products for backend-independent matrix layout.

static const float3 k_AP1_RGB2Y = float3(0.2722287168, 0.6740817658, 0.0536895174);

float3 LinearSRGBToAP0(float3 rgb)
{
    // Exact Rec.709/sRGB (D65) -> XYZ -> Bradford CAT (D65->D60) -> ACES AP0 (row sums == 1.0)
    return float3(
        dot(float3(0.4396330, 0.3829887, 0.1773783), rgb),
        dot(float3(0.0897764, 0.8134394, 0.0967841), rgb),
        dot(float3(0.0175412, 0.1115466, 0.8709123), rgb)
    );
}

float3 AP0ToAP1(float3 ap0)
{
    return float3(
        dot(float3( 1.4514393161, -0.2365107469, -0.2149285693), ap0),
        dot(float3(-0.0765537734,  1.1762296998, -0.0996759264), ap0),
        dot(float3( 0.0083161484, -0.0060324498,  0.9977163014), ap0)
    );
}

float3 AP1ToAP0(float3 ap1)
{
    return float3(
        dot(float3( 0.6954522414, 0.1406786965, 0.1638690622), ap1),
        dot(float3( 0.0447945634, 0.8596711185, 0.0955343182), ap1),
        dot(float3(-0.0055258826, 0.0040252103, 1.0015006723), ap1)
    );
}

float3 AP1ToLinearSRGB(float3 ap1)
{
    return float3(
        dot(float3( 1.7050509927, -0.6217921207, -0.0832588720), ap1),
        dot(float3(-0.1302564175,  1.1408047366, -0.0105483191), ap1),
        dot(float3(-0.0240033568, -0.1289689761,  1.1529723329), ap1)
    );
}

float3 LinearSRGBToAP1(float3 rgb)
{
    return AP0ToAP1(LinearSRGBToAP0(rgb));
}

float3 UnityToACES(float3 linearRGB)
{
    return LinearSRGBToAP0(linearRGB);
}

float3 ACESToUnity(float3 aces)
{
    return AP1ToLinearSRGB(AP0ToAP1(aces));
}

float3 LinearToACEScc(float3 lin)
{
    lin = max(lin, 0.0);
    float3 low = (log2(0.0000152587890625 + lin * 0.5) + 9.72) / 17.52;
    float3 hi = (log2(max(lin, 0.000030517578125)) + 9.72) / 17.52;
    return lerp(low, hi, step(0.000030517578125, lin));
}

float3 ACESccToLinear(float3 cc)
{
    float3 low = (exp2(cc * 17.52 - 9.72) - 0.0000152587890625) * 2.0;
    float3 hi = exp2(cc * 17.52 - 9.72);
    return max(lerp(low, hi, step(-0.3013698630, cc)), 0.0);
}

float AcesRgbToSaturation(float3 rgb)
{
    float mi = min(min(rgb.r, rgb.g), rgb.b);
    float ma = max(max(rgb.r, rgb.g), rgb.b);
    return (max(ma, 1e-10) - max(mi, 1e-10)) / max(ma, 1e-2);
}

float AcesRgbToYc(float3 rgb)
{
    float r = rgb.r;
    float g = rgb.g;
    float b = rgb.b;
    float chroma = sqrt(max(b * (b - g) + g * (g - r) + r * (r - b), 0.0));
    return (b + g + r + 1.75 * chroma) / 3.0;
}

float AcesRgbToHue(float3 rgb)
{
    float a = 2.0 * rgb.r - rgb.g - rgb.b;
    float b = 1.73205080757 * (rgb.g - rgb.b);
    if (abs(a) < 1e-10 && abs(b) < 1e-10)
        return 0.0;
    float hue = atan2(b, a) * 57.2957795131;
    return hue < 0.0 ? hue + 360.0 : hue;
}

float AcesSigmoidShaper(float x)
{
    float t = max(1.0 - abs(x * 0.5), 0.0);
    float s = (x >= 0.0) ? 1.0 : -1.0;
    return (1.0 + s * (1.0 - t * t)) * 0.5;
}

float AcesGlowFwd(float ycIn, float glowGainIn, float glowMid)
{
    if (ycIn <= (2.0 / 3.0) * glowMid)
        return glowGainIn;
    if (ycIn >= 2.0 * glowMid)
        return 0.0;
    return glowGainIn * (glowMid / ycIn - 0.5);
}

float AcesCubicBasisShaper(float x, float w)
{
    float halfW = w * 0.5;
    if (x <= -halfW || x >= halfW)
        return 0.0;
    float k = (x + halfW) * 4.0 / w;
    int j = clamp(int(floor(k)), 0, 3);
    float t = k - float(j);
    float t2 = t * t;
    float t3 = t2 * t;
    float y = 0.0;
    if (j == 0)
        y = (1.0 / 6.0) * t3;
    else if (j == 1)
        y = (-3.0 * t3 + 3.0 * t2 + 3.0 * t + 1.0) / 6.0;
    else if (j == 2)
        y = (3.0 * t3 - 6.0 * t2 + 4.0) / 6.0;
    else
        y = (-t3 + 3.0 * t2 - 3.0 * t + 1.0) / 6.0;
    return y * 1.5;
}

float AcesEvalQuadBSpline(float t, float c0, float c1, float c2)
{
    float t2 = t * t;
    return (0.5 * t2 - t + 0.5) * c0 + (-t2 + t + 0.5) * c1 + (0.5 * t2) * c2;
}

float AcesRrtSpline(float x)
{
    const float minX = -5.2601774104; // log10(0.18 * 2^-15)
    const float midX = -0.7447274949; // log10(0.18)
    const float maxX =  4.6738124267; // log10(0.18 * 2^18)
    float logx = log10(max(x, 1e-10));
    float logy;
    if (logx <= minX)
    {
        logy = -4.0;
    }
    else if (logx < midX)
    {
        float knot = 3.0 * (logx - minX) / (midX - minX);
        int j = clamp(int(floor(knot)), 0, 2);
        float t = knot - float(j);
        if (j == 0)
            logy = AcesEvalQuadBSpline(t, -4.0, -4.0, -3.1573765773);
        else if (j == 1)
            logy = AcesEvalQuadBSpline(t, -4.0, -3.1573765773, -0.4852499958);
        else
            logy = AcesEvalQuadBSpline(t, -3.1573765773, -0.4852499958, 1.8477324706);
    }
    else if (logx < maxX)
    {
        float knot = 3.0 * (logx - midX) / (maxX - midX);
        int j = clamp(int(floor(knot)), 0, 2);
        float t = knot - float(j);
        if (j == 0)
            logy = AcesEvalQuadBSpline(t, -0.7185482425, 2.0810307172, 3.6681241237);
        else if (j == 1)
            logy = AcesEvalQuadBSpline(t, 2.0810307172, 3.6681241237, 4.0);
        else
            logy = AcesEvalQuadBSpline(t, 3.6681241237, 4.0, 4.0);
    }
    else
    {
        logy = 4.0;
    }
    return pow(10.0, logy);
}

float AcesOdtSpline(float x)
{
    // log10(RRT(0.18 * 2^-6.5)), log10(4.8), log10(RRT(0.18 * 2^6.5))
    const float minX = -2.5406236189;
    const float midX =  0.6812412373;
    const float maxX =  3.0024768101;
    float logx = log10(max(x, 1e-10));
    float logy;
    if (logx <= minX)
    {
        logy = -1.6989700043; // log10(0.02)
    }
    else if (logx < midX)
    {
        float knot = 7.0 * (logx - minX) / (midX - minX);
        int j = clamp(int(floor(knot)), 0, 6);
        float t = knot - float(j);
        if (j == 0)      logy = AcesEvalQuadBSpline(t, -1.6989700043, -1.6989700043, -1.4779000000);
        else if (j == 1) logy = AcesEvalQuadBSpline(t, -1.6989700043, -1.4779000000, -1.2291000000);
        else if (j == 2) logy = AcesEvalQuadBSpline(t, -1.4779000000, -1.2291000000, -0.8648000000);
        else if (j == 3) logy = AcesEvalQuadBSpline(t, -1.2291000000, -0.8648000000, -0.4480000000);
        else if (j == 4) logy = AcesEvalQuadBSpline(t, -0.8648000000, -0.4480000000,  0.0051800000);
        else if (j == 5) logy = AcesEvalQuadBSpline(t, -0.4480000000,  0.0051800000,  0.4511080334);
        else             logy = AcesEvalQuadBSpline(t,  0.0051800000,  0.4511080334,  0.9113744414);
    }
    else if (logx < maxX)
    {
        float knot = 7.0 * (logx - midX) / (maxX - midX);
        int j = clamp(int(floor(knot)), 0, 6);
        float t = knot - float(j);
        if (j == 0)      logy = AcesEvalQuadBSpline(t, 0.5154386965, 0.8470437783, 1.1358000000);
        else if (j == 1) logy = AcesEvalQuadBSpline(t, 0.8470437783, 1.1358000000, 1.3802000000);
        else if (j == 2) logy = AcesEvalQuadBSpline(t, 1.1358000000, 1.3802000000, 1.5197000000);
        else if (j == 3) logy = AcesEvalQuadBSpline(t, 1.3802000000, 1.5197000000, 1.5985000000);
        else if (j == 4) logy = AcesEvalQuadBSpline(t, 1.5197000000, 1.5985000000, 1.6467000000);
        else if (j == 5) logy = AcesEvalQuadBSpline(t, 1.5985000000, 1.6467000000, 1.6746091357);
        else             logy = AcesEvalQuadBSpline(t, 1.6467000000, 1.6746091357, 1.6878733390);
    }
    else
    {
        logy = 1.6812412374; // log10(48.0)
    }
    return pow(10.0, logy);
}

float3 AcesTonemapAP0(float3 aces)
{
    // RRT Glow module
    float sat = AcesRgbToSaturation(aces);
    float ycIn = AcesRgbToYc(aces);
    float s = AcesSigmoidShaper((sat - 0.4) / 0.2);
    float addedGlow = 1.0 + AcesGlowFwd(ycIn, 0.05 * s, 0.08);
    aces *= addedGlow;

    // RRT Red modifier
    float hue = AcesRgbToHue(aces);
    float centeredHue = (hue > 180.0) ? (hue - 360.0) : hue;
    float hueWeight = AcesCubicBasisShaper(centeredHue, 135.0);
    aces.r += hueWeight * sat * (0.03 - aces.r) * (1.0 - 0.82);

    // AP0 -> AP1 & RRT global desaturation (0.96)
    float3 ap1 = max(AP0ToAP1(aces), 0.0);
    float luma = dot(ap1, k_AP1_RGB2Y);
    ap1 = lerp(luma.xxx, ap1, 0.96);

    // RRT + ODT segmented tone splines
    float3 rgbPost;
    rgbPost.r = AcesOdtSpline(AcesRrtSpline(ap1.r));
    rgbPost.g = AcesOdtSpline(AcesRrtSpline(ap1.g));
    rgbPost.b = AcesOdtSpline(AcesRrtSpline(ap1.b));

    // Map [0.02, 48.0] nits to linear CV [0, 1]
    float3 linCV = (rgbPost - 0.02) / (48.0 - 0.02);

    // Dim surround compensation (Y^0.9811)
    float Y = max(dot(linCV, k_AP1_RGB2Y), 1e-4);
    linCV *= pow(Y, 0.9811 - 1.0);

    // ODT desaturation (0.93)
    float lumaOdt = dot(linCV, k_AP1_RGB2Y);
    linCV = lerp(lumaOdt.xxx, linCV, 0.93);

    // AP1 (D60) -> Linear sRGB (D65)
    return saturate(AP1ToLinearSRGB(linCV));
}

float3 AcesTonemapRRTODT(float3 linearRGB)
{
    return AcesTonemapAP0(LinearSRGBToAP0(max(linearRGB, 0.0)));
}

float3 AcesTonemap(float3 x)
{
    return AcesTonemapRRTODT(x);
}

#endif
