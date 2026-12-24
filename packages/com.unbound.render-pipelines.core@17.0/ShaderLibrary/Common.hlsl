#ifndef UNBOUND_CORE_COMMON_INCLUDED
#define UNBOUND_CORE_COMMON_INCLUDED

#if defined(SHADER_API_VULKAN)
    #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/API/Vulkan.hlsl"
#elif defined(SHADER_API_METAL)
    #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/API/Metal.hlsl"
#elif defined(SHADER_API_GLCORE)
    #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/API/GLCore.hlsl"
#elif defined(SHADER_API_GLES3)
    #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/API/GLES3.hlsl"
#elif defined(SHADER_API_WEBGPU)
    #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/API/WebGPU.hlsl"
#else
    #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/API/D3D11.hlsl"
#endif

#include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Macros.hlsl"

#ifndef texture2D
#define texture2D Texture2D
#endif

#ifndef SAMPLE_DEPTH_TEXTURE
#define SAMPLE_DEPTH_TEXTURE(textureName, samplerName, coord2)          SAMPLE_TEXTURE2D(textureName, samplerName, coord2).r
#endif
#ifndef SAMPLE_DEPTH_TEXTURE_LOD
#define SAMPLE_DEPTH_TEXTURE_LOD(textureName, samplerName, coord2, lod) SAMPLE_TEXTURE2D_LOD(textureName, samplerName, coord2, lod).r
#endif
#ifndef LOAD_DEPTH_TEXTURE
#define LOAD_DEPTH_TEXTURE(textureName, unCoord2)                       LOAD_TEXTURE2D(textureName, unCoord2).r
#endif

// Compute consumers need a transform when no instance is bound. Raster
// pipelines may declare their own constant in the same translation unit.
#if defined(SHADER_STAGE_COMPUTE)
static const float4x4 k_identity4x4 = float4x4(
    1, 0, 0, 0,
    0, 1, 0, 0,
    0, 0, 1, 0,
    0, 0, 0, 1);
#endif

#define PI          3.14159265358979323846
#define TWO_PI      6.28318530717958647693
#define FOUR_PI     12.56637061435917295385
#define HALF_PI     1.57079632679489661923
#define INV_PI      0.31830988618379067154
#define INV_TWO_PI  0.15915494309189533577
#define INV_FOUR_PI 0.07957747154594766788
#define UNITY_PI    PI
#define UNITY_TWO_PI TWO_PI
#define UNITY_FOUR_PI FOUR_PI
#define UNITY_HALF_PI HALF_PI
#define UNITY_INV_PI INV_PI
#define UNITY_INV_TWO_PI INV_TWO_PI
#define UNITY_INV_FOUR_PI INV_FOUR_PI
#define FLT_EPS     1.192092896e-07
#define FLT_MIN     1.175494351e-38
#define FLT_MAX     3.402823466e+38
#define FLT_INF     asfloat(0x7F800000u)
#define FLT_NAN     asfloat(0x7FC00000u)
#define HALF_EPS    4.8828125e-04
#define HALF_MIN    6.103515625e-05
#define HALF_MIN_SQRT 0.0078125
#define HALF_MAX    65504.0

float Sq(float x) { return x * x; }
float2 Sq(float2 x) { return x * x; }
float3 Sq(float3 x) { return x * x; }
float4 Sq(float4 x) { return x * x; }

float Pow2(float x) { return x * x; }
float2 Pow2(float2 x) { return x * x; }
float3 Pow2(float3 x) { return x * x; }
float4 Pow2(float4 x) { return x * x; }

float Pow3(float x) { return x * x * x; }
float Pow4(float x) { float x2 = x * x; return x2 * x2; }
float2 Pow4(float2 x) { float2 x2 = x * x; return x2 * x2; }
float3 Pow4(float3 x) { float3 x2 = x * x; return x2 * x2; }
float4 Pow4(float4 x) { float4 x2 = x * x; return x2 * x2; }

