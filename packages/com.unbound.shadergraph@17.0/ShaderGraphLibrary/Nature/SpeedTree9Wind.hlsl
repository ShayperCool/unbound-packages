#ifndef SPEEDTREE9_WIND_INCLUDED
#define SPEEDTREE9_WIND_INCLUDED

#include "Packages/com.unity.shadergraph/ShaderGraphLibrary/Nature/SpeedTreeCommon.hlsl"

// Clean-room Unbound SpeedTree 9 Games Wind displacement helpers.
// Consumes the standard SpeedTreeWind / SpeedTreeWindHistory constant buffers
// populated by SpeedTreeWindManager.

#ifndef UNBOUND_ST9_WIND_UNIFORMS_DEFINED
#define UNBOUND_ST9_WIND_UNIFORMS_DEFINED
CBUFFER_START(SpeedTreeWind)
#ifndef UNBOUND_ST_WIND_VECTOR_DEFINED
#define UNBOUND_ST_WIND_VECTOR_DEFINED
    float4 _ST_WindVector;
#endif
    float4 _ST_TreeExtents_SharedHeightStart;
    float4 _ST_BranchStretchLimits;
    float4 _ST_Shared_NoisePosTurbulence_Independence;
    float4 _ST_Shared_Bend_Oscillation_Turbulence_Flexibility;
    float4 _ST_Branch1_NoisePosTurbulence_Independence;
    float4 _ST_Branch1_Bend_Oscillation_Turbulence_Flexibility;
    float4 _ST_Branch2_NoisePosTurbulence_Independence;
    float4 _ST_Branch2_Bend_Oscillation_Turbulence_Flexibility;
    float4 _ST_Ripple_NoisePosTurbulence_Independence;
    float4 _ST_Ripple_Planar_Directional_Flexibility_Shimmer;
CBUFFER_END

CBUFFER_START(SpeedTreeWindHistory)
    float4 _ST_HistoryWindVector;
    float4 _ST_HistoryTreeExtents_SharedHeightStart;
    float4 _ST_HistoryBranchStretchLimits;
    float4 _ST_HistoryShared_NoisePosTurbulence_Independence;
    float4 _ST_HistoryShared_Bend_Oscillation_Turbulence_Flexibility;
    float4 _ST_HistoryBranch1_NoisePosTurbulence_Independence;
    float4 _ST_HistoryBranch1_Bend_Oscillation_Turbulence_Flexibility;
    float4 _ST_HistoryBranch2_NoisePosTurbulence_Independence;
    float4 _ST_HistoryBranch2_Bend_Oscillation_Turbulence_Flexibility;
    float4 _ST_HistoryRipple_NoisePosTurbulence_Independence;
    float4 _ST_HistoryRipple_Planar_Directional_Flexibility_Shimmer;
CBUFFER_END

// Legacy fallback properties for callers of SpeedTree9Wind_float.
CBUFFER_START(SpeedTree9Wind)
    float4 _ST_WindDirection;
    float4 _ST_WindStrength;
    float4 _ST_WindTime;
    float4 _ST_WindSharedParams;
CBUFFER_END
#endif

// Standard 2D trigonometric hash (Morgan McGuire, Shadertoy 4dS3Wd / Graphics Codex).
float ST9_Hash21(float2 p)
{
    return frac(1e4 * sin(17.0 * p.x + p.y * 0.1) * (0.1 + abs(sin(p.y * 13.0 + p.x))));
}

// Smooth 2D value noise in [-0.5, 0.5] with cubic Hermite interpolation on the unit lattice.
float ST9_ValueNoise2D(float2 p)
{
    float2 i = floor(p);
    float2 f = frac(p);
    float2 u = f * f * (3.0 - 2.0 * f);
    float a = ST9_Hash21(i);
    float b = ST9_Hash21(i + float2(1.0, 0.0));
    float c = ST9_Hash21(i + float2(0.0, 1.0));
    float d = ST9_Hash21(i + float2(1.0, 1.0));
    return lerp(lerp(a, b, u.x), lerp(c, d, u.x), u.y) - 0.5;
}

