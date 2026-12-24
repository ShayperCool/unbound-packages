#ifndef UNBOUND_QUASI_RANDOM_HLSL
#define UNBOUND_QUASI_RANDOM_HLSL

#include "Common.hlsl"
#include "Hashes.hlsl"
#include "SobolSampling.hlsl"
#include "SobolBluenoiseSampling.hlsl"

#define QRNG_METHOD_SOBOL 0
#define QRNG_METHOD_SOBOL_BLUE_NOISE 1
#define QRNG_METHOD_GLOBAL_SOBOL_BLUE_NOISE 2
#define QRNG_METHOD_KRONECKER 3
#define QRNG_METHOD_RANDOM_XOR_SHIFT 4
#define QRNG_METHOD_RANDOM_PCG_4D 5

struct QuasiRandomGenerator
{
    uint2 pixelCoord;
    uint sampleIndex;
    uint dimension;
    uint seed;
    uint method;

    void Init(uint2 pixel, uint sampleIdx, uint initialSeed, uint qrngMethod)
    {
        pixelCoord = pixel;
        sampleIndex = sampleIdx;
        dimension = 0u;
        seed = SamplingHashPcg(initialSeed ^ (pixel.x * 1973u + pixel.y * 9277u + sampleIdx * 26699u));
        method = qrngMethod;
    }

    float GetFloatSample()
    {
        uint d = dimension++;
        if (method == QRNG_METHOD_SOBOL_BLUE_NOISE || method == QRNG_METHOD_GLOBAL_SOBOL_BLUE_NOISE)
            return GetBNDSequenceSample(pixelCoord, sampleIndex, d);
        if (method == QRNG_METHOD_SOBOL)
            return SobolSampleFloat(sampleIndex, d, SamplingHashWang(seed ^ d));
        if (method == QRNG_METHOD_KRONECKER)
        {
            float alpha = frac(0.61803398875f * (float)(d + 1u) + 0.38196601125f);
            return frac(SamplingUintToFloat01(seed) + (float)sampleIndex * alpha);
        }
        if (method == QRNG_METHOD_RANDOM_XOR_SHIFT)
            return SamplingUintToFloat01(SamplingXorShift32(seed));

        uint4 h = SamplingHashPcg4D(uint4(pixelCoord.x, pixelCoord.y, sampleIndex, d ^ seed));
        return SamplingUintToFloat01(h.x);
    }
};

struct PathTracingSampler
{
    QuasiRandomGenerator rng;
    uint bounce;
    uint pathIndex;

    void Init(uint2 pixelCoord, uint sampleIndex, uint initialSeed, uint method = QRNG_METHOD_SOBOL_BLUE_NOISE)
    {
        bounce = 0u;
        pathIndex = sampleIndex;
        rng.Init(pixelCoord, sampleIndex, initialSeed, method);
    }

    float GetFloatSample()
    {
        return rng.GetFloatSample();
    }

    void NextBounce()
    {
        bounce++;
        rng.dimension = bounce * 8u;
    }

    void NextPath()
    {
        pathIndex++;
        bounce = 0u;
        rng.sampleIndex = pathIndex;
        rng.dimension = 0u;
    }
};

#endif
