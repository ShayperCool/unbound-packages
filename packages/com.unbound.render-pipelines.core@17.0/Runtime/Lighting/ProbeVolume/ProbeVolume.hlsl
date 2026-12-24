// Clean-room Adaptive Probe Volumes (APV) runtime evaluation shader library.
// Follows SPEC_V8_3D.md Section 2.1.3 - 2.1.5.
#ifndef UNBOUND_CORE_RUNTIME_LIGHTING_PROBEVOLUME_PROBEVOLUME_HLSL_INCLUDED
#define UNBOUND_CORE_RUNTIME_LIGHTING_PROBEVOLUME_PROBEVOLUME_HLSL_INCLUDED

#include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Common.hlsl"
#include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Random.hlsl"
#include "Packages/com.unity.render-pipelines.core/ShaderLibrary/SphericalHarmonics.hlsl"
#include "Packages/com.unity.render-pipelines.core/ShaderLibrary/AmbientProbe.hlsl"
#include "Packages/com.unity.render-pipelines.core/Runtime/Lighting/ProbeVolume/ShaderVariablesProbeVolumes.cs.hlsl"
#include "Packages/com.unity.render-pipelines.core/Runtime/Lighting/ProbeVolume/DecodeSH.hlsl"

#define APV_INDEX_CHUNK_SIZE 243u
#define APV_INVALID_INDEX    0xFFFFFFFFu

StructuredBuffer<int>    _APVResIndex;
StructuredBuffer<uint3>  _APVResCellIndices;

TEXTURE3D(_APVResL0_L1Rx);
TEXTURE3D(_APVResL1G_L1Ry);
TEXTURE3D(_APVResL1B_L1Rz);
TEXTURE3D(_APVResValidity);

#if defined(PROBE_VOLUMES_L2)
TEXTURE3D(_APVResL2_0);
TEXTURE3D(_APVResL2_1);
TEXTURE3D(_APVResL2_2);
TEXTURE3D(_APVResL2_3);
#endif

TEXTURE3D(_APVProbeOcclusion);
TEXTURE3D(_SkyOcclusionTexL0L1);
TEXTURE3D(_SkyShadingDirectionIndicesTex);

StructuredBuffer<float3> _SkyPrecomputedDirections;
StructuredBuffer<uint>   _AntiLeakData;

SAMPLER(sampler_APVResL0_L1Rx);

struct APVSample
{
    float3 L0;
    float3 L1_R;
    float3 L1_G;
    float3 L1_B;
#if defined(PROBE_VOLUMES_L2)
    float4 L2_R;
    float4 L2_G;
    float4 L2_B;
    float3 L2_C;
#endif
    float4 probeOcclusion;
    float4 skyOcclusionL0L1;
    float  skyShadingDirectionIndex;
    int    status; // 0 = valid, 1 = out of bounds / fallback
};

#define APV_SAMPLE_STATUS_ENCODED 0
#define APV_SAMPLE_STATUS_DECODED 1
#define APV_SAMPLE_STATUS_INVALID 2

uint _APVPow3Uint(uint e)
{
    if (e == 0u) return 1u;
    if (e == 1u) return 3u;
    if (e == 2u) return 9u;
    if (e == 3u) return 27u;
    if (e == 4u) return 81u;
    return 243u;
}

float3 AddNoiseToSamplingPosition(float3 posWS, float2 positionSS, float3 viewDir)
{
    // Direct consumers without space transforms have no camera basis.
    // The position is unchanged even with an active probe-volume keyword.
#if defined(UNBOUND_CORE_SPACE_TRANSFORMS_INCLUDED)
    if (_APVSamplingNoise <= 0.0)
        return posWS;

    // The 17.0 position sweep recovers one positive displacement along
    // the view and two signed offsets from the same noise value. The
    // coefficients are independent of the distance between probes.
    float noise = InterleavedGradientNoise(positionSS, (int)_APVFrameIndex);
    float2 offset = frac(noise * float2(1000.0, 100.0)) - 0.5;
    // Project the lateral offset along the camera right and up vectors.
    float3 lateral = mul((float3x3)GetViewToWorldMatrix(), float3(offset, 0.0));
    return posWS + (viewDir + lateral) * (noise * _APVSamplingNoise);
#else
    return posWS;
#endif
}