float3 ST9_EvalGamesWind(
    float3 positionOS,
    float4 uv0,
    float4 uv1,
    float4 uv2,
    float4 uv3,
    float4 windVec,
    float4 treeExtentsHeight,
    float4 branchStretch,
    float4 sharedNoiseInd,
    float4 sharedParams,
    float4 branch1NoiseInd,
    float4 branch1Params,
    float4 branch2NoiseInd,
    float4 branch2Params,
    float4 rippleNoiseInd,
    float4 rippleParams)
{
    float windDirLen = length(windVec.xyz);
    if (windDirLen < 1e-5)
        return positionOS;

    float3 localWind = TransformWindVectorFromWorldToLocalSpace(windVec.xyz);
    float localWindLen = length(localWind);
    if (localWindLen < 1e-5)
        return positionOS;
    localWind /= localWindLen;

    float3 perpDir = cross(localWind, float3(0.0, 1.0, 0.0));
    float perpLen = length(perpDir);
    perpDir = (perpLen > 1e-5) ? (perpDir / perpLen) : float3(0.0, 0.0, 1.0);

    float3 worldOrigin = float3(UNITY_MATRIX_M[0].w, UNITY_MATRIX_M[1].w, UNITY_MATRIX_M[2].w);
    float3 pos = positionOS;

#if defined(_WIND_RIPPLE)
    float rippleWeight = saturate(uv1.w);
    if (rippleWeight > 1e-4 && (abs(rippleParams.x) + abs(rippleParams.y)) > 1e-5)
    {
        float2 ripCoord = rippleNoiseInd.xz * 4.0 + (worldOrigin.xz + positionOS.xz) * max(rippleNoiseInd.w * 0.25, 0.05);
        float nRip = ST9_ValueNoise2D(ripCoord);
        float nRipPerp = ST9_ValueNoise2D(ripCoord + float2(13.7, 29.3));
        float3 ripDisp = (localWind * (rippleParams.y * nRip) + perpDir * (rippleParams.x * nRipPerp)) * rippleWeight;
        pos += ripDisp;
    }
#endif

#if defined(_WIND_BRANCH2)
    float b2Weight = saturate(uv2.x);
    if (b2Weight > 1e-4 && (abs(branch2Params.x) + abs(branch2Params.y)) > 1e-5)
    {
        float2 b2Coord = branch2NoiseInd.xz * 2.0 + (worldOrigin.xz + uv2.yz * treeExtentsHeight.xz) * (branch2NoiseInd.w * 0.05);
        float nB2Along = ST9_ValueNoise2D(b2Coord);
        float nB2Perp = ST9_ValueNoise2D(b2Coord + float2(23.1, 11.9));
        float3 b2Disp = (localWind * (branch2Params.x + branch2Params.y * nB2Along)
            + perpDir * (branch2Params.y * branch2Params.z * nB2Perp)) * b2Weight;
        if (branchStretch.y > 1e-4)
        {
            float dLen = length(b2Disp);
            if (dLen > branchStretch.y) b2Disp *= (branchStretch.y / dLen);
        }
        pos += b2Disp;
    }
#endif

#if defined(_WIND_BRANCH1)
    float b1Weight = saturate(uv0.z);
    if (b1Weight > 1e-4 && (abs(branch1Params.x) + abs(branch1Params.y)) > 1e-5)
    {
        float2 b1Coord = branch1NoiseInd.xz * 2.0 + (worldOrigin.xz + float2(uv0.w, uv1.z) * treeExtentsHeight.xz) * (branch1NoiseInd.w * 0.05);
        float nB1Along = ST9_ValueNoise2D(b1Coord);
        float nB1Perp = ST9_ValueNoise2D(b1Coord + float2(7.3, 41.1));
        float3 b1Disp = (localWind * (branch1Params.x + branch1Params.y * nB1Along)
            + perpDir * (branch1Params.y * branch1Params.z * nB1Perp)) * b1Weight;
        if (branchStretch.x > 1e-4)
        {
            float dLen = length(b1Disp);
            if (dLen > branchStretch.x) b1Disp *= (branchStretch.x / dLen);
        }
        pos += b1Disp;
    }
#endif

#if defined(_WIND_SHARED)
    if ((abs(sharedParams.x) + abs(sharedParams.y)) > 1e-5 && treeExtentsHeight.y > 1e-4)
    {
        float treeHeight = treeExtentsHeight.y;
        float startH = treeExtentsHeight.w;
        float h = max(0.0, positionOS.y / treeHeight - startH);
        float hWeight = h * h;

        float2 noisePos = sharedNoiseInd.xz + worldOrigin.xz * branchStretch.z;
        float nAlong = ST9_ValueNoise2D(noisePos * 20.0);
        float nPerp = ST9_ValueNoise2D(noisePos.yx * 10.0);

        float along = sharedParams.x * (0.5 - nAlong - nPerp) + sharedParams.y * nAlong;
        float across = sharedParams.y * sharedParams.z * nPerp;
        float3 disp = (localWind * along + perpDir * across) * hWeight;

        float origLen = length(pos);
        float newLen = length(pos + disp);
        if (origLen > 1e-4 && newLen > 1e-5)
            pos = (pos + disp) * (origLen / newLen);
        else
            pos += disp;
    }
#endif

    return pos;
}

