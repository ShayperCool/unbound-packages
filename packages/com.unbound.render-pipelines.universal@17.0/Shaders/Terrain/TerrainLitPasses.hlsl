#ifndef UNBOUND_URP_TERRAIN_LIT_PASSES_INCLUDED
#define UNBOUND_URP_TERRAIN_LIT_PASSES_INCLUDED

#include "Packages/com.unity.render-pipelines.universal/Shaders/Terrain/TerrainLitInput.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/UnityGBuffer.hlsl"

struct TerrainVertIn
{
    float4 positionOS : POSITION;
    float3 normalOS   : NORMAL;
    float2 texcoord   : TEXCOORD0;
    float2 lightmapUV : TEXCOORD1;
#if defined(UNBOUND_TERRAIN_MANUAL_INSTANCE_ID)
    uint instanceID   : SV_InstanceID;
#endif
    UNITY_VERTEX_INPUT_INSTANCE_ID
};

struct TerrainVertOut
{
    float4 positionCS  : SV_POSITION;
    float2 controlUV   : TEXCOORD0;
    float3 positionWS  : TEXCOORD1;
    float3 normalWS    : TEXCOORD2;
    float4 shadowCoord : TEXCOORD3;
    float2 lightmapUV  : TEXCOORD4;
    half fogFactor     : TEXCOORD5;
    UNITY_VERTEX_INPUT_INSTANCE_ID
};

TerrainVertOut TerrainVertexCommon(TerrainVertIn v)
{
    TerrainVertOut o;
    UNITY_SETUP_INSTANCE_ID(v);
    UNITY_TRANSFER_INSTANCE_ID(v, o);

    float3 posOS = v.positionOS.xyz;
    float3 normOS = v.normalOS;
    float2 uv0 = v.texcoord;
#if defined(UNBOUND_TERRAIN_MANUAL_INSTANCE_ID)
    uint instId = v.instanceID;
#else
    uint instId = 0;
#endif
    ApplyTerrainInstancingVertex(posOS, normOS, uv0, instId);

    VertexPositionInputs posIn = GetVertexPositionInputs(posOS);
    o.positionCS = posIn.positionCS;
    o.positionWS = posIn.positionWS;
    o.normalWS = TransformObjectToWorldNormal(normOS);
    o.controlUV = uv0;
    o.shadowCoord = GetShadowCoord(posIn);
    o.lightmapUV = uv0 * unity_LightmapST.xy + unity_LightmapST.zw;
    o.fogFactor = (half)ComputeFogFactorZ0ToFar(max(0.0, -posIn.positionVS.z));
    return o;
}

// Terrain grid endpoints correspond to the first and last texel centers.
// Interpolated patch normals lose fine relief on coarse LOD triangles.
half3 TerrainWorldNormal(float2 uv, float3 vertexNormalWS)
{
    #if defined(INSTANCING_ON) && defined(_TERRAIN_INSTANCED_PERPIXEL_NORMAL)
        float2 texel = _TerrainHeightmapRecipSize.xy;
        float2 normalUV = uv * (1.0 - texel) + 0.5 * texel;
        float3 n = SAMPLE_TEXTURE2D(_TerrainNormalmapTexture, sampler_TerrainNormalmapTexture, normalUV).xyz;
        return TransformObjectToWorldNormal(n * 2.0 - 1.0);
    #else
        return NormalizeNormalPerPixel((half3)vertexNormalWS);
    #endif
}

