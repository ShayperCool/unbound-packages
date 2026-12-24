#ifndef UNBOUND_URP_GLOBAL_ILLUMINATION_INCLUDED
#define UNBOUND_URP_GLOBAL_ILLUMINATION_INCLUDED

#include "Packages/com.unity.render-pipelines.core/ShaderLibrary/EntityLighting.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/BRDF.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/RealtimeLights.hlsl"

#if defined(PROBE_VOLUMES_L1) || defined(PROBE_VOLUMES_L2)
    #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/SphericalHarmonics.hlsl"
    #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/AmbientProbe.hlsl"
    #include "Packages/com.unity.render-pipelines.core/Runtime/Lighting/ProbeVolume/ProbeVolume.hlsl"
#endif

float _EnableProbeVolumes;

TEXTURE2D(urp_ReflProbes_Atlas);
SAMPLER(samplerurp_ReflProbes_Atlas);
float4 urp_ReflProbes_BoxMax[16];
float4 urp_ReflProbes_BoxMin[16];
float4 urp_ReflProbes_ProbePosition[16];
float4 urp_ReflProbes_MipScaleOffset[16];
float urp_ReflProbes_Count;
float urp_ReflProbes_TileTexel;

#if defined(LIGHTMAP_ON)
    #define DECLARE_LIGHTMAP_OR_SH(lmName, shName, index) float2 lmName : TEXCOORD##index
    #define OUTPUT_LIGHTMAP_UV(lightmapUV, lightmapScaleOffset, OUT) OUT.xy = lightmapUV.xy * lightmapScaleOffset.xy + lightmapScaleOffset.zw;
    #define OUTPUT_SH(normalWS, OUT)
#else
    #define DECLARE_LIGHTMAP_OR_SH(lmName, shName, index) half3 shName : TEXCOORD##index
    #define OUTPUT_LIGHTMAP_UV(lightmapUV, lightmapScaleOffset, OUT)
    #define OUTPUT_SH(normalWS, OUT) OUT.xyz = SampleSHVertex(normalWS)
#endif

half3 EvalSH9(half3 normalWS)
{
    float4 n = float4(normalWS, 1.0);
    float3 x1;
    x1.r = dot(unity_SHAr, n);
    x1.g = dot(unity_SHAg, n);
    x1.b = dot(unity_SHAb, n);

    float4 vB = n.xyzz * n.yzzx;
    float3 x2;
    x2.r = dot(unity_SHBr, vB);
    x2.g = dot(unity_SHBg, vB);
    x2.b = dot(unity_SHBb, vB);

    float vC = n.x * n.x - n.y * n.y;
    float3 x3 = unity_SHC.rgb * vC;
    return max(half3(0.0h, 0.0h, 0.0h), (half3)(x1 + x2 + x3));
}

half3 UrpEvaluateAmbientProbe(half3 normalWS)
{
    half3 sh = EvalSH9(normalWS);
    #if defined(UNITY_COLORSPACE_GAMMA)
    sh = LinearToSRGB(sh);
    #endif
    // A zero probe is valid, including flat black lighting. Falling back
    // to the sky gradient here would illuminate fully dark surfaces.
    return sh;
}

#if !defined(PROBE_VOLUMES_L1) && !defined(PROBE_VOLUMES_L2) && !defined(UNBOUND_AMBIENT_PROBE_DEFINED)
half3 EvaluateAmbientProbe(half3 normalWS)
{
    return UrpEvaluateAmbientProbe(normalWS);
}
#endif

half3 SampleSH(half3 normalWS)
{
    return UrpEvaluateAmbientProbe(normalWS);
}

half3 SampleSHVertex(half3 normalWS)
{
    return SampleSH(normalWS);
}

half3 SampleSHPixel(half3 L2Term, half3 normalWS)
{
    return SampleSH(normalWS);
}

half3 SampleProbeVolumePixel(
    half3 vertexSH,
    float3 positionWS,
    half3 normalWS,
    half3 viewDirWS,
    float2 positionSS,
    uint renderingLayer,
    out half4 probeOcclusion)
{
    probeOcclusion = half4(1.0h, 1.0h, 1.0h, 1.0h);
    #if defined(PROBE_VOLUMES_L1) || defined(PROBE_VOLUMES_L2)
        if (_EnableProbeVolumes > 0.5)
        {
            float3 apvGI = float3(0.0, 0.0, 0.0);
            float4 apvOcc = float4(1.0, 1.0, 1.0, 1.0);
            uint safeLayer = renderingLayer != 0u ? renderingLayer : 1u;
            EvaluateAdaptiveProbeVolume(positionWS, (float3)normalWS, (float3)viewDirWS, positionSS, safeLayer, apvGI, apvOcc);
            probeOcclusion = (half4)apvOcc;
            return (half3)max(apvGI, 0.0);
        }
    #endif
    return length(vertexSH) > 0.0001h ? vertexSH : UrpEvaluateAmbientProbe(normalWS);
}

