#ifndef UNBOUND_POSTFX_EXPOSURE_HISTOGRAM_HLSL
#define UNBOUND_POSTFX_EXPOSURE_HISTOGRAM_HLSL

#define HISTOGRAM_BINS 128
#define HISTOGRAM_TEXELS 16

float GetHistogramBinFromLuminance(float value, float2 scaleOffset)
{
    return saturate(log2(max(value, 1e-5)) * scaleOffset.x + scaleOffset.y);
}

#endif
