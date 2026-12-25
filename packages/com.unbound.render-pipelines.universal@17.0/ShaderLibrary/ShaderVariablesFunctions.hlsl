#ifndef UNBOUND_URP_SHADER_VARIABLES_FUNCTIONS_INCLUDED
#define UNBOUND_URP_SHADER_VARIABLES_FUNCTIONS_INCLUDED

#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/UnityInput.hlsl"

#ifndef TRANSFORM_TEX
#define TRANSFORM_TEX(tex, name) ((tex.xy) * name##_ST.xy + name##_ST.zw)
#endif

struct VertexPositionInputs
{
    float3 positionWS;
    float3 positionVS;
    float4 positionCS;
    float4 positionNDC;
};

struct VertexNormalInputs
{
    real3 tangentWS;
    real3 bitangentWS;
    float3 normalWS;
};

float3 GetCameraPositionWS()
{
    return _WorldSpaceCameraPos;
}

float3 GetCurrentViewPosition()
{
    return _WorldSpaceCameraPos;
}

float3 GetViewForwardDir()
{
    return -float3(UNITY_MATRIX_V[2].x, UNITY_MATRIX_V[2].y, UNITY_MATRIX_V[2].z);
}

float3 GetAbsolutePositionWS(float3 positionRWS)
{
    return positionRWS;
}

float3 GetCameraRelativePositionWS(float3 positionWS)
{
    return positionWS;
}

bool IsPerspectiveProjection()
{
    return (unity_OrthoParams.w == 0.0);
}

float3 GetWorldSpaceViewDir(float3 positionWS)
{
    if (unity_OrthoParams.w > 0.5)
    {
        // View direction points from the shaded surface toward the camera.
        return -GetViewForwardDir();
    }
    return _WorldSpaceCameraPos - positionWS;
}

half3 GetWorldSpaceNormalizeViewDir(float3 positionWS)
{
    return (half3)SafeNormalize(GetWorldSpaceViewDir(positionWS));
}

float4 GetScaledScreenParams()
{
    return (_ScaledScreenParams.x > 0.0) ? _ScaledScreenParams : _ScreenParams;
}

void TransformScreenUV(inout float2 uv, float screenHeight)
{
    #if UNITY_UV_STARTS_AT_TOP
    // On top-down UV APIs (Metal, Vulkan, D3D), screen-space textures
    // (_CameraDepthTexture, _CameraNormalsTexture, _ScreenSpaceOcclusionTexture,
    // _CameraOpaqueTexture) are rendered into flipped offscreen RTs (v=0 bottom,
    // v=1 top). Direct backbuffer draws are unflipped (_ProjectionParams.x > 0,
    // SV_Position.y=0 top), so flip Y to match offscreen texture orientation.
    if (_ProjectionParams.x > 0.0)
        uv.y = screenHeight - uv.y;
    #endif
}

void TransformScreenUV(inout float2 uv)
{
    #if UNITY_UV_STARTS_AT_TOP
    TransformScreenUV(uv, GetScaledScreenParams().y);
    #endif
}

void TransformNormalizedScreenUV(inout float2 uv)
{
    #if UNITY_UV_STARTS_AT_TOP
    TransformScreenUV(uv, 1.0);
    #endif
}

float2 GetNormalizedScreenSpaceUV(float2 positionCS)
{
    float4 sp = GetScaledScreenParams();
    float2 uv = positionCS.xy / max(sp.xy, float2(1.0, 1.0));
    TransformNormalizedScreenUV(uv);
    return uv;
}

float2 GetNormalizedScreenSpaceUV(float4 positionCS)
{
    return GetNormalizedScreenSpaceUV(positionCS.xy);
}

VertexPositionInputs GetVertexPositionInputs(float3 positionOS)
{
    VertexPositionInputs input;
    input.positionWS = TransformObjectToWorld(positionOS);
    input.positionVS = TransformWorldToView(input.positionWS);
    input.positionCS = TransformWorldToHClip(input.positionWS);
    float4 ndc = input.positionCS * 0.5f;
    input.positionNDC.xy = float2(ndc.x, ndc.y * _ProjectionParams.x) + ndc.w;
    input.positionNDC.zw = input.positionCS.zw;
    return input;
}

VertexNormalInputs GetVertexNormalInputs(float3 normalOS)
{
    VertexNormalInputs tbn;
    tbn.tangentWS = real3(1.0, 0.0, 0.0);
    tbn.bitangentWS = real3(0.0, 1.0, 0.0);
    tbn.normalWS = TransformObjectToWorldNormal(normalOS);
    return tbn;
}

// The per-draw sign can be unset on reflected instance transforms. Use
// the same affine frame as the position and normal transforms. A singular
// transform has no handedness, so retain the supplied orientation there.
float UrpTangentSign(float tangentW)
{
    float det = determinant((float3x3)UNITY_MATRIX_M);
    float orientation = det == 0.0 ? unity_WorldTransformParams.w : det;
    return tangentW * (orientation < 0.0 ? -1.0 : 1.0);
}