half3 SampleProbeVolumePixel(
    half3 vertexSH,
    float3 positionWS,
    half3 normalWS,
    half3 viewDirWS,
    float2 positionSS,
    uint renderingLayer)
{
    half4 unusedOcc;
    return SampleProbeVolumePixel(vertexSH, positionWS, normalWS, viewDirWS, positionSS, renderingLayer, unusedOcc);
}

half3 DecodeLightmapURP(half4 encodedIrradiance, half4 decodeInstructions)
{
    half alpha = max(encodedIrradiance.a, 0.0001h);
    half multiplier = decodeInstructions.x > 0.0001h ? (decodeInstructions.x * pow(alpha, max(decodeInstructions.y, 0.0001h))) : 1.0h;
    return encodedIrradiance.rgb * multiplier;
}

half3 SubtractDirectMainLightFromLightmap(Light mainLight, half3 normalWS, half3 bakedGI)
{
    half shadowStrength = GetMainLightShadowStrength();
    half nDotL = saturate(dot(mainLight.direction, normalWS));
    half3 directEstimate = mainLight.color * nDotL * (1.0h - mainLight.shadowAttenuation);
    half3 subtracted = bakedGI - directEstimate;
    half3 shadowed = max(subtracted, _SubtractiveShadowColor.xyz);
    shadowed = lerp(bakedGI, shadowed, shadowStrength);
    return min(bakedGI, shadowed);
}

void MixRealtimeAndBakedGI(inout Light light, half3 normalWS, inout half3 bakedGI)
{
#if defined(LIGHTMAP_ON) && (defined(_MIXED_LIGHTING_SUBTRACTIVE) || (defined(LIGHTMAP_SHADOW_MIXING) && !defined(SHADOWS_SHADOWMASK)))
    bakedGI = SubtractDirectMainLightFromLightmap(light, normalWS, bakedGI);
#endif
}

void MixRealtimeAndBakedGI(inout Light light, half3 normalWS, inout half3 bakedGI, half4 shadowMask)
{
    MixRealtimeAndBakedGI(light, normalWS, bakedGI);
}

half3 SampleLightmap(float2 lightmapUV, half3 normalWS)
{
    #if defined(LIGHTMAP_ON)
        half4 raw = SAMPLE_TEXTURE2D(unity_Lightmap, samplerunity_Lightmap, lightmapUV);
        half3 illuminance = DecodeLightmapURP(raw, unity_Lightmap_HDR);
        #if defined(DIRLIGHTMAP_COMBINED)
            half4 direction = SAMPLE_TEXTURE2D(unity_LightmapInd, samplerunity_Lightmap, lightmapUV);
            half halfLambert = dot(normalWS, direction.xyz - 0.5h) + 0.5h;
            illuminance *= halfLambert / max(1e-4h, direction.w);
        #endif
        return illuminance;
    #else
        return SampleSH(normalWS);
    #endif
}

#if defined(LIGHTMAP_ON)
    #define SAMPLE_GI(lmName, shName, normalWSName) SampleLightmap(lmName, normalWSName)
#else
    #define SAMPLE_GI(lmName, shName, normalWSName) SampleSHPixel(shName, normalWSName)
#endif

half3 DecodeHDREnvURP(half4 encodedIrradiance, half4 decodeInstructions)
{
    half alpha = max((half)decodeInstructions.w * (encodedIrradiance.a - 1.0h) + 1.0h, 0.0h);
    half multiplier = decodeInstructions.x > 0.0001h ? ((half)decodeInstructions.x * pow(max(alpha, 0.0001h), max((half)decodeInstructions.y, 0.0001h))) : 1.0h;
    return encodedIrradiance.rgb * multiplier;
}