void SpeedTree9ComputeWind_float(
    float3 positionOS,
    float4 uv0,
    float4 uv1,
    float4 uv2,
    float4 uv3,
    out float3 outPositionOS,
    out float3 outMotionVector)
{
    float3 posNow = ST9_EvalGamesWind(
        positionOS, uv0, uv1, uv2, uv3,
        _ST_WindVector,
        _ST_TreeExtents_SharedHeightStart,
        _ST_BranchStretchLimits,
        _ST_Shared_NoisePosTurbulence_Independence,
        _ST_Shared_Bend_Oscillation_Turbulence_Flexibility,
        _ST_Branch1_NoisePosTurbulence_Independence,
        _ST_Branch1_Bend_Oscillation_Turbulence_Flexibility,
        _ST_Branch2_NoisePosTurbulence_Independence,
        _ST_Branch2_Bend_Oscillation_Turbulence_Flexibility,
        _ST_Ripple_NoisePosTurbulence_Independence,
        _ST_Ripple_Planar_Directional_Flexibility_Shimmer);

    float3 posPrev = ST9_EvalGamesWind(
        positionOS, uv0, uv1, uv2, uv3,
        _ST_HistoryWindVector,
        _ST_HistoryTreeExtents_SharedHeightStart,
        _ST_HistoryBranchStretchLimits,
        _ST_HistoryShared_NoisePosTurbulence_Independence,
        _ST_HistoryShared_Bend_Oscillation_Turbulence_Flexibility,
        _ST_HistoryBranch1_NoisePosTurbulence_Independence,
        _ST_HistoryBranch1_Bend_Oscillation_Turbulence_Flexibility,
        _ST_HistoryBranch2_NoisePosTurbulence_Independence,
        _ST_HistoryBranch2_Bend_Oscillation_Turbulence_Flexibility,
        _ST_HistoryRipple_NoisePosTurbulence_Independence,
        _ST_HistoryRipple_Planar_Directional_Flexibility_Shimmer);

    outPositionOS = posNow;
    outMotionVector = posNow - posPrev;
}

void SpeedTree9ComputeWind_half(
    half3 positionOS,
    half4 uv0,
    half4 uv1,
    half4 uv2,
    half4 uv3,
    out half3 outPositionOS,
    out half3 outMotionVector)
{
    float3 p, mv;
    SpeedTree9ComputeWind_float((float3)positionOS, (float4)uv0, (float4)uv1, (float4)uv2, (float4)uv3, p, mv);
    outPositionOS = (half3)p;
    outMotionVector = (half3)mv;
}

void SpeedTree9Wind_float(
    float3 positionOS,
    float3 normalOS,
    float3 tangentOS,
    float4 windData0,
    float4 windData1,
    out float3 outPositionOS,
    out float3 outNormalOS,
    out float3 outTangentOS)
{
    float3 localWind = TransformWindVectorFromWorldToLocalSpace(_ST_WindDirection.xyz);
    float phase = sin(_ST_WindTime.x + windData0.x * 6.2831853f);
    float weight = saturate(windData0.y) * _ST_WindStrength.x;
    outPositionOS = positionOS + localWind * (phase * weight);
    outNormalOS = normalOS;
    outTangentOS = tangentOS;
}

void SpeedTree9Wind_half(
    half3 positionOS,
    half3 normalOS,
    half3 tangentOS,
    half4 windData0,
    half4 windData1,
    out half3 outPositionOS,
    out half3 outNormalOS,
    out half3 outTangentOS)
{
    float3 p, n, t;
    SpeedTree9Wind_float((float3)positionOS, (float3)normalOS, (float3)tangentOS, (float4)windData0, (float4)windData1, p, n, t);
    outPositionOS = (half3)p;
    outNormalOS = (half3)n;
    outTangentOS = (half3)t;
}

#endif // SPEEDTREE9_WIND_INCLUDED
