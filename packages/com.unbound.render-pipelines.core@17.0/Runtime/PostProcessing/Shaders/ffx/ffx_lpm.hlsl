// Clean-room Luma Preserving Mapper (LPM) tone mapping helper for ffx_lpm.hlsl.
#ifndef UNBOUND_CORE_FFX_LPM_HLSL_INCLUDED
#define UNBOUND_CORE_FFX_LPM_HLSL_INCLUDED

#include "Packages/com.unity.render-pipelines.core/Runtime/PostProcessing/Shaders/ffx/ffx_a.hlsl"

AF3 LpmSoftShoulderMap(AF3 linearRgb, AF1 exposureScale, AF1 softGap, AF1 hdrMax)
{
    AF3 c = max(linearRgb * exposureScale, AF3_(0.0));
    AF1 luma = dot(c, AF3(0.2126729, 0.7151522, 0.0721750));
    AF1 peak = max(hdrMax, 1.0);
    AF1 mappedLuma = (luma * (1.0 + luma / (peak * peak))) / (1.0 + luma + max(softGap, 0.0));
    AF1 ratio = (luma > 1e-6) ? (mappedLuma / luma) : 1.0;
    return saturate(c * ratio);
}

#endif