VertexNormalInputs GetVertexNormalInputs(float3 normalOS, float4 tangentOS)
{
    VertexNormalInputs tbn;
    float signVal = UrpTangentSign(tangentOS.w);
    tbn.normalWS = TransformObjectToWorldNormal(normalOS);
    tbn.tangentWS = TransformObjectToWorldDir(tangentOS.xyz);
    tbn.bitangentWS = cross(tbn.normalWS, tbn.tangentWS) * signVal;
    return tbn;
}

// Cross after interpolation, then normalize the resulting mapped normal.
// Interpolating a separate bitangent distorts the frame on curved triangles.
half3x3 UrpInterpolatedTangentFrame(float3 normal, float4 tangent)
{
    float3 bitangent = cross(normal, tangent.xyz) * tangent.w;
    return half3x3(tangent.xyz, bitangent, normal);
}

half3 NormalizeNormalPerVertex(half3 normalWS)
{
    return (half3)SafeNormalize((float3)normalWS);
}

half3 NormalizeNormalPerPixel(half3 normalWS)
{
    return (half3)SafeNormalize((float3)normalWS);
}

half3 UrpPackGBufferNormal(half3 n)
{
    n = NormalizeNormalPerPixel(n);
    #if defined(_GBUFFER_NORMALS_OCT)
        float3 v = (float3)n;
        v /= (abs(v.x) + abs(v.y) + abs(v.z) + 1e-7);
        if (v.z < 0.0)
        {
            float2 octWrap = (1.0 - abs(v.yx)) * float2(v.x >= 0.0 ? 1.0 : -1.0, v.y >= 0.0 ? 1.0 : -1.0);
            v.xy = octWrap;
        }
        return half3((half2)(v.xy * 0.5 + 0.5), 0.0h);
    #else
        return n;
    #endif
}

half3 UrpDecodeOctNormal(half2 encoded)
{
    half2 uv = encoded * 2.0h - 1.0h;
    half3 n = half3(uv, 1.0h - abs(uv.x) - abs(uv.y));
    half t = max(-n.z, 0.0h);
    n.xy += (n.xy >= 0.0h) ? -t : t;
    return (half3)SafeNormalize(n);
}

half3 UrpDecodeCameraNormal(half3 packedNormal)
{
    #if defined(_GBUFFER_NORMALS_OCT)
        return UrpDecodeOctNormal(packedNormal.xy);
    #else
        return packedNormal;
    #endif
}

real ComputeFogFactorZ0ToFar(float z)
{
    #if defined(FOG_LINEAR)
        return saturate(z * unity_FogParams.z + unity_FogParams.w);
    #elif defined(FOG_EXP)
        return saturate(exp2(-z * unity_FogParams.y));
    #elif defined(FOG_EXP2)
        float f = z * unity_FogParams.x;
        return saturate(exp2(-(f * f)));
    #else
        return 1.0;
    #endif
}

real ComputeFogFactor(float zPositionCS)
{
    #if defined(UNITY_REVERSED_Z)
        float clipZ_01 = unity_OrthoParams.w > 0.5
            ? saturate(1.0 - zPositionCS)
            : saturate(1.0 - zPositionCS / max(_ProjectionParams.y, 1e-4));
    #else
        float clipZ_01 = unity_OrthoParams.w > 0.5
            ? saturate(zPositionCS)
            : saturate(zPositionCS * _ProjectionParams.w);
    #endif
    float z0ToFar = clipZ_01 * _ProjectionParams.z;
    return ComputeFogFactorZ0ToFar(z0ToFar);
}

half ComputeFogIntensity(half fogFactor)
{
    #if defined(FOG_LINEAR) || defined(FOG_EXP) || defined(FOG_EXP2)
        return saturate(fogFactor);
    #else
        return 1.0h;
    #endif
}

half3 MixFogColor(half3 fragColor, half3 fogColor, half fogFactor)
{
    #if defined(FOG_LINEAR) || defined(FOG_EXP) || defined(FOG_EXP2)
        return lerp(fogColor, fragColor, saturate(fogFactor));
    #else
        return fragColor;
    #endif
}

half3 MixFog(half3 fragColor, half fogCoord)
{
    return MixFogColor(fragColor, (half3)unity_FogColor.rgb, fogCoord);
}

void AlphaDiscard(real alpha, real cutoff, real offset = 0.0)
{
    #ifdef _ALPHATEST_ON
        if (alpha < cutoff + offset) discard;
    #endif
}

half OutputAlpha(half alpha, bool isTransparent = false)
{
    return isTransparent ? alpha : 1.0h;
}

uint GetMeshRenderingLayer()
{
    return asuint(unity_RenderingLayer.x);
}

#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/ShaderVariablesFunctions.deprecated.hlsl"

#endif
