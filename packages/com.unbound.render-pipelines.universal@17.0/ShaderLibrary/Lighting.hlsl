#ifndef UNBOUND_URP_LIGHTING_INCLUDED
#define UNBOUND_URP_LIGHTING_INCLUDED

#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Input.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/SurfaceData.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/BRDF.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/RealtimeLights.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/GlobalIllumination.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/AmbientOcclusion.hlsl"

// URP 17 G-buffer MaterialFlags bit 1. Indirect specular is baked separately.
#define URP_SPECULAR_SETUP_BIT 8u
#define URP_SPECULAR_HIGHLIGHTS_OFF_BIT 2u

half3 LightingLambert(half3 lightColor, half3 lightDir, half3 normal)
{
    half NdotL = saturate(dot(normal, lightDir));
    return lightColor * NdotL;
}

half3 LightingSpecular(half3 lightColor, half3 lightDir, half3 normal, half3 viewDir, half4 specular, half smoothness)
{
    float3 halfVec = SafeNormalize(float3(lightDir) + float3(viewDir));
    half NdotH = half(saturate(dot(normal, halfVec)));
    half modifier = pow(NdotH, max(smoothness, 1.0h));
    return lightColor * specular.rgb * modifier;
}

half3 LightingPhysicallyBased(BRDFData brdfData, Light light, half3 normalWS, half3 viewDirectionWS)
{
    half NdotL = saturate(dot(normalWS, light.direction));
    half3 radiance = light.color * (light.distanceAttenuation * light.shadowAttenuation * NdotL);
    #if defined(_SPECULARHIGHLIGHTS_OFF)
        return brdfData.diffuse * radiance;
    #else
        half specTerm = DirectBRDFSpecular(brdfData, normalWS, light.direction, viewDirectionWS);
        return (brdfData.diffuse + brdfData.specular * specTerm) * radiance;
    #endif
}

half4 UniversalFragmentPBR(InputData inputData, SurfaceData surfaceData)
{
    BRDFData brdfData;
    InitializeBRDFData(surfaceData.albedo, surfaceData.metallic, surfaceData.specular, surfaceData.smoothness, surfaceData.alpha, brdfData);

    AmbientOcclusionFactor aoFactor = GetScreenSpaceAmbientOcclusion(inputData.normalizedScreenSpaceUV);
    half occlusion = min(surfaceData.occlusion, aoFactor.indirectAmbientOcclusion);

    #if defined(LIGHTMAP_ON)
        half3 bakedGI = inputData.bakedGI;
    #elif defined(PROBE_VOLUMES_L1) || defined(PROBE_VOLUMES_L2)
        half3 bakedGI = SampleProbeVolumePixel(inputData.bakedGI, inputData.positionWS, (half3)inputData.normalWS, inputData.viewDirectionWS, inputData.positionCS.xy, GetMeshRenderingLayer());
    #else
        half3 bakedGI = length(inputData.bakedGI) > 0.0001h ? inputData.bakedGI : SampleSH((half3)inputData.normalWS);
    #endif
    half3 color = GlobalIllumination(brdfData, bakedGI, occlusion, inputData.positionWS, (half3)inputData.normalWS, inputData.viewDirectionWS);

    Light mainLight = GetMainLight(inputData.shadowCoord, inputData.positionWS, inputData.shadowMask);
    mainLight.color *= aoFactor.directAmbientOcclusion;
    color += LightingPhysicallyBased(brdfData, mainLight, (half3)inputData.normalWS, inputData.viewDirectionWS);

    #if defined(_ADDITIONAL_LIGHTS) || USE_FORWARD_PLUS
        uint pixelLightCount = (uint)GetAdditionalLightsCount();
        LIGHT_LOOP_BEGIN(pixelLightCount)
            Light addLight = GetAdditionalLight(lightIndex, inputData.positionWS, inputData.shadowMask);
            addLight.color *= aoFactor.directAmbientOcclusion;
            color += LightingPhysicallyBased(brdfData, addLight, (half3)inputData.normalWS, inputData.viewDirectionWS);
        LIGHT_LOOP_END
    #endif

    color += inputData.vertexLighting * brdfData.diffuse;
    color += surfaceData.emission;
    return half4(color, surfaceData.alpha);
}