bool _APVResolveBrickPoolUVW(float3 biasedPosWS, out float3 poolIdx, out float3 brickOffset, out float3 uvw)
{
    poolIdx = float3(0.0, 0.0, 0.0);
    brickOffset = float3(0.0, 0.0, 0.0);
    uvw = float3(0.0, 0.0, 0.0);

    if (_APVIndirectionEntryDim <= 0.0 || _APVMinBrickSize <= 0.0 || _APVPoolDim.x <= 0.0)
        return false;

    float3 entryPosF = floor(biasedPosWS * _APVRcpIndirectionEntryDim);
    if (any(entryPosF < _APVMinLoadedCellInEntries) || any(entryPosF > _APVMaxLoadedCellInEntries))
        return false;

    int3 entryRelSigned = int3(entryPosF - _APVMinEntryPos);
    if (any(entryRelSigned < 0))
        return false;

    uint3 entryRel = uint3(entryRelSigned);
    uint flatEntryIdx = entryRel.x + entryRel.y * _APVEntryCountX + entryRel.z * _APVEntryCountXY;
    uint3 metaData = _APVResCellIndices[flatEntryIdx];
    if (metaData.x == APV_INVALID_INDEX)
        return false;

    uint firstChunkIndex = metaData.x & 0x1FFFFFFFu;
    uint minSubdiv = (metaData.x >> 29u) & 0x7u;
    uint3 minLocalIdx = uint3(
        metaData.y & 0x3FFu,
        (metaData.y >> 10u) & 0x3FFu,
        (metaData.y >> 20u) & 0x3FFu
    );
    uint3 sizeOfValid = uint3(
        metaData.z & 0x3FFu,
        (metaData.z >> 10u) & 0x3FFu,
        (metaData.z >> 20u) & 0x3FFu
    );

    if (any(sizeOfValid == 0u))
        return false;

    uint stepI = _APVPow3Uint(minSubdiv);
    float3 posInEntryMinBricks = (biasedPosWS - entryPosF * _APVIndirectionEntryDim) / _APVMinBrickSize;
    int3 localIdxSigned = int3(floor(posInEntryMinBricks / (float)stepI)) - int3(minLocalIdx);
    if (any(localIdxSigned < 0) || any(uint3(localIdxSigned) >= sizeOfValid))
        return false;

    uint3 localBrickIdx = uint3(localIdxSigned);
    uint flattenedLocationInCell = localBrickIdx.x * sizeOfValid.y
                                 + localBrickIdx.y
                                 + localBrickIdx.z * (sizeOfValid.x * sizeOfValid.y);
    uint locationInPhysicalBuffer = firstChunkIndex * APV_INDEX_CHUNK_SIZE + flattenedLocationInCell;
    uint packedPoolIdx = (uint)_APVResIndex[locationInPhysicalBuffer];
    if (packedPoolIdx == APV_INVALID_INDEX)
        return false;

    uint subdiv = (packedPoolIdx >> 28u) & 0xFu;
    uint flatTexel = packedPoolIdx & 0x0FFFFFFFu;
    uint poolX = max((uint)_APVPoolDim.x, 1u);
    uint poolXY = max((uint)(_APVPoolDim.x * _APVPoolDim.y), 1u);
    uint pz = flatTexel / poolXY;
    uint rem = flatTexel - pz * poolXY;
    uint py = rem / poolX;
    uint px = rem - py * poolX;

    poolIdx = float3((float)px, (float)py, (float)pz);
    float brickSizeWS = (float)_APVPow3Uint(subdiv) * _APVMinBrickSize;
    brickOffset = frac(biasedPosWS / brickSizeWS);
    uvw = (poolIdx + 0.5 + 3.0 * brickOffset) * _APVRcpPoolDim;
    return true;
}

