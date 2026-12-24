#ifndef SHADERGRAPH_CROSSFADE_INCLUDED
#define SHADERGRAPH_CROSSFADE_INCLUDED

// Clean-room Unbound LOD dithering cross-fade helpers.

#ifndef UNITY_MATERIAL_INCLUDED
uint2 ComputeFadeMaskSeed(float3 V, uint2 positionSS)
{
#if defined(SHADER_QUALITY_HIGH)
    if (IsPerspectiveProjection())
    {
        float2 oct = PackNormalOctQuadEncode(V);
        float2 projScale = _ScreenParams.xy * float2(UNITY_MATRIX_P._m00, UNITY_MATRIX_P._m11);
        return (uint2)(oct * projScale);
    }
#endif
    return positionSS;
}
#endif

void LODDitheringTransitionSG_float(float3 viewDirWS, float4 screenPos, out float multiplyAlpha)
{
#if defined(SHADER_STAGE_RAY_TRACING)
    multiplyAlpha = 1.0f;
#else
    uint2 seed = ComputeFadeMaskSeed(viewDirWS, (uint2)screenPos.xy);
    float p = GenerateHashedRandomFloat(seed);
    float f = unity_LODFade.x - CopySign(p, unity_LODFade.x);
    multiplyAlpha = f < 0.0f ? 0.0f : 1.0f;
#endif
}

void LODDitheringTransitionSG_half(half3 viewDirWS, half4 screenPos, out half multiplyAlpha)
{
    float outAlpha = 1.0f;
    LODDitheringTransitionSG_float((float3)viewDirWS, (float4)screenPos, outAlpha);
    multiplyAlpha = (half)outAlpha;
}

#endif // SHADERGRAPH_CROSSFADE_INCLUDED
