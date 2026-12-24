#ifndef UNBOUND_SOBOL_BLUENOISE_SAMPLING_HLSL
#define UNBOUND_SOBOL_BLUENOISE_SAMPLING_HLSL

#include "Common.hlsl"
#include "SamplingResources.hlsl"

// Clean-room implementation of tiled low-discrepancy Sobol blue-noise lookup (Heitz et al. 2019).
float GetBNDSequenceSample(uint2 pixelCoord, uint sampleIndex, uint sampleDimension)
{
    uint px = pixelCoord.x & 127u;
    uint py = pixelCoord.y & 127u;
    uint dim = sampleDimension & 255u;

    uint rankRow = (dim & 7u) * 128u + py;
    uint rankVal = (uint)round(_SobolRankingTile.Load(int3((int)px, (int)rankRow, 0)) * 255.0f);
    uint rankedSampleIndex = (sampleIndex ^ rankVal) & 255u;

    uint sobolVal = (uint)round(_SobolOwenScrambledSequence.Load(int3((int)dim, (int)rankedSampleIndex, 0)) * 255.0f);

    uint scrambleRow = (dim & 7u) * 128u + py;
    uint scrambleVal = (uint)round(_SobolScramblingTile.Load(int3((int)px, (int)scrambleRow, 0)) * 255.0f);

    uint value = (sobolVal ^ scrambleVal) & 255u;
    return (0.5f + (float)value) / 256.0f;
}

#endif