uint _APVExtractValidityMask(int3 validCoord, uint renderingLayer)
{
    float rawValidity = LOAD_TEXTURE3D(_APVResValidity, validCoord).r;
    if (_APVLayerCount <= 1.5)
    {
        return (uint)round(saturate(rawValidity) * 255.0);
    }

    uint packedMask = asuint(rawValidity);
    uint mask = 0u;
    // Combine all active layers matching renderingLayer
    if ((renderingLayer & _ProbeVolumeLayerMask.x) != 0u) mask |= (packedMask & 0xFFu);
    if ((renderingLayer & _ProbeVolumeLayerMask.y) != 0u) mask |= ((packedMask >> 8u) & 0xFFu);
    if ((renderingLayer & _ProbeVolumeLayerMask.z) != 0u) mask |= ((packedMask >> 16u) & 0xFFu);
    if ((renderingLayer & _ProbeVolumeLayerMask.w) != 0u) mask |= ((packedMask >> 24u) & 0xFFu);
    return mask;
}

float3 _APVWarpUVWForValidity(int3 validCoord, float3 cellFrac, uint validityMask, float3 fallbackUVW)
{
    float fx0 = 1.0 - cellFrac.x, fx1 = cellFrac.x;
    float fy0 = 1.0 - cellFrac.y, fy1 = cellFrac.y;
    float fz0 = 1.0 - cellFrac.z, fz1 = cellFrac.z;

    float w000 = fx0 * fy0 * fz0 * (float)((validityMask >> 0u) & 1u);
    float w100 = fx1 * fy0 * fz0 * (float)((validityMask >> 1u) & 1u);
    float w010 = fx0 * fy1 * fz0 * (float)((validityMask >> 2u) & 1u);
    float w110 = fx1 * fy1 * fz0 * (float)((validityMask >> 3u) & 1u);
    float w001 = fx0 * fy0 * fz1 * (float)((validityMask >> 4u) & 1u);
    float w101 = fx1 * fy0 * fz1 * (float)((validityMask >> 5u) & 1u);
    float w011 = fx0 * fy1 * fz1 * (float)((validityMask >> 6u) & 1u);
    float w111 = fx1 * fy1 * fz1 * (float)((validityMask >> 7u) & 1u);

    float sumW = w000 + w100 + w010 + w110 + w001 + w101 + w011 + w111;
    if (sumW <= 1e-5)
        return fallbackUVW;

    float invSum = rcp(sumW);
    float3 warpedFrac = float3(
        (w100 + w110 + w101 + w111) * invSum,
        (w010 + w110 + w011 + w111) * invSum,
        (w001 + w101 + w011 + w111) * invSum
    );
    return (float3(validCoord) + 0.5 + warpedFrac) * _APVRcpPoolDim;
}

void _APVSampleRawAtUVW(float3 uvw, out float4 L0_L1Rx, out float4 L1G_L1Ry, out float4 L1B_L1Rz,
#if defined(PROBE_VOLUMES_L2)
    out float4 L2_0, out float4 L2_1, out float4 L2_2, out float4 L2_3,
#endif
    out float4 probeOcc, out float4 skyOcc)
{
    L0_L1Rx  = SAMPLE_TEXTURE3D_LOD(_APVResL0_L1Rx, sampler_APVResL0_L1Rx, uvw, 0.0);
    L1G_L1Ry = SAMPLE_TEXTURE3D_LOD(_APVResL1G_L1Ry, sampler_APVResL0_L1Rx, uvw, 0.0);
    L1B_L1Rz = SAMPLE_TEXTURE3D_LOD(_APVResL1B_L1Rz, sampler_APVResL0_L1Rx, uvw, 0.0);
#if defined(PROBE_VOLUMES_L2)
    L2_0     = SAMPLE_TEXTURE3D_LOD(_APVResL2_0, sampler_APVResL0_L1Rx, uvw, 0.0);
    L2_1     = SAMPLE_TEXTURE3D_LOD(_APVResL2_1, sampler_APVResL0_L1Rx, uvw, 0.0);
    L2_2     = SAMPLE_TEXTURE3D_LOD(_APVResL2_2, sampler_APVResL0_L1Rx, uvw, 0.0);
    L2_3     = SAMPLE_TEXTURE3D_LOD(_APVResL2_3, sampler_APVResL0_L1Rx, uvw, 0.0);
#endif
    probeOcc = SAMPLE_TEXTURE3D_LOD(_APVProbeOcclusion, sampler_APVResL0_L1Rx, uvw, 0.0);
    skyOcc   = (_APVSkyOcclusionWeight > 0.0)
             ? SAMPLE_TEXTURE3D_LOD(_SkyOcclusionTexL0L1, sampler_APVResL0_L1Rx, uvw, 0.0)
             : float4(0.0, 0.0, 0.0, 0.0);
}