float PositivePow(float base, float power) { return pow(max(abs(base), FLT_EPS), power); }
float2 PositivePow(float2 base, float2 power) { return pow(max(abs(base), float2(FLT_EPS, FLT_EPS)), power); }
float3 PositivePow(float3 base, float3 power) { return pow(max(abs(base), float3(FLT_EPS, FLT_EPS, FLT_EPS)), power); }
float4 PositivePow(float4 base, float4 power) { return pow(max(abs(base), float4(FLT_EPS, FLT_EPS, FLT_EPS, FLT_EPS)), power); }

float SafePositivePow(float base, float power) { return pow(max(abs(base), FLT_EPS), power); }
float2 SafePositivePow(float2 base, float2 power) { return pow(max(abs(base), float2(FLT_EPS, FLT_EPS)), power); }
float3 SafePositivePow(float3 base, float3 power) { return pow(max(abs(base), float3(FLT_EPS, FLT_EPS, FLT_EPS)), power); }
float4 SafePositivePow(float4 base, float4 power) { return pow(max(abs(base), float4(FLT_EPS, FLT_EPS, FLT_EPS, FLT_EPS)), power); }
float2 SafePositivePow(float2 base, float power) { return SafePositivePow(base, float2(power, power)); }
float3 SafePositivePow(float3 base, float power) { return SafePositivePow(base, float3(power, power, power)); }
float4 SafePositivePow(float4 base, float power) { return SafePositivePow(base, float4(power, power, power, power)); }

float SafePositivePow_float(float base, float power) { return SafePositivePow(base, power); }
float2 SafePositivePow_float(float2 base, float2 power) { return SafePositivePow(base, power); }
float3 SafePositivePow_float(float3 base, float3 power) { return SafePositivePow(base, power); }
float4 SafePositivePow_float(float4 base, float4 power) { return SafePositivePow(base, power); }
float2 SafePositivePow_float(float2 base, float power) { return SafePositivePow(base, power); }
float3 SafePositivePow_float(float3 base, float power) { return SafePositivePow(base, power); }
float4 SafePositivePow_float(float4 base, float power) { return SafePositivePow(base, power); }

float SafePositivePow_half(float base, float power) { return SafePositivePow(base, power); }
float2 SafePositivePow_half(float2 base, float2 power) { return SafePositivePow(base, power); }
float3 SafePositivePow_half(float3 base, float3 power) { return SafePositivePow(base, power); }
float4 SafePositivePow_half(float4 base, float4 power) { return SafePositivePow(base, power); }
float2 SafePositivePow_half(float2 base, float power) { return SafePositivePow(base, power); }
float3 SafePositivePow_half(float3 base, float power) { return SafePositivePow(base, power); }
float4 SafePositivePow_half(float4 base, float power) { return SafePositivePow(base, power); }

float Min_float() { return FLT_MIN; }
float Max_float() { return FLT_MAX; }
float Min_half() { return HALF_MIN; }
float Max_half() { return HALF_MAX; }

float Min_float(float a, float b) { return min(a, b); }
float2 Min_float(float2 a, float2 b) { return min(a, b); }
float3 Min_float(float3 a, float3 b) { return min(a, b); }
float4 Min_float(float4 a, float4 b) { return min(a, b); }
float2 Min_float(float2 a, float b) { return min(a, float2(b, b)); }
float3 Min_float(float3 a, float b) { return min(a, float3(b, b, b)); }
float4 Min_float(float4 a, float b) { return min(a, float4(b, b, b, b)); }
float2 Min_float(float a, float2 b) { return min(float2(a, a), b); }
float3 Min_float(float a, float3 b) { return min(float3(a, a, a), b); }
float4 Min_float(float a, float4 b) { return min(float4(a, a, a, a), b); }
float Min_float(float a, float b, float c) { return min(min(a, b), c); }
float Min_float(float2 v) { return min(v.x, v.y); }
float Min_float(float3 v) { return min(min(v.x, v.y), v.z); }
float Min_float(float4 v) { return min(min(v.x, v.y), min(v.z, v.w)); }

