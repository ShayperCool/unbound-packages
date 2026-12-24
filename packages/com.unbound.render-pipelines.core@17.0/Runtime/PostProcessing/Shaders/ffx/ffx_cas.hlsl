// Clean-room Contrast Adaptive Sharpening (CAS) filter for Runtime/PostProcessing/Shaders/ffx/ffx_cas.hlsl.
#ifndef UNBOUND_CORE_FFX_CAS_HLSL_INCLUDED
#define UNBOUND_CORE_FFX_CAS_HLSL_INCLUDED

#include "Packages/com.unity.render-pipelines.core/Runtime/PostProcessing/Shaders/ffx/ffx_a.hlsl"

void CasSetup(out AU4 const0, out AU4 const1, AF1 sharpness, AF1 inputWidth, AF1 inputHeight, AF1 outputWidth, AF1 outputHeight)
{
    AF1 peak = -rcp(lerp(8.0, 5.0, saturate(sharpness)));
    const0 = AU4(asuint(inputWidth / max(outputWidth, 1.0)), asuint(inputHeight / max(outputHeight, 1.0)), asuint(0.5 * inputWidth / max(outputWidth, 1.0) - 0.5), asuint(0.5 * inputHeight / max(outputHeight, 1.0) - 0.5));
    const1 = AU4(asuint(peak), asuint(sharpness), 0u, 0u);
}

AF3 CasEvaluate5Tap(AF3 b, AF3 d, AF3 e, AF3 f, AF3 h, AF1 sharpness)
{
    AF1 peak = -rcp(lerp(8.0, 5.0, saturate(sharpness)));
    AF3 mnRGB = min(min(min(d, e), min(f, b)), h);
    AF3 mxRGB = max(max(max(d, e), max(f, b)), h);

    AF3 rcpMx = rcp(max(mxRGB, AF3_(1e-5)));
    AF3 amp = saturate(min(mnRGB, 1.0 - mxRGB) * rcpMx);
    amp = sqrt(amp);

    AF3 w = amp * peak;
    AF3 rcpWeight = rcp(1.0 + 4.0 * w);
    return saturate(((b + d + f + h) * w + e) * rcpWeight);
}

#endif