half3 BoxProjectedCubemapDirectionURP(half3 reflectionWS, float3 positionWS, float4 cubemapPositionWS, float4 boxMin, float4 boxMax)
{
    #if defined(_REFLECTION_PROBE_BOX_PROJECTION)
        if (cubemapPositionWS.w > 0.0)
        {
            float3 nrdir = SafeNormalize((float3)reflectionWS);
            float3 invDir = rcp(max(abs(nrdir), float3(1e-5, 1e-5, 1e-5))) * (nrdir >= 0.0 ? 1.0 : -1.0);
            float3 rbmax = (boxMax.xyz - positionWS) * invDir;
            float3 rbmin = (boxMin.xyz - positionWS) * invDir;
            float3 rbminmax = max(rbmax, rbmin);
            float fa = min(min(rbminmax.x, rbminmax.y), rbminmax.z);
            float3 worldPosToBox = positionWS + nrdir * fa;
            return (half3)SafeNormalize(worldPosToBox - cubemapPositionWS.xyz);
        }
    #endif
    return reflectionWS;
}

float2 PackNormalOctQuadEncodeURP(float3 n)
{
    n /= (abs(n.x) + abs(n.y) + abs(n.z) + 1e-6);
    float2 oct = n.z >= 0.0 ? n.xy : ((1.0 - abs(n.yx)) * (n.xy >= 0.0 ? 1.0 : -1.0));
    return oct * 0.5 + 0.5;
}

float CalculateReflectionProbeWeightURP(float3 positionWS, float3 boxMin, float3 boxMax, float blendDistance)
{
    float3 dMin = positionWS - boxMin;
    float3 dMax = boxMax - positionWS;
    float minDist = min(min(min(dMin.x, dMin.y), dMin.z), min(min(dMax.x, dMax.y), dMax.z));
    if (minDist <= 0.0)
        return 0.0;
    return saturate(minDist / max(blendDistance, 0.0001));
}