float Min_half(float a, float b) { return min(a, b); }
float2 Min_half(float2 a, float2 b) { return min(a, b); }
float3 Min_half(float3 a, float3 b) { return min(a, b); }
float4 Min_half(float4 a, float4 b) { return min(a, b); }
float2 Min_half(float2 a, float b) { return min(a, float2(b, b)); }
float3 Min_half(float3 a, float b) { return min(a, float3(b, b, b)); }
float4 Min_half(float4 a, float b) { return min(a, float4(b, b, b, b)); }
float Min_half(float a, float b, float c) { return min(min(a, b), c); }
float Min_half(float3 v) { return min(min(v.x, v.y), v.z); }

float Max_float(float a, float b) { return max(a, b); }
float2 Max_float(float2 a, float2 b) { return max(a, b); }
float3 Max_float(float3 a, float3 b) { return max(a, b); }
float4 Max_float(float4 a, float4 b) { return max(a, b); }
float2 Max_float(float2 a, float b) { return max(a, float2(b, b)); }
float3 Max_float(float3 a, float b) { return max(a, float3(b, b, b)); }
float4 Max_float(float4 a, float b) { return max(a, float4(b, b, b, b)); }
float Max_float(float a, float b, float c) { return max(max(a, b), c); }
float Max_float(float3 v) { return max(max(v.x, v.y), v.z); }

float Max_half(float a, float b) { return max(a, b); }
float2 Max_half(float2 a, float2 b) { return max(a, b); }
float3 Max_half(float3 a, float3 b) { return max(a, b); }
float4 Max_half(float4 a, float4 b) { return max(a, b); }
float2 Max_half(float2 a, float b) { return max(a, float2(b, b)); }
float3 Max_half(float3 a, float b) { return max(a, float3(b, b, b)); }
float4 Max_half(float4 a, float b) { return max(a, float4(b, b, b, b)); }
float Max_half(float a, float b, float c) { return max(max(a, b), c); }
float Max_half(float3 v) { return max(max(v.x, v.y), v.z); }

// Standard DirectX / Unity cubemap face index (+X=0, -X=1, +Y=2, -Y=3, +Z=4, -Z=5)
uint CubeMapFaceID(float3 dir)
{
    uint faceID;
    if (abs(dir.z) >= abs(dir.x) && abs(dir.z) >= abs(dir.y))
        faceID = (dir.z < 0.0) ? 5u : 4u;
    else if (abs(dir.y) >= abs(dir.x))
        faceID = (dir.y < 0.0) ? 3u : 2u;
    else
        faceID = (dir.x < 0.0) ? 1u : 0u;
    return faceID;
}

float SafeDiv(float numer, float denom) { return (numer != denom) ? (numer / denom) : 1.0; }

float LerpWhiteTo(float b, float t)
{
    float oneMinusT = 1.0 - t;
    return oneMinusT + b * t;
}

float3 LerpWhiteTo(float3 b, float t)
{
    float oneMinusT = 1.0 - t;
    return float3(oneMinusT, oneMinusT, oneMinusT) + b * t;
}

float Max3(float a, float b, float c) { return max(max(a, b), c); }
float Min3(float a, float b, float c) { return min(min(a, b), c); }

float2 SafeNormalize(float2 inVec)
{
    float dp = max(FLT_MIN, dot(inVec, inVec));
    return inVec * rsqrt(dp);
}

float3 SafeNormalize(float3 inVec)
{
    float dp = max(FLT_MIN, dot(inVec, inVec));
    return inVec * rsqrt(dp);
}

float4 SafeNormalize(float4 inVec)
{
    float dp = max(FLT_MIN, dot(inVec, inVec));
    return inVec * rsqrt(dp);
}

float FastSign(float x) { return x >= 0.0 ? 1.0 : -1.0; }
float2 FastSign(float2 x) { return float2(FastSign(x.x), FastSign(x.y)); }
float3 FastSign(float3 x) { return float3(FastSign(x.x), FastSign(x.y), FastSign(x.z)); }

float FastACos(float x) { return acos(clamp(x, -1.0, 1.0)); }
float FastASin(float x) { return asin(clamp(x, -1.0, 1.0)); }
float FastATan(float x) { return atan(x); }