APVSample SampleAPV(float3 posWS, float3 normalWS, float3 viewDir, float2 positionSS, uint renderingLayer)
{
    APVSample res;
    ZERO_INITIALIZE(APVSample, res);
    res.probeOcclusion = float4(1.0, 1.0, 1.0, 1.0);
    res.status = APV_SAMPLE_STATUS_INVALID;

    float3 relPosWS = posWS - _APVWorldOffset;
    relPosWS = AddNoiseToSamplingPosition(relPosWS, positionSS, viewDir);
    float3 biasedPosWS = relPosWS + normalWS * _APVNormalBias + viewDir * _APVViewBias;

    float3 poolIdx, brickOffset, uvw;
    if (!_APVResolveBrickPoolUVW(biasedPosWS, poolIdx, brickOffset, uvw))
        return res;

    float3 sampleUVW = uvw;
    bool useQualityMultiTap = false;
    int3 validCoord = int3(0, 0, 0);
    float3 cellFrac = float3(0.0, 0.0, 0.0);
    uint validityMask = 0xFFu;

    if (_APVLeakReductionMode != APV_LEAK_REDUCTION_MODE_NONE)
    {
        float3 localTexel = poolIdx + 3.0 * brickOffset;
        int3 cellOffset = min(int3(floor(3.0 * brickOffset)), int3(2, 2, 2));
        validCoord = int3(poolIdx) + cellOffset;
        cellFrac = saturate(localTexel - float3(validCoord));
        validityMask = _APVExtractValidityMask(validCoord, renderingLayer);

        if (validityMask != 0xFFu && validityMask != 0u)
        {
            if (_APVLeakReductionMode == APV_LEAK_REDUCTION_MODE_QUALITY)
            {
                useQualityMultiTap = true;
            }
            else
            {
                sampleUVW = _APVWarpUVWForValidity(validCoord, cellFrac, validityMask, uvw);
            }
        }
    }

    float4 L0_L1Rx, L1G_L1Ry, L1B_L1Rz, probeOcc, skyOcc;
#if defined(PROBE_VOLUMES_L2)
    float4 L2_0, L2_1, L2_2, L2_3;
#endif

    if (useQualityMultiTap)
    {
        // Quality leak reduction: exact weighted combination of valid probe corners using _AntiLeakData mask
        uint antiLeakEntry = _AntiLeakData[validityMask & 0xFFu];
        uint activeMask = (antiLeakEntry != 0u) ? (antiLeakEntry & 0xFFu) : validityMask;

        L0_L1Rx = 0.0; L1G_L1Ry = 0.0; L1B_L1Rz = 0.0; probeOcc = 0.0; skyOcc = 0.0;
#if defined(PROBE_VOLUMES_L2)
        L2_0 = 0.0; L2_1 = 0.0; L2_2 = 0.0; L2_3 = 0.0;
#endif
        float totalW = 0.0;

        UNITY_UNROLL
        for (uint c = 0u; c < 8u; c++)
        {
            if (((activeMask >> c) & 1u) != 0u)
            {
                uint cx = c & 1u;
                uint cy = (c >> 1u) & 1u;
                uint cz = (c >> 2u) & 1u;
                float w = (cx != 0u ? cellFrac.x : (1.0 - cellFrac.x))
                        * (cy != 0u ? cellFrac.y : (1.0 - cellFrac.y))
                        * (cz != 0u ? cellFrac.z : (1.0 - cellFrac.z));
                w = max(w, 1e-4);
                float3 tapUVW = (float3(validCoord + int3(cx, cy, cz)) + 0.5) * _APVRcpPoolDim;

                float4 tL0, tL1G, tL1B, tOcc, tSky;
#if defined(PROBE_VOLUMES_L2)
                float4 tL2_0, tL2_1, tL2_2, tL2_3;
                _APVSampleRawAtUVW(tapUVW, tL0, tL1G, tL1B, tL2_0, tL2_1, tL2_2, tL2_3, tOcc, tSky);
                L2_0 += tL2_0 * w; L2_1 += tL2_1 * w; L2_2 += tL2_2 * w; L2_3 += tL2_3 * w;
#else
                _APVSampleRawAtUVW(tapUVW, tL0, tL1G, tL1B, tOcc, tSky);
#endif
                L0_L1Rx  += tL0  * w;
                L1G_L1Ry += tL1G * w;
                L1B_L1Rz += tL1B * w;
                probeOcc += tOcc * w;
                skyOcc   += tSky * w;
                totalW   += w;
            }
        }

        if (totalW > 1e-5)
        {
            float invTotal = rcp(totalW);
            L0_L1Rx *= invTotal; L1G_L1Ry *= invTotal; L1B_L1Rz *= invTotal;
            probeOcc *= invTotal; skyOcc *= invTotal;
#if defined(PROBE_VOLUMES_L2)
            L2_0 *= invTotal; L2_1 *= invTotal; L2_2 *= invTotal; L2_3 *= invTotal;
#endif
        }
        else
        {
#if defined(PROBE_VOLUMES_L2)
            _APVSampleRawAtUVW(sampleUVW, L0_L1Rx, L1G_L1Ry, L1B_L1Rz, L2_0, L2_1, L2_2, L2_3, probeOcc, skyOcc);
#else
            _APVSampleRawAtUVW(sampleUVW, L0_L1Rx, L1G_L1Ry, L1B_L1Rz, probeOcc, skyOcc);
#endif
        }
    }
    else
    {
#if defined(PROBE_VOLUMES_L2)
        _APVSampleRawAtUVW(sampleUVW, L0_L1Rx, L1G_L1Ry, L1B_L1Rz, L2_0, L2_1, L2_2, L2_3, probeOcc, skyOcc);
#else
        _APVSampleRawAtUVW(sampleUVW, L0_L1Rx, L1G_L1Ry, L1B_L1Rz, probeOcc, skyOcc);
#endif
    }

    res.L0   = L0_L1Rx.rgb;
    res.L1_R = float3(L0_L1Rx.w, L1G_L1Ry.w, L1B_L1Rz.w);
    res.L1_G = L1G_L1Ry.rgb;
    res.L1_B = L1B_L1Rz.rgb;
#if defined(PROBE_VOLUMES_L2)
    res.L2_R = L2_0;
    res.L2_G = L2_1;
    res.L2_B = L2_2;
    res.L2_C = L2_3.rgb;
#endif
    res.probeOcclusion = probeOcc;
    res.skyOcclusionL0L1 = skyOcc;
    res.status = APV_SAMPLE_STATUS_ENCODED;
    return res;
}