half3 GlossyEnvironmentReflection(half3 reflectVector, float3 positionWS, half perceptualRoughness, half occlusion)
{
    #if !defined(_ENVIRONMENTREFLECTIONS_OFF)
        half mip = perceptualRoughness * (1.7h - 0.7h * perceptualRoughness) * 6.0h;

        #if USE_FORWARD_PLUS
            half3 irradiance = half3(0.0h, 0.0h, 0.0h);
            half totalWeight = 0.0h;
            int probeCount = min((int)urp_ReflProbes_Count, 16);
            for (int p = 0; p < probeCount && totalWeight < 0.999h; p++)
            {
                float4 boxMax = urp_ReflProbes_BoxMax[p];
                float4 boxMin = urp_ReflProbes_BoxMin[p];
                float4 probePos = urp_ReflProbes_ProbePosition[p];
                float weight = CalculateReflectionProbeWeightURP(positionWS, boxMin.xyz, boxMax.xyz, boxMax.w);
                if (weight <= 0.0001)
                    continue;
                half w = min((half)weight, 1.0h - totalWeight);
                half3 reflDir = BoxProjectedCubemapDirectionURP(reflectVector, positionWS, probePos, boxMin, boxMax);
                float2 octUV = PackNormalOctQuadEncodeURP(SafeNormalize((float3)reflDir));
                float4 scaleOff = urp_ReflProbes_MipScaleOffset[p];
                // A cubemap with a distinct color per level selects the nearest
                // integer mip, including level six on rough materials.
                float clampedMip = round(clamp((float)mip, 0.0, 6.0));
                float inset = exp2(clampedMip) * urp_ReflProbes_TileTexel;
                octUV = octUV * (1.0 - 2.0 * inset) + inset;
                float2 atlasUV = octUV * scaleOff.xy + scaleOff.zw;
                half3 sampleColor = SAMPLE_TEXTURE2D_LOD(urp_ReflProbes_Atlas, samplerurp_ReflProbes_Atlas, atlasUV, clampedMip).rgb;
                irradiance += sampleColor * w;
                totalWeight += w;
            }
            if (totalWeight < 0.999h)
            {
                half4 skyEnc = SAMPLE_TEXTURECUBE_LOD(unity_SpecCube0, samplerunity_SpecCube0, reflectVector, mip);
                half3 skyIrr = DecodeHDREnvURP(skyEnc, unity_SpecCube0_HDR);
                irradiance += skyIrr * (1.0h - totalWeight);
            }
            return irradiance * occlusion;
        #else
            half3 refl0 = BoxProjectedCubemapDirectionURP(reflectVector, positionWS, unity_SpecCube0_ProbePosition, unity_SpecCube0_BoxMin, unity_SpecCube0_BoxMax);
            half4 encodedIrradiance = SAMPLE_TEXTURECUBE_LOD(unity_SpecCube0, samplerunity_SpecCube0, refl0, mip);
            half3 irradiance = DecodeHDREnvURP(encodedIrradiance, unity_SpecCube0_HDR);

            #if defined(_REFLECTION_PROBE_BLENDING)
                // Renderer bounds determine which two probes can contribute.
                // Fade each one at its actual box faces, per shaded point.
                float3 extent0 = unity_SpecCube0_BoxMax.xyz - unity_SpecCube0_BoxMin.xyz;
                float3 extent1 = unity_SpecCube1_BoxMax.xyz - unity_SpecCube1_BoxMin.xyz;
                if (all(extent0 > 0.0))
                {
                    float w0 = CalculateReflectionProbeWeightURP(positionWS, unity_SpecCube0_BoxMin.xyz,
                        unity_SpecCube0_BoxMax.xyz, unity_SpecCube0_BoxMax.w);
                    float w1 = all(extent1 > 0.0) ? CalculateReflectionProbeWeightURP(positionWS,
                        unity_SpecCube1_BoxMin.xyz, unity_SpecCube1_BoxMax.xyz, unity_SpecCube1_BoxMax.w) : 0.0;
                    // BoxMin.w of the second slot carries relative importance.
                    // With equal priorities, the smaller volume wins. Peers
                    // share overlapping coverage in proportion to their fades.
                    float priority = unity_SpecCube1_BoxMin.w;
                    if (priority == 0.0)
                        priority = dot(extent1, extent1) - dot(extent0, extent0);
                    if (priority > 0.0)
                        w1 = min(w1, 1.0 - w0);
                    else if (priority < 0.0)
                        w0 = min(w0, 1.0 - w1);
                    float total = w0 + w1;
                    irradiance *= w0;
                    if (w1 > 0.0)
                    {
                        half3 refl1 = BoxProjectedCubemapDirectionURP(reflectVector, positionWS, unity_SpecCube1_ProbePosition, unity_SpecCube1_BoxMin, unity_SpecCube1_BoxMax);
                        half4 sample1 = SAMPLE_TEXTURECUBE_LOD(unity_SpecCube1, samplerunity_SpecCube1, refl1, mip);
                        irradiance += DecodeHDREnvURP(sample1, unity_SpecCube1_HDR) * w1;
                    }
                    irradiance /= max(total, 1.0);
                    if (total < 1.0 && _GlossyEnvironmentCubeMap_HDR.x > 0)
                    {
                        half4 sky = SAMPLE_TEXTURECUBE_LOD(_GlossyEnvironmentCubeMap, sampler_GlossyEnvironmentCubeMap, reflectVector, mip);
                        irradiance += DecodeHDREnvURP(sky, _GlossyEnvironmentCubeMap_HDR) * (1.0 - total);
                    }
                }
            #endif

            return irradiance * occlusion;
        #endif
    #else
        return _GlossyEnvironmentColor.rgb * occlusion;
    #endif
}

half3 GlossyEnvironmentReflection(half3 reflectVector, half perceptualRoughness, half occlusion)
{
    return GlossyEnvironmentReflection(reflectVector, float3(0.0, 0.0, 0.0), perceptualRoughness, occlusion);
}

half3 GlobalIllumination(BRDFData brdfData, half3 bakedGI, half occlusion, float3 positionWS, half3 normalWS, half3 viewDirectionWS)
{
    half3 reflectVector = reflect(-viewDirectionWS, normalWS);
    half NoV = saturate(dot(normalWS, viewDirectionWS));
    half fresnelTerm = Pow4(1.0h - NoV);

    half3 indirectDiffuse = bakedGI * occlusion;
    half3 indirectSpecular = GlossyEnvironmentReflection(reflectVector, positionWS, brdfData.perceptualRoughness, occlusion);

    return EnvironmentBRDF(brdfData, indirectDiffuse, indirectSpecular, fresnelTerm);
}

half3 GlobalIllumination(BRDFData brdfData, half3 bakedGI, half occlusion, half3 normalWS, half3 viewDirectionWS)
{
    return GlobalIllumination(brdfData, bakedGI, occlusion, float3(0.0, 0.0, 0.0), normalWS, viewDirectionWS);
}

#endif
