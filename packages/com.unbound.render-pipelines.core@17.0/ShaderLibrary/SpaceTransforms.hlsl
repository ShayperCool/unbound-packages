#ifndef UNBOUND_CORE_SPACE_TRANSFORMS_INCLUDED
#define UNBOUND_CORE_SPACE_TRANSFORMS_INCLUDED

#include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Macros.hlsl"

float4x4 GetObjectToWorldMatrix() { return UNITY_MATRIX_M; }
float4x4 GetWorldToObjectMatrix() { return UNITY_MATRIX_I_M; }
float4x4 GetPrevObjectToWorldMatrix() { return UNITY_PREV_MATRIX_M; }
float4x4 GetPrevWorldToObjectMatrix() { return UNITY_PREV_MATRIX_I_M; }

float3 GetCameraRelativePositionWS(float3 positionWS)
{
#if defined(SHADEROPTIONS_CAMERA_RELATIVE_RENDERING) && (SHADEROPTIONS_CAMERA_RELATIVE_RENDERING != 0)
    return positionWS - _WorldSpaceCameraPos;
#else
    return positionWS;
#endif
}

float3 GetAbsolutePositionWS(float3 positionRWS)
{
#if defined(SHADEROPTIONS_CAMERA_RELATIVE_RENDERING) && (SHADEROPTIONS_CAMERA_RELATIVE_RENDERING != 0)
    return positionRWS + _WorldSpaceCameraPos;
#else
    return positionRWS;
#endif
}
float4x4 GetWorldToViewMatrix() { return UNITY_MATRIX_V; }
float4x4 GetViewToWorldMatrix() { return UNITY_MATRIX_I_V; }
float4x4 GetViewToHClipMatrix() { return UNITY_MATRIX_P; }
float4x4 GetWorldToHClipMatrix() { return UNITY_MATRIX_VP; }

float GetOddNegativeScale()
{
    return unity_WorldTransformParams.w >= 0.0 ? 1.0 : -1.0;
}

float3x3 CreateTangentToWorld(float3 normal, float3 tangent, float flipSign)
{
    float sgn = flipSign * GetOddNegativeScale();
    float3 bitangent = cross(normal, tangent) * sgn;
    return float3x3(tangent, bitangent, normal);
}

float3 TransformObjectToWorld(float3 positionOS)
{
    return mul(GetObjectToWorldMatrix(), float4(positionOS, 1.0)).xyz;
}

float3 TransformWorldToObject(float3 positionWS)
{
    return mul(GetWorldToObjectMatrix(), float4(positionWS, 1.0)).xyz;
}

float3 TransformWorldToView(float3 positionWS)
{
    return mul(GetWorldToViewMatrix(), float4(positionWS, 1.0)).xyz;
}

float3 TransformViewToWorld(float3 positionVS)
{
    return mul(GetViewToWorldMatrix(), float4(positionVS, 1.0)).xyz;
}

float4 TransformObjectToHClip(float3 positionOS)
{
    return mul(GetWorldToHClipMatrix(), mul(GetObjectToWorldMatrix(), float4(positionOS, 1.0)));
}

float4 TransformWorldToHClip(float3 positionWS)
{
    return mul(GetWorldToHClipMatrix(), float4(positionWS, 1.0));
}

float4 TransformWViewToHClip(float3 positionVS)
{
    return mul(GetViewToHClipMatrix(), float4(positionVS, 1.0));
}

float3 TransformObjectToWorldDir(float3 dirOS, bool doNormalize = true)
{
    float3 dirWS = mul((float3x3)GetObjectToWorldMatrix(), dirOS);
    return doNormalize ? SafeNormalize(dirWS) : dirWS;
}

float3 TransformWorldToObjectDir(float3 dirWS, bool doNormalize = true)
{
    float3 dirOS = mul((float3x3)GetWorldToObjectMatrix(), dirWS);
    return doNormalize ? SafeNormalize(dirOS) : dirOS;
}

float3 TransformWorldToViewDir(float3 dirWS, bool doNormalize = false)
{
    float3 dirVS = mul((float3x3)GetWorldToViewMatrix(), dirWS);
    return doNormalize ? SafeNormalize(dirVS) : dirVS;
}

float3 TransformViewToWorldDir(float3 dirVS, bool doNormalize = false)
{
    float3 dirWS = mul((float3x3)GetViewToWorldMatrix(), dirVS);
    return doNormalize ? SafeNormalize(dirWS) : dirWS;
}

float3 TransformWorldToHClipDir(float3 directionWS, bool doNormalize = false)
{
    float3 dirCS = mul((float3x3)GetWorldToHClipMatrix(), directionWS);
    return doNormalize ? SafeNormalize(dirCS) : dirCS;
}

float3 TransformObjectToWorldNormal(float3 normalOS, bool doNormalize = true)
{
    float3 normalWS = mul(normalOS, (float3x3)GetWorldToObjectMatrix());
    return doNormalize ? SafeNormalize(normalWS) : normalWS;
}

float3 TransformWorldToObjectNormal(float3 normalWS, bool doNormalize = true)
{
    float3 normalOS = mul(normalWS, (float3x3)GetObjectToWorldMatrix());
    return doNormalize ? SafeNormalize(normalOS) : normalOS;
}

float3 TransformTangentToWorld(float3 dirTS, float3x3 tangentToWorld, bool doNormalize = false)
{
    float3 res = mul(dirTS, tangentToWorld);
    return doNormalize ? SafeNormalize(res) : res;
}

// Interpolation and nonuniform scaling can skew the tangent basis.
// Its transpose is the inverse only when the rows remain orthonormal.
float3x3 TangentCofactors(float3x3 basis)
{
    return float3x3(cross(basis[1], basis[2]), cross(basis[2], basis[0]), cross(basis[0], basis[1]));
}

float3 ResolveTangentProjection(float3 projected, float det, bool doNormalize)
{
    if (doNormalize)
        return SafeNormalize(projected) * (det < 0.0 ? -1.0 : 1.0);
    // A collapsed tangent frame has no inverse. Keep a zero direction
    // finite even on a degenerate triangle.
    return det != 0.0 ? projected / det : 0.0;
}

float3 TransformWorldToTangent(float3 dirWS, float3x3 tangentToWorld, bool doNormalize = true)
{
    float3x3 cofactor = TangentCofactors(tangentToWorld);
    float det = dot(tangentToWorld[0], cofactor[0]);
    float3 projected = mul(cofactor, dirWS);
    return ResolveTangentProjection(projected, det, doNormalize);
}

float3 TransformTangentToWorldDir(float3 dirTS, float3x3 tangentToWorld, bool doNormalize = false)
{
    float3x3 cofactor = TangentCofactors(tangentToWorld);
    float det = dot(tangentToWorld[0], cofactor[0]);
    float3 projected = mul(dirTS, cofactor);
    return ResolveTangentProjection(projected, det, doNormalize);
}

float3 TransformWorldToTangentDir(float3 dirWS, float3x3 tangentToWorld, bool doNormalize = false)
{
    float3 projected = mul(tangentToWorld, dirWS);
    return doNormalize ? SafeNormalize(projected) : projected;
}

float3 TransformWorldToViewNormal(float3 normalWS, bool doNormalize = false)
{
    float3 n = mul((float3x3)GetWorldToViewMatrix(), normalWS);
    return doNormalize ? SafeNormalize(n) : n;
}

float3 TransformViewToWorldNormal(float3 normalVS, bool doNormalize = false)
{
    float3 n = mul((float3x3)GetViewToWorldMatrix(), normalVS);
    return doNormalize ? SafeNormalize(n) : n;
}

#endif