void DecodeAPVSample(inout APVSample apvSample)
{
    if (apvSample.status != APV_SAMPLE_STATUS_ENCODED)
        return;

#if defined(PROBE_VOLUMES_L2)
    DecodeSH(apvSample.L0, apvSample.L1_R, apvSample.L1_G, apvSample.L1_B,
             apvSample.L2_R, apvSample.L2_G, apvSample.L2_B, apvSample.L2_C);
#else
    DecodeSH(apvSample.L0, apvSample.L1_R, apvSample.L1_G, apvSample.L1_B);
#endif
    apvSample.status = APV_SAMPLE_STATUS_DECODED;
}

float3 EvaluateSHFromAPVSample(APVSample apvSample, float3 normalWS)
{
    if (apvSample.status == APV_SAMPLE_STATUS_INVALID)
        return EvaluateAmbientProbe(normalWS);

    DecodeAPVSample(apvSample);

    float3 result = apvSample.L0 + SHEvalLinearL1(normalWS, apvSample.L1_R, apvSample.L1_G, apvSample.L1_B);
#if defined(PROBE_VOLUMES_L2)
    result += SHEvalLinearL2(normalWS, apvSample.L2_R, apvSample.L2_G, apvSample.L2_B, float4(apvSample.L2_C, 0.0));
#endif

    if (_APVSkyOcclusionWeight > 0.0)
    {
        float skyOcc = saturate(apvSample.skyOcclusionL0L1.w + dot(apvSample.skyOcclusionL0L1.xyz, normalWS));
        result += skyOcc * EvaluateAmbientProbe(normalWS) * _APVSkyOcclusionWeight;
    }

    return max(result * _APVWeight, float3(0.0, 0.0, 0.0));
}

