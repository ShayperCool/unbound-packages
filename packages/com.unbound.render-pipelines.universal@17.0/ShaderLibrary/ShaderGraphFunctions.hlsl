#ifndef UNBOUND_URP_SHADERGRAPH_FUNCTIONS_INCLUDED
#define UNBOUND_URP_SHADERGRAPH_FUNCTIONS_INCLUDED

#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/GlobalIllumination.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareOpaqueTexture.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareNormalsTexture.hlsl"

float UrpShaderGraphSampleSceneDepth(float2 uv)
{
    return SampleSceneDepth(uv);
}

half3 UrpShaderGraphSampleSceneColor(float2 uv)
{
    return SampleSceneColor(uv);
}

float3 UrpShaderGraphSampleSceneNormal(float2 uv)
{
    return SampleSceneNormals(uv);
}

half3 UrpShaderGraphBakedGI(float3 positionWS, half3 normalWS, uint2 positionSS, float2 uvStaticLightmap, float2 uvDynamicLightmap, bool applyScaling)
{
    #if defined(LIGHTMAP_ON)
        return SampleLightmap(uvStaticLightmap, normalWS);
    #elif defined(PROBE_VOLUMES_L1) || defined(PROBE_VOLUMES_L2)
        half3 viewDirWS = GetWorldSpaceNormalizeViewDir(positionWS);
        return SampleProbeVolumePixel(SampleSH(normalWS), positionWS, normalWS, viewDirWS, (float2)positionSS, GetMeshRenderingLayer());
    #else
        return SampleSH(normalWS);
    #endif
}

half3 UrpShaderGraphReflectionProbe(float3 viewDir, float3 normal, float lod)
{
    half3 reflectVector = reflect(-viewDir, normal);
    return GlossyEnvironmentReflection(reflectVector, lod / 6.0h, 1.0h);
}

void UrpShaderGraphFog(float3 position, out float4 color, out float density)
{
    color = unity_FogColor;
    density = ComputeFogFactor(position.z);
}

// Must match ShaderGraphLibrary/Functions.hlsl signatures & macro kinds so downstream
// `#ifndef SHADERGRAPH_*` guards bind to real URP runtime implementations.
#define SHADERGRAPH_SAMPLE_SCENE_DEPTH(uv) UrpShaderGraphSampleSceneDepth(uv)
#define SHADERGRAPH_SAMPLE_SCENE_COLOR(uv) UrpShaderGraphSampleSceneColor(uv)
#define SHADERGRAPH_SAMPLE_SCENE_NORMAL(uv) UrpShaderGraphSampleSceneNormal(uv)
#define SHADERGRAPH_BAKED_GI(positionWS, normalWS, positionSS, uvStaticLightmap, uvDynamicLightmap, applyScaling) \
    UrpShaderGraphBakedGI(positionWS, normalWS, positionSS, uvStaticLightmap, uvDynamicLightmap, applyScaling)
#define SHADERGRAPH_REFLECTION_PROBE(viewDir, normal, lod) UrpShaderGraphReflectionProbe(viewDir, normal, lod)
#define SHADERGRAPH_FOG(position, color, density) UrpShaderGraphFog(position, color, density)
#define SHADERGRAPH_AMBIENT_SKY (unity_AmbientSky.rgb)
#define SHADERGRAPH_AMBIENT_EQUATOR (unity_AmbientEquator.rgb)
#define SHADERGRAPH_AMBIENT_GROUND (unity_AmbientGround.rgb)
#define SHADERGRAPH_OBJECT_POSITION (UNITY_MATRIX_M._m03_m13_m23)

#endif