half4 UniversalFragmentBlinnPhong(InputData inputData, SurfaceData surfaceData)
{
    AmbientOcclusionFactor aoFactor = GetScreenSpaceAmbientOcclusion(inputData.normalizedScreenSpaceUV);
    half occlusion = min(surfaceData.occlusion, aoFactor.indirectAmbientOcclusion);
    #if defined(LIGHTMAP_ON)
        half3 gi = inputData.bakedGI * occlusion;
    #elif defined(PROBE_VOLUMES_L1) || defined(PROBE_VOLUMES_L2)
        half3 gi = SampleProbeVolumePixel(inputData.bakedGI, inputData.positionWS, (half3)inputData.normalWS, inputData.viewDirectionWS, inputData.positionCS.xy, GetMeshRenderingLayer()) * occlusion;
    #else
        half3 gi = (length(inputData.bakedGI) > 0.0001h ? inputData.bakedGI : SampleSH((half3)inputData.normalWS)) * occlusion;
    #endif

    Light mainLight = GetMainLight(inputData.shadowCoord, inputData.positionWS, inputData.shadowMask);
    half atten = (half)(mainLight.distanceAttenuation * mainLight.shadowAttenuation) * aoFactor.directAmbientOcclusion;
    half3 diffuse = LightingLambert(mainLight.color * atten, mainLight.direction, (half3)inputData.normalWS);
    half3 spec = LightingSpecular(mainLight.color * atten, mainLight.direction, (half3)inputData.normalWS, inputData.viewDirectionWS, half4(surfaceData.specular, 1.0h), surfaceData.smoothness * 64.0h + 1.0h);

    #if defined(_ADDITIONAL_LIGHTS) || USE_FORWARD_PLUS
        uint pixelLightCount = (uint)GetAdditionalLightsCount();
        LIGHT_LOOP_BEGIN(pixelLightCount)
            Light addLight = GetAdditionalLight(lightIndex, inputData.positionWS, inputData.shadowMask);
            half aAtten = (half)(addLight.distanceAttenuation * addLight.shadowAttenuation) * aoFactor.directAmbientOcclusion;
            diffuse += LightingLambert(addLight.color * aAtten, addLight.direction, (half3)inputData.normalWS);
            spec += LightingSpecular(addLight.color * aAtten, addLight.direction, (half3)inputData.normalWS, inputData.viewDirectionWS, half4(surfaceData.specular, 1.0h), surfaceData.smoothness * 64.0h + 1.0h);
        LIGHT_LOOP_END
    #endif

    half3 color = surfaceData.albedo * (gi + diffuse + inputData.vertexLighting) + spec + surfaceData.emission;
    return half4(color, surfaceData.alpha);
}

half4 UniversalFragmentBakedLit(InputData inputData, SurfaceData surfaceData)
{
    #if defined(LIGHTMAP_ON)
        half3 gi = inputData.bakedGI;
    #else
        half3 gi = length(inputData.bakedGI) > 0.0001h ? inputData.bakedGI : SampleSH((half3)inputData.normalWS);
    #endif
    return half4(surfaceData.albedo * gi + surfaceData.emission, surfaceData.alpha);
}

half4 UniversalFragmentUnlit(InputData inputData, SurfaceData surfaceData)
{
    return half4(surfaceData.albedo + surfaceData.emission, surfaceData.alpha);
}

half4 UniversalFragmentUnlit(InputData inputData, half3 color, half alpha)
{
    return half4(color, alpha);
}

half3 VertexLighting(float3 positionWS, half3 normalWS)
{
    half3 color = half3(0.0h, 0.0h, 0.0h);
    int count = GetAdditionalLightsCount();
    for (int i = 0; i < count; i++)
    {
        Light light = GetAdditionalLight((uint)i, positionWS);
        color += LightingLambert(light.color * (half)light.distanceAttenuation, light.direction, normalWS);
    }
    return color;
}

#endif