// Primary APV evaluation entry points (matching URP 17 & Core RP 17 overloads)
void EvaluateAdaptiveProbeVolume(
    in float3 posWS, in float3 normalWS, in float3 backNormalWS,
    in float3 viewDir, in float2 positionSS, in uint renderingLayer,
    out float3 bakeDiffuseLighting, out float4 probeOcclusion)
{
    APVSample s = SampleAPV(posWS, normalWS, viewDir, positionSS, renderingLayer);
    if (s.status == APV_SAMPLE_STATUS_INVALID)
    {
        bakeDiffuseLighting = EvaluateAmbientProbe(normalWS);
        probeOcclusion = float4(1.0, 1.0, 1.0, 1.0);
        return;
    }
    bakeDiffuseLighting = EvaluateSHFromAPVSample(s, normalWS);
    probeOcclusion = s.probeOcclusion;
}

void EvaluateAdaptiveProbeVolume(
    in float3 posWS, in float3 normalWS, in float3 backNormalWS,
    in float3 viewDir, in float2 positionSS,
    out float3 bakeDiffuseLighting, out float4 probeOcclusion)
{
    EvaluateAdaptiveProbeVolume(posWS, normalWS, backNormalWS, viewDir, positionSS, 0xFFFFFFFFu, bakeDiffuseLighting, probeOcclusion);
}

void EvaluateAdaptiveProbeVolume(
    in float3 posWS, in float3 normalWS, in float3 backNormalWS,
    in float3 viewDir, in float2 positionSS,
    out float3 bakeDiffuseLighting)
{
    float4 unusedOcc;
    EvaluateAdaptiveProbeVolume(posWS, normalWS, backNormalWS, viewDir, positionSS, 0xFFFFFFFFu, bakeDiffuseLighting, unusedOcc);
}

void EvaluateAdaptiveProbeVolume(
    in float3 posWS, in float3 normalWS, in float3 viewDir,
    in float2 positionSS, in uint renderingLayer,
    out float3 bakeDiffuseLighting, out float4 probeOcclusion)
{
    EvaluateAdaptiveProbeVolume(posWS, normalWS, -normalWS, viewDir, positionSS, renderingLayer, bakeDiffuseLighting, probeOcclusion);
}

void EvaluateAdaptiveProbeVolume(
    in float3 posWS, in float3 normalWS, in float3 viewDir,
    in float2 positionSS,
    out float3 bakeDiffuseLighting)
{
    float4 unusedOcc;
    EvaluateAdaptiveProbeVolume(posWS, normalWS, -normalWS, viewDir, positionSS, 0xFFFFFFFFu, bakeDiffuseLighting, unusedOcc);
}

void EvaluateAdaptiveProbeVolume(
    in float3 posWS, in float2 positionSS,
    out float3 bakeDiffuseLighting)
{
    float4 unusedOcc;
    EvaluateAdaptiveProbeVolume(posWS, float3(0.0, 1.0, 0.0), float3(0.0, -1.0, 0.0), float3(0.0, 0.0, 1.0), positionSS, 0xFFFFFFFFu, bakeDiffuseLighting, unusedOcc);
}

#endif
