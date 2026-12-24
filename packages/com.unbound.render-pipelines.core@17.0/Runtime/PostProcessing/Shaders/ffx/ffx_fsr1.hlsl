// Clean-room spatial upsampling (EASU) and Robust Contrast Adaptive Sharpening (RCAS) for ffx_fsr1.hlsl.
#ifndef UNBOUND_CORE_FFX_FSR1_HLSL_INCLUDED
#define UNBOUND_CORE_FFX_FSR1_HLSL_INCLUDED

#include "Packages/com.unity.render-pipelines.core/Runtime/PostProcessing/Shaders/ffx/ffx_a.hlsl"

void FsrEasuCon(out AU4 con0, out AU4 con1, out AU4 con2, out AU4 con3,
                AF1 inputViewportW, AF1 inputViewportH, AF1 inputSizeW, AF1 inputSizeH, AF1 outputW, AF1 outputH)
{
    con0 = AU4(asuint(inputViewportW / max(outputW, 1.0)), asuint(inputViewportH / max(outputH, 1.0)),
               asuint(0.5 * inputViewportW / max(outputW, 1.0) - 0.5), asuint(0.5 * inputViewportH / max(outputH, 1.0) - 0.5));
    con1 = AU4(asuint(1.0 / max(inputSizeW, 1.0)), asuint(1.0 / max(inputSizeH, 1.0)),
               asuint(1.0 / max(inputSizeW, 1.0)), asuint(-1.0 / max(inputSizeH, 1.0)));
    con2 = AU4(asuint(-1.0 / max(inputSizeW, 1.0)), asuint(2.0 / max(inputSizeH, 1.0)),
               asuint(1.0 / max(inputSizeW, 1.0)), asuint(2.0 / max(inputSizeH, 1.0)));
    con3 = AU4(asuint(0.0), asuint(4.0 / max(inputSizeH, 1.0)), 0u, 0u);
}

void FsrRcasCon(out AU4 con, AF1 sharpnessStops)
{
    AF1 sharp = exp2(-clamp(sharpnessStops, 0.0, 2.0));
    con = AU4(asuint(sharp), 0u, 0u, 0u);
}

AF1 FsrLanczos2Weight(AF1 d2, AF1 lob)
{
    AF1 wB = 0.4 * d2 - 1.0;
    AF1 wA = lob * d2 - 1.0;
    wB *= wB;
    wA *= wA;
    wB = (25.0 / 16.0) * wB - (25.0 / 16.0 - 1.0);
    return wB * wA;
}

AF3 FsrRcasEvaluate(AF3 b, AF3 d, AF3 e, AF3 f, AF3 h, AF1 sharp)
{
    AF1 bL = b.g + 0.5 * (b.r + b.b);
    AF1 dL = d.g + 0.5 * (d.r + d.b);
    AF1 eL = e.g + 0.5 * (e.r + e.b);
    AF1 fL = f.g + 0.5 * (f.r + f.b);
    AF1 hL = h.g + 0.5 * (h.r + h.b);

    AF1 mn4L = min(min(bL, dL), min(fL, hL));
    AF1 mx4L = max(max(bL, dL), max(fL, hL));
    AF1 hitMinL = min(mn4L, eL) / max(4.0 * mx4L, 1e-5);
    AF1 hitMaxL = (1.0 - max(mx4L, eL)) / max(4.0 * mn4L - 4.0, -1e-5);
    AF1 lobe = max(-hitMinL, hitMaxL);
    AF1 w = max(-0.1875, min(lobe, 0.0)) * sharp;
    return max((w * (b + d + f + h) + e) * rcp(4.0 * w + 1.0), AF3_(0.0));
}

#endif