void EvaluateTerrainSurface(float2 controlUV, float3 normalWS, out SurfaceData surf, out half3 blendedNormalWS, out half totalWeight)
{
    #ifdef _ALPHATEST_ON
        half hole = SAMPLE_TEXTURE2D(_TerrainHolesTexture, sampler_TerrainHolesTexture, controlUV).r;
        clip(hole - 0.5h);
    #endif

    uint width, height;
    _Control.GetDimensions(width, height);
    float2 controlSize = float2(width, height);
    float2 weightsUV = (controlUV * (controlSize - 1.0) + 0.5) / controlSize;
    half4 w = SAMPLE_TEXTURE2D(_Control, sampler_Control, weightsUV);
    totalWeight = dot(w, half4(1.0h, 1.0h, 1.0h, 1.0h));
    #ifdef UNBOUND_TERRAIN_ADD_PASS
        clip(totalWeight - 0.004h);
    #endif

    half4 normW = totalWeight > 0.0001h ? (w / totalWeight) : half4(1.0h, 0.0h, 0.0h, 0.0h);

    float2 uv0 = controlUV * _Splat0_ST.xy + _Splat0_ST.zw;
    float2 uv1 = controlUV * _Splat1_ST.xy + _Splat1_ST.zw;
    float2 uv2 = controlUV * _Splat2_ST.xy + _Splat2_ST.zw;
    float2 uv3 = controlUV * _Splat3_ST.xy + _Splat3_ST.zw;

    half4 s0 = SAMPLE_TEXTURE2D(_Splat0, sampler_Splat0, uv0);
    half4 s1 = SAMPLE_TEXTURE2D(_Splat1, sampler_Splat1, uv1);
    half4 s2 = SAMPLE_TEXTURE2D(_Splat2, sampler_Splat2, uv2);
    half4 s3 = SAMPLE_TEXTURE2D(_Splat3, sampler_Splat3, uv3);

    half3 r0 = dot(_DiffuseRemapScale0.rgb, _DiffuseRemapScale0.rgb) > 1e-5h ? _DiffuseRemapScale0.rgb : half3(1.0h, 1.0h, 1.0h);
    half3 r1 = dot(_DiffuseRemapScale1.rgb, _DiffuseRemapScale1.rgb) > 1e-5h ? _DiffuseRemapScale1.rgb : half3(1.0h, 1.0h, 1.0h);
    half3 r2 = dot(_DiffuseRemapScale2.rgb, _DiffuseRemapScale2.rgb) > 1e-5h ? _DiffuseRemapScale2.rgb : half3(1.0h, 1.0h, 1.0h);
    half3 r3 = dot(_DiffuseRemapScale3.rgb, _DiffuseRemapScale3.rgb) > 1e-5h ? _DiffuseRemapScale3.rgb : half3(1.0h, 1.0h, 1.0h);

    half3 albedo =
        (s0.rgb * r0) * normW.r +
        (s1.rgb * r1) * normW.g +
        (s2.rgb * r2) * normW.b +
        (s3.rgb * r3) * normW.a;

    half4 metallicVec = half4(_Metallic0, _Metallic1, _Metallic2, _Metallic3);
    half4 smoothVec = half4(_Smoothness0, _Smoothness1, _Smoothness2, _Smoothness3);
    half4 occVec = half4(1.0h, 1.0h, 1.0h, 1.0h);

    #ifdef _MASKMAP
        half4 m0 = SAMPLE_TEXTURE2D(_Mask0, sampler_Mask0, uv0) * _MaskMapRemapScale0 + _MaskMapRemapOffset0;
        half4 m1 = SAMPLE_TEXTURE2D(_Mask1, sampler_Mask1, uv1) * _MaskMapRemapScale1 + _MaskMapRemapOffset1;
        half4 m2 = SAMPLE_TEXTURE2D(_Mask2, sampler_Mask2, uv2) * _MaskMapRemapScale2 + _MaskMapRemapOffset2;
        half4 m3 = SAMPLE_TEXTURE2D(_Mask3, sampler_Mask3, uv3) * _MaskMapRemapScale3 + _MaskMapRemapOffset3;
        if (_LayerHasMask0 > 0.5h) { metallicVec.x = m0.r; occVec.x = m0.g; smoothVec.x = m0.a; }
        if (_LayerHasMask1 > 0.5h) { metallicVec.y = m1.r; occVec.y = m1.g; smoothVec.y = m1.a; }
        if (_LayerHasMask2 > 0.5h) { metallicVec.z = m2.r; occVec.z = m2.g; smoothVec.z = m2.a; }
        if (_LayerHasMask3 > 0.5h) { metallicVec.w = m3.r; occVec.w = m3.g; smoothVec.w = m3.a; }
    #endif

    half metallic = saturate(dot(normW, metallicVec));
    half smoothness = saturate(dot(normW, smoothVec));
    half occlusion = saturate(dot(normW, occVec));

    half3 nWS = TerrainWorldNormal(controlUV, normalWS);
    blendedNormalWS = nWS;
    #ifdef _NORMALMAP
        half3 n0 = (half3)UnpackNormalScale(SAMPLE_TEXTURE2D(_Normal0, sampler_Normal0, uv0), _NormalScale0 > 0.001h ? _NormalScale0 : 1.0h);
        half3 n1 = (half3)UnpackNormalScale(SAMPLE_TEXTURE2D(_Normal1, sampler_Normal1, uv1), _NormalScale1 > 0.001h ? _NormalScale1 : 1.0h);
        half3 n2 = (half3)UnpackNormalScale(SAMPLE_TEXTURE2D(_Normal2, sampler_Normal2, uv2), _NormalScale2 > 0.001h ? _NormalScale2 : 1.0h);
        half3 n3 = (half3)UnpackNormalScale(SAMPLE_TEXTURE2D(_Normal3, sampler_Normal3, uv3), _NormalScale3 > 0.001h ? _NormalScale3 : 1.0h);
        half3 nTS = SafeNormalize(n0 * normW.r + n1 * normW.g + n2 * normW.b + n3 * normW.a);
        half3 tangentWS = SafeNormalize(cross(nWS, half3(0.0h, 0.0h, 1.0h)));
        half3 bitangentWS = SafeNormalize(cross(tangentWS, nWS));
        blendedNormalWS = SafeNormalize(tangentWS * nTS.x + bitangentWS * nTS.y + nWS * nTS.z);
    #endif

    surf.albedo = albedo;
    surf.specular = half3(0.0h, 0.0h, 0.0h);
    surf.metallic = metallic;
    surf.smoothness = smoothness;
    surf.normalTS = half3(0.0h, 0.0h, 1.0h);
    surf.emission = half3(0.0h, 0.0h, 0.0h);
    surf.occlusion = occlusion;
    surf.alpha = 1.0h;
    surf.clearCoatMask = 0.0h;
    surf.clearCoatSmoothness = 0.0h;
}

