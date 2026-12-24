#ifndef BUILTIN_SSAO_INCLUDED
#define BUILTIN_SSAO_INCLUDED

struct AmbientOcclusionFactor
{
    half indirectAmbientOcclusion;
    half directAmbientOcclusion;
};

AmbientOcclusionFactor GetScreenSpaceAmbientOcclusion(float2 normalizedScreenSpaceUV)
{
    AmbientOcclusionFactor ao;
    ao.indirectAmbientOcclusion = 1.0h;
    ao.directAmbientOcclusion = 1.0h;
    return ao;
}

#endif // BUILTIN_SSAO_INCLUDED