bool IsNaN(float x) { return (asuint(x) & 0x7FFFFFFFu) > 0x7F800000u; }
bool IsInf(float x) { return (asuint(x) & 0x7FFFFFFFu) == 0x7F800000u; }
bool AnyIsNaN(float2 v) { return IsNaN(v.x) || IsNaN(v.y); }
bool AnyIsNaN(float3 v) { return IsNaN(v.x) || IsNaN(v.y) || IsNaN(v.z); }
bool AnyIsNaN(float4 v) { return IsNaN(v.x) || IsNaN(v.y) || IsNaN(v.z) || IsNaN(v.w); }
bool AnyIsInf(float2 v) { return IsInf(v.x) || IsInf(v.y); }
bool AnyIsInf(float3 v) { return IsInf(v.x) || IsInf(v.y) || IsInf(v.z); }
bool AnyIsInf(float4 v) { return IsInf(v.x) || IsInf(v.y) || IsInf(v.z) || IsInf(v.w); }

float CopySign(float x, float s, bool ignoreNegZero = true)
{
    uint mask = 0x7FFFFFFFu;
    uint signBit = 0x80000000u;
    if (ignoreNegZero && s == 0.0)
        return abs(x);
    return asfloat((asuint(x) & mask) | (asuint(s) & signBit));
}
float2 CopySign(float2 x, float2 s, bool ignoreNegZero = true)
{
    return float2(CopySign(x.x, s.x, ignoreNegZero), CopySign(x.y, s.y, ignoreNegZero));
}
float3 CopySign(float3 x, float3 s, bool ignoreNegZero = true)
{
    return float3(CopySign(x.x, s.x, ignoreNegZero), CopySign(x.y, s.y, ignoreNegZero), CopySign(x.z, s.z, ignoreNegZero));
}
float4 CopySign(float4 x, float4 s, bool ignoreNegZero = true)
{
    return float4(CopySign(x.x, s.x, ignoreNegZero), CopySign(x.y, s.y, ignoreNegZero), CopySign(x.z, s.z, ignoreNegZero), CopySign(x.w, s.w, ignoreNegZero));
}

float Linear01Depth(float depth, float4 zBufferParam)
{
    return 1.0 / (zBufferParam.x * depth + zBufferParam.y);
}

float LinearEyeDepth(float depth, float4 zBufferParam)
{
    return 1.0 / (zBufferParam.z * depth + zBufferParam.w);
}

float LinearEyeDepth(float3 positionWS, float4x4 viewMatrix)
{
    float viewSpaceZ = mul(viewMatrix, float4(positionWS, 1.0)).z;
    return abs(viewSpaceZ);
}

float4 ComputeClipSpacePosition(float2 positionNDC, float deviceDepth)
{
    float4 positionCS = float4(positionNDC * 2.0 - 1.0, deviceDepth, 1.0);
    #if UNITY_UV_STARTS_AT_TOP
    positionCS.y = -positionCS.y;
    #endif
    return positionCS;
}

float4 ComputeClipSpacePosition(float3 positionNDC)
{
    return ComputeClipSpacePosition(positionNDC.xy, positionNDC.z);
}

float3 ComputeNormalizedDeviceCoordinatesWithZ(float3 position, float4x4 clipSpaceTransform)
{
    float4 positionCS = mul(clipSpaceTransform, float4(position, 1.0));
    float3 ndc = positionCS.xyz / positionCS.w;
    #if UNITY_UV_STARTS_AT_TOP
    ndc.y = -ndc.y;
    #endif
    ndc.xy = ndc.xy * 0.5 + 0.5;
    #if !UNITY_REVERSED_Z
    ndc.z = ndc.z * 0.5 + 0.5;
    #endif
    return ndc;
}

float2 ComputeNormalizedDeviceCoordinates(float3 position, float4x4 clipSpaceTransform)
{
    return ComputeNormalizedDeviceCoordinatesWithZ(position, clipSpaceTransform).xy;
}

float2 ComputeNormalizedDeviceCoordinates(float4 position, float4x4 clipSpaceTransform)
{
    return ComputeNormalizedDeviceCoordinatesWithZ(position.xyz, clipSpaceTransform).xy;
}

