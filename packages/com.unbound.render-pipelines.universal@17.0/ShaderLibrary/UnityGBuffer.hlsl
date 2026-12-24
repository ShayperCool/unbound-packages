#ifndef UNBOUND_URP_GBUFFER_INCLUDED
#define UNBOUND_URP_GBUFFER_INCLUDED

#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

struct FragmentOutput
{
    half4 GBuffer0 : SV_Target0; // rgb: surface albedo, a: materialFlags
    half4 GBuffer1 : SV_Target1; // rgb: specular or r: metallic workflow reflectivity, a: material surfaceData.occlusion (never SSAO)
    half4 GBuffer2 : SV_Target2; // rgb: signed world normal or packed octahedral normal, a: smoothness
    half4 GBuffer3 : SV_Target3; // rgb: indirectGI (material occlusion only) + emission, a: 1.0
};

FragmentOutput BRDFDataToGbuffer(BRDFData brdfData, InputData inputData, half smoothness, half3 globalIllumination, half occlusion = 1.0h)
{
    FragmentOutput output;
    half3 n = NormalizeNormalPerPixel((half3)inputData.normalWS);
    uint flags = 0;
    #if defined(_SPECULARHIGHLIGHTS_OFF)
        flags |= URP_SPECULAR_HIGHLIGHTS_OFF_BIT;
    #endif
    // URP 17 G-buffer layout. Quantize the surface, then reconstruct
    // the diffuse/specular split at the light, including for dark metals.
    #if defined(_SPECULAR_SETUP)
        flags |= URP_SPECULAR_SETUP_BIT;
        output.GBuffer1 = half4(brdfData.specular, occlusion);
    #else
        output.GBuffer1 = half4(brdfData.reflectivity, 0.0h, 0.0h, occlusion);
    #endif
    output.GBuffer0 = half4(brdfData.albedo, flags / 255.0h);
    output.GBuffer2 = half4(UrpPackGBufferNormal(n), smoothness);
    output.GBuffer3 = half4(globalIllumination, 1.0h);
    return output;
}

void UnpackGBufferToBRDF(half4 gb0, half4 gb1, half smoothness, out BRDFData brdf)
{
    half alpha = 1.0h;
    uint flags = (uint)round(gb0.a * 255.0h);
    bool specularWorkflow = (flags & URP_SPECULAR_SETUP_BIT) != 0u;
    half refl = specularWorkflow ? ReflectivitySpecular(gb1.rgb) : gb1.r;
    half metallic = saturate((refl - kDielectricSpec.r) / kDielectricSpec.a);
    half3 specular = specularWorkflow ? gb1.rgb : lerp(kDielectricSpec.rgb, gb0.rgb, metallic);
    if ((flags & URP_SPECULAR_HIGHLIGHTS_OFF_BIT) != 0u)
        specular = 0.0h;
    half oneMinusRefl = 1.0h - refl;
    InitializeBRDFDataDirect(gb0.rgb, gb0.rgb * oneMinusRefl, specular, refl, oneMinusRefl, smoothness, alpha, brdf);
}

FragmentOutput UniversalFragmentGBuffer(InputData inputData, SurfaceData surfaceData)
{
    BRDFData brdfData;
    InitializeBRDFData(surfaceData, brdfData);

    // SPEC_PROTOCOLS_ADDENDUM_V7.md §3.2 (Anti-Double-SSAO):
    // GBuffer NEVER samples SSAO; it attenuates GI strictly by material surfaceData.occlusion
    // and stores surfaceData.occlusion in GBuffer1.a so StencilDeferred applies residual SSAO once.
    half occlusion = surfaceData.occlusion;

    #if defined(LIGHTMAP_ON)
        half3 bakedGI = inputData.bakedGI;
    #elif defined(PROBE_VOLUMES_L1) || defined(PROBE_VOLUMES_L2)
        half3 bakedGI = SampleProbeVolumePixel(inputData.bakedGI, inputData.positionWS, (half3)inputData.normalWS, inputData.viewDirectionWS, inputData.positionCS.xy, GetMeshRenderingLayer());
    #else
        half3 bakedGI = length(inputData.bakedGI) > 0.0001h ? inputData.bakedGI : SampleSH((half3)inputData.normalWS);
    #endif

    half3 gi = GlobalIllumination(brdfData, bakedGI, occlusion, inputData.positionWS, (half3)inputData.normalWS, inputData.viewDirectionWS);
    gi += inputData.vertexLighting * brdfData.diffuse;
    gi += surfaceData.emission;

    return BRDFDataToGbuffer(brdfData, inputData, surfaceData.smoothness, gi, occlusion);
}

#endif
