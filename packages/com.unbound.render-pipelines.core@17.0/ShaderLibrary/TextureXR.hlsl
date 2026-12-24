#ifndef UNBOUND_CORE_TEXTURE_XR_INCLUDED
#define UNBOUND_CORE_TEXTURE_XR_INCLUDED

#include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Common.hlsl"

#if defined(UNITY_STEREO_INSTANCING_ENABLED) && !defined(DISABLE_TEXTURE2D_X_ARRAY)
    #define SLICE_ARRAY_INDEX unity_StereoEyeIndex
    #define TEXTURE2D_X(textureName) TEXTURE2D_ARRAY(textureName)
    #define TEXTURE2D_X_FLOAT(textureName) TEXTURE2D_ARRAY_FLOAT(textureName)
    #define TEXTURE2D_X_HALF(textureName) TEXTURE2D_ARRAY_HALF(textureName)
    #define TEXTURE2D_X_INT(textureName) TEXTURE2D_ARRAY_INT(textureName)
    #define TEXTURE2D_X_UINT(textureName) TEXTURE2D_ARRAY_UINT(textureName)
    #define TEXTURE2D_X_SHADOW(textureName) TEXTURE2D_ARRAY_SHADOW(textureName)
    #define TEXTURE2D_X_MS(type, textureName) TEXTURE2D_MS(type, textureName)
    #define TEXTURE2D_X_PARAM(textureName, samplerName) TEXTURE2D_ARRAY_PARAM(textureName, samplerName)
    #define TEXTURE2D_X_ARGS(textureName, samplerName) TEXTURE2D_ARRAY_ARGS(textureName, samplerName)
    #define TEXTURE2D_X_HALF_PARAM(textureName, samplerName) TEXTURE2D_ARRAY_PARAM(textureName, samplerName)
    #define TEXTURE2D_X_HALF_ARGS(textureName, samplerName) TEXTURE2D_ARRAY_ARGS(textureName, samplerName)
    #define TEXTURE2D_X_FLOAT_PARAM(textureName, samplerName) TEXTURE2D_ARRAY_PARAM(textureName, samplerName)
    #define TEXTURE2D_X_FLOAT_ARGS(textureName, samplerName) TEXTURE2D_ARRAY_ARGS(textureName, samplerName)
    #define SAMPLE_TEXTURE2D_X(textureName, samplerName, coord2) SAMPLE_TEXTURE2D_ARRAY(textureName, samplerName, coord2, SLICE_ARRAY_INDEX)
    #define SAMPLE_TEXTURE2D_X_LOD(textureName, samplerName, coord2, lod) SAMPLE_TEXTURE2D_ARRAY_LOD(textureName, samplerName, coord2, SLICE_ARRAY_INDEX, lod)
    #define SAMPLE_TEXTURE2D_X_BIAS(textureName, samplerName, coord2, bias) SAMPLE_TEXTURE2D_ARRAY_LOD(textureName, samplerName, coord2, SLICE_ARRAY_INDEX, bias)
    #define LOAD_TEXTURE2D_X(textureName, unCoord2) LOAD_TEXTURE2D_ARRAY(textureName, unCoord2, SLICE_ARRAY_INDEX)
    #define LOAD_TEXTURE2D_X_LOD(textureName, unCoord2, lod) LOAD_TEXTURE2D_ARRAY_LOD(textureName, unCoord2, SLICE_ARRAY_INDEX, lod)
    #define GATHER_TEXTURE2D_X(textureName, samplerName, coord2) textureName.Gather(samplerName, float3(coord2, SLICE_ARRAY_INDEX))
    #define GATHER_RED_TEXTURE2D_X(textureName, samplerName, coord2) textureName.GatherRed(samplerName, float3(coord2, SLICE_ARRAY_INDEX))
    #define GATHER_GREEN_TEXTURE2D_X(textureName, samplerName, coord2) textureName.GatherGreen(samplerName, float3(coord2, SLICE_ARRAY_INDEX))
    #define GATHER_BLUE_TEXTURE2D_X(textureName, samplerName, coord2) textureName.GatherBlue(samplerName, float3(coord2, SLICE_ARRAY_INDEX))
    #define GATHER_ALPHA_TEXTURE2D_X(textureName, samplerName, coord2) textureName.GatherAlpha(samplerName, float3(coord2, SLICE_ARRAY_INDEX))
#else
    #define SLICE_ARRAY_INDEX 0
    #define TEXTURE2D_X(textureName) TEXTURE2D(textureName)
    #define TEXTURE2D_X_FLOAT(textureName) TEXTURE2D_FLOAT(textureName)
    #define TEXTURE2D_X_HALF(textureName) TEXTURE2D_HALF(textureName)
    #define TEXTURE2D_X_INT(textureName) TEXTURE2D_INT(textureName)
    #define TEXTURE2D_X_UINT(textureName) TEXTURE2D_UINT(textureName)
    #define TEXTURE2D_X_SHADOW(textureName) TEXTURE2D_SHADOW(textureName)
    #define TEXTURE2D_X_MS(type, textureName) TEXTURE2D_MS(type, textureName)
    #define TEXTURE2D_X_PARAM(textureName, samplerName) TEXTURE2D_PARAM(textureName, samplerName)
    #define TEXTURE2D_X_ARGS(textureName, samplerName) TEXTURE2D_ARGS(textureName, samplerName)
    #define TEXTURE2D_X_HALF_PARAM(textureName, samplerName) TEXTURE2D_PARAM(textureName, samplerName)
    #define TEXTURE2D_X_HALF_ARGS(textureName, samplerName) TEXTURE2D_ARGS(textureName, samplerName)
    #define TEXTURE2D_X_FLOAT_PARAM(textureName, samplerName) TEXTURE2D_PARAM(textureName, samplerName)
    #define TEXTURE2D_X_FLOAT_ARGS(textureName, samplerName) TEXTURE2D_ARGS(textureName, samplerName)
    #define SAMPLE_TEXTURE2D_X(textureName, samplerName, coord2) SAMPLE_TEXTURE2D(textureName, samplerName, coord2)
    #define SAMPLE_TEXTURE2D_X_LOD(textureName, samplerName, coord2, lod) SAMPLE_TEXTURE2D_LOD(textureName, samplerName, coord2, lod)
    #define SAMPLE_TEXTURE2D_X_BIAS(textureName, samplerName, coord2, bias) SAMPLE_TEXTURE2D_BIAS(textureName, samplerName, coord2, bias)
    #define LOAD_TEXTURE2D_X(textureName, unCoord2) LOAD_TEXTURE2D(textureName, unCoord2)
    #define LOAD_TEXTURE2D_X_LOD(textureName, unCoord2, lod) LOAD_TEXTURE2D_LOD(textureName, unCoord2, lod)
    #define GATHER_TEXTURE2D_X(textureName, samplerName, coord2) GATHER_TEXTURE2D(textureName, samplerName, coord2)
    #define GATHER_RED_TEXTURE2D_X(textureName, samplerName, coord2) GATHER_RED_TEXTURE2D(textureName, samplerName, coord2)
    #define GATHER_GREEN_TEXTURE2D_X(textureName, samplerName, coord2) GATHER_GREEN_TEXTURE2D(textureName, samplerName, coord2)
    #define GATHER_BLUE_TEXTURE2D_X(textureName, samplerName, coord2) GATHER_BLUE_TEXTURE2D(textureName, samplerName, coord2)
    #define GATHER_ALPHA_TEXTURE2D_X(textureName, samplerName, coord2) GATHER_ALPHA_TEXTURE2D(textureName, samplerName, coord2)
#endif

#endif