float2 ComputeNormalizedDeviceCoordinates(float2 positionCS, float4x4 clipSpaceTransform)
{
    return ComputeNormalizedDeviceCoordinatesWithZ(float3(positionCS, 0.0), clipSpaceTransform).xy;
}

float2 ComputeNormalizedDeviceCoordinates(float2 positionSS, float2 invScreenSize)
{
    return positionSS * invScreenSize;
}

float2 ComputeNormalizedDeviceCoordinates(float2 positionSS, float4 screenSize)
{
    return positionSS * screenSize.zw;
}

float2 ComputeNormalizedDeviceCoordinates(float2 positionCS)
{
    float2 ndc = positionCS;
    #if UNITY_UV_STARTS_AT_TOP
    ndc.y = -ndc.y;
    #endif
    return ndc * 0.5 + 0.5;
}

float2 ComputeNormalizedDeviceCoordinates(float4 positionCS)
{
    float2 ndc = positionCS.xy / max(abs(positionCS.w), FLT_EPS) * (positionCS.w < 0.0 ? -1.0 : 1.0);
    #if UNITY_UV_STARTS_AT_TOP
    ndc.y = -ndc.y;
    #endif
    return ndc * 0.5 + 0.5;
}

// A homogeneous clip position already includes the projection's Y orientation.
// Only the screen-UV overload needs to map [0,1] and convert the platform origin.
float3 ComputeWorldSpacePosition(float4 positionCS, float4x4 invViewProjMatrix)
{
    float4 world = mul(invViewProjMatrix, positionCS);
    return world.xyz / world.w;
}

float3 ComputeWorldSpacePosition(float2 positionNDC, float deviceDepth, float4x4 invViewProjMatrix)
{
    return ComputeWorldSpacePosition(ComputeClipSpacePosition(positionNDC, deviceDepth), invViewProjMatrix);
}

float3 ComputeWorldSpacePosition(float2 positionNDC, float4x4 invViewProjMatrix)
{
    return ComputeWorldSpacePosition(positionNDC, UNITY_NEAR_CLIP_VALUE, invViewProjMatrix);
}

// Procedural fullscreen triangle covering clip space [-1, 1] x [-1, 1] with 3 vertices (SV_VertexID 0, 1, 2).
float4 GetFullScreenTriangleVertexPosition(uint vertexID, float z)
{
    float2 uv = float2((vertexID << 1) & 2, vertexID & 2);
    float4 pos = float4(uv * 2.0 - 1.0, z, 1.0);
    return pos;
}

float4 GetFullScreenTriangleVertexPosition(uint vertexID)
{
    return GetFullScreenTriangleVertexPosition(vertexID, UNITY_NEAR_CLIP_VALUE);
}

float2 GetFullScreenTriangleTexCoord(uint vertexID)
{
    float2 uv = float2((vertexID << 1) & 2, vertexID & 2);
    #if UNITY_UV_STARTS_AT_TOP
    uv.y = 1.0 - uv.y;
    #endif
    return uv;
}

// Procedural unit quad covering [0, 1] x [0, 1] with 4 vertices (SV_VertexID 0..3).
float4 GetQuadVertexPosition(uint vertexID, float z)
{
    float x = (vertexID == 2u || vertexID == 3u) ? 1.0 : 0.0;
    float y = (vertexID == 1u || vertexID == 2u) ? 1.0 : 0.0;
    return float4(x, y, z, 1.0);
}

float4 GetQuadVertexPosition(uint vertexID)
{
    return GetQuadVertexPosition(vertexID, UNITY_NEAR_CLIP_VALUE);
}

float2 GetQuadTexCoord(uint vertexID)
{
    float x = (vertexID == 2u || vertexID == 3u) ? 1.0 : 0.0;
    float y = (vertexID == 1u || vertexID == 2u) ? 1.0 : 0.0;
    return float2(x, y);
}

#include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Random.hlsl"
#include "Packages/com.unity.render-pipelines.core/ShaderLibrary/DynamicScaling.hlsl"

#endif