InputData BuildTerrainInputData(TerrainVertOut i, half3 nWS)
{
    InputData inputData;
    inputData.positionWS = i.positionWS;
    inputData.positionCS = i.positionCS;
    inputData.normalWS = nWS;
    inputData.viewDirectionWS = GetWorldSpaceNormalizeViewDir(i.positionWS);
    #if defined(_MAIN_LIGHT_SHADOWS_CASCADE)
        inputData.shadowCoord = TransformWorldToShadowCoord(i.positionWS);
    #else
        inputData.shadowCoord = i.shadowCoord;
    #endif
    inputData.fogCoord = i.fogFactor;
    inputData.vertexLighting = half3(0.0h, 0.0h, 0.0h);
    inputData.bakedGI = SampleLightmap(i.lightmapUV, nWS);
    inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.positionCS);
    inputData.shadowMask = half4(1.0h, 1.0h, 1.0h, 1.0h);
    inputData.tangentToWorld = half3x3(half3(1,0,0), half3(0,1,0), nWS);
    return inputData;
}

half4 TerrainForwardFrag(TerrainVertOut i) : SV_Target
{
    UNITY_SETUP_INSTANCE_ID(i);
    SurfaceData surf;
    half3 nWS;
    half totalWeight;
    EvaluateTerrainSurface(i.controlUV, i.normalWS, surf, nWS, totalWeight);
    InputData inputData = BuildTerrainInputData(i, nWS);
    half4 col = UniversalFragmentPBR(inputData, surf);
    #ifdef UNBOUND_TERRAIN_ADD_PASS
        col.rgb = MixFogColor(col.rgb, half3(0.0h, 0.0h, 0.0h), inputData.fogCoord) * totalWeight;
    #else
        half baseScale = (_NumLayersCount > 4.5h) ? saturate(totalWeight) : (totalWeight > 0.0001h ? saturate(totalWeight) : 1.0h);
        col.rgb = MixFog(col.rgb * baseScale, inputData.fogCoord);
    #endif
    return half4(col.rgb, 1.0h);
}

FragmentOutput TerrainGBufferFrag(TerrainVertOut i)
{
    UNITY_SETUP_INSTANCE_ID(i);
    SurfaceData surf;
    half3 nWS;
    half totalWeight;
    EvaluateTerrainSurface(i.controlUV, i.normalWS, surf, nWS, totalWeight);
    InputData inputData = BuildTerrainInputData(i, nWS);
    return UniversalFragmentGBuffer(inputData, surf);
}

struct TerrainShadowOut
{
    float4 posCS : SV_POSITION;
    float2 controlUV : TEXCOORD0;
};

TerrainShadowOut TerrainShadowVert(TerrainVertIn v)
{
    UNITY_SETUP_INSTANCE_ID(v);
    TerrainShadowOut o;
    float3 posOS = v.positionOS.xyz;
    float3 normOS = v.normalOS;
    float2 uv0 = v.texcoord;
#if defined(UNBOUND_TERRAIN_MANUAL_INSTANCE_ID)
    uint instId = v.instanceID;
#else
    uint instId = 0;
#endif
    ApplyTerrainInstancingVertex(posOS, normOS, uv0, instId);
    float3 posWS = TransformObjectToWorld(posOS);
    float3 normWS = TransformObjectToWorldNormal(normOS);
    #if _CASTING_PUNCTUAL_LIGHT_SHADOW
        float3 lightDirectionWS = normalize(_LightPosition.xyz - posWS);
    #else
        float3 lightDirectionWS = _LightDirection;
    #endif
    posWS = ApplyShadowBias(posWS, normWS, lightDirectionWS);
    o.posCS = ApplyShadowClamping(TransformWorldToHClip(posWS));
    o.controlUV = uv0;
    return o;
}

half4 TerrainShadowFrag(TerrainShadowOut i) : SV_Target
{
    #ifdef _ALPHATEST_ON
        half hole = SAMPLE_TEXTURE2D(_TerrainHolesTexture, sampler_TerrainHolesTexture, i.controlUV).r;
        clip(hole - 0.5h);
    #endif
    return 0;
}

half4 TerrainDepthFrag(TerrainVertOut i) : SV_Target
{
    #ifdef _ALPHATEST_ON
        half hole = SAMPLE_TEXTURE2D(_TerrainHolesTexture, sampler_TerrainHolesTexture, i.controlUV).r;
        clip(hole - 0.5h);
    #endif
    return 0;
}

half4 TerrainDepthNormalsFrag(TerrainVertOut i) : SV_Target
{
    UNITY_SETUP_INSTANCE_ID(i);
    #ifdef _ALPHATEST_ON
        half hole = SAMPLE_TEXTURE2D(_TerrainHolesTexture, sampler_TerrainHolesTexture, i.controlUV).r;
        clip(hole - 0.5h);
    #endif
    half3 n = TerrainWorldNormal(i.controlUV, i.normalWS);
    return half4(n, 0.0h);
}

#endif
