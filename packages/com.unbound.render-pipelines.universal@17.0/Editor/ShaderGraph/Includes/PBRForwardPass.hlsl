#ifndef UNBOUND_URP_SG_PBR_FORWARD_PASS_INCLUDED
#define UNBOUND_URP_SG_PBR_FORWARD_PASS_INCLUDED

#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

PackedVaryings vert(Attributes input)
{
    Varyings output = BuildVaryings(input);
    return PackVaryings(output);
}

half4 frag(PackedVaryings packedInput) : SV_Target
{
    Varyings unpacked = UnpackVaryings(packedInput);
    UNITY_SETUP_INSTANCE_ID(unpacked);

    SurfaceDescription sd = BuildSurfaceDescription(unpacked);

    #if defined(_ALPHATEST_ON)
        clip(sd.Alpha - sd.AlphaClipThreshold);
    #endif

    SurfaceData surfaceData;
    ZERO_INITIALIZE(SurfaceData, surfaceData);
    surfaceData.albedo = sd.BaseColor;
    surfaceData.alpha = sd.Alpha;
    #if defined(_SPECULAR_SETUP)
        surfaceData.specular = sd.Specular;
        surfaceData.metallic = 0.0h;
    #else
        surfaceData.metallic = sd.Metallic;
        surfaceData.specular = half3(0.0h, 0.0h, 0.0h);
    #endif
    surfaceData.smoothness = sd.Smoothness;
    surfaceData.occlusion = sd.Occlusion;
    surfaceData.emission = sd.Emission;
    #if defined(_NORMALMAP)
        surfaceData.normalTS = sd.NormalTS;
    #else
        surfaceData.normalTS = half3(0.0h, 0.0h, 1.0h);
    #endif

    #if defined(VARYINGS_NEED_POSITION_WS)
        float3 posWS = unpacked.positionWS;
    #else
        float3 posWS = float3(0.0, 0.0, 0.0);
    #endif
    #if defined(VARYINGS_NEED_NORMAL_WS)
        half3 nWS = (half3)SafeNormalize(unpacked.normalWS);
    #else
        half3 nWS = half3(0.0h, 1.0h, 0.0h);
    #endif
    #if defined(VARYINGS_NEED_TANGENT_WS)
        half3 tWS = (half3)SafeNormalize(unpacked.tangentWS.xyz);
        half3 bWS = (half3)cross((float3)nWS, (float3)tWS) * unpacked.tangentWS.w;
        half3x3 tbn = half3x3(tWS, bWS, nWS);
        #if defined(_NORMAL_DROPOFF_WS)
            if (dot(sd.NormalWS, sd.NormalWS) > 1e-6h)
                nWS = (half3)SafeNormalize((float3)sd.NormalWS);
        #elif defined(_NORMAL_DROPOFF_OS)
            if (dot(sd.NormalOS, sd.NormalOS) > 1e-6h)
                nWS = (half3)TransformObjectToWorldNormal((float3)sd.NormalOS);
        #elif defined(_NORMALMAP)
            nWS = (half3)SafeNormalize(mul(surfaceData.normalTS, tbn));
        #endif
    #else
        half3x3 tbn = half3x3(half3(1,0,0), half3(0,1,0), nWS);
        #if defined(_NORMAL_DROPOFF_WS)
            if (dot(sd.NormalWS, sd.NormalWS) > 1e-6h)
                nWS = (half3)SafeNormalize((float3)sd.NormalWS);
        #elif defined(_NORMAL_DROPOFF_OS)
            if (dot(sd.NormalOS, sd.NormalOS) > 1e-6h)
                nWS = (half3)TransformObjectToWorldNormal((float3)sd.NormalOS);
        #endif
    #endif

    InputData inputData;
    ZERO_INITIALIZE(InputData, inputData);
    inputData.positionWS = posWS;
    inputData.positionCS = unpacked.positionCS;
    inputData.normalWS = nWS;
    inputData.viewDirectionWS = GetWorldSpaceNormalizeViewDir(posWS);
    inputData.shadowCoord = TransformWorldToShadowCoord(posWS);
    #if defined(VARYINGS_NEED_FOG_AND_VERTEX_LIGHT)
        inputData.fogCoord = unpacked.fogFactorAndVertexLight.x;
        inputData.vertexLighting = unpacked.fogFactorAndVertexLight.yzw;
    #else
        float viewDist = max(0.0, -TransformWorldToView(posWS).z);
        inputData.fogCoord = (half)ComputeFogFactorZ0ToFar(viewDist);
    #endif
    #if defined(LIGHTMAP_ON) && defined(VARYINGS_NEED_TEXCOORD1)
        inputData.bakedGI = SampleLightmap(unpacked.texCoord1.xy * unity_LightmapST.xy + unity_LightmapST.zw, nWS);
    #else
        inputData.bakedGI = SampleSH(nWS);
    #endif
    inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(unpacked.positionCS);
    inputData.shadowMask = half4(1.0h, 1.0h, 1.0h, 1.0h);
    inputData.tangentToWorld = tbn;

    half4 color = UniversalFragmentPBR(inputData, surfaceData);
    color.rgb = MixFog(color.rgb, inputData.fogCoord);
    return color;
}

#endif
