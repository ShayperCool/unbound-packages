// Clean-room APV chunk upload unpacking helpers for Runtime/Lighting/ProbeVolume/ProbeVolumeUploadDataCommon.hlsl.
#ifndef UNBOUND_CORE_PROBEVOLUME_UPLOADDATACOMMON_HLSL_INCLUDED
#define UNBOUND_CORE_PROBEVOLUME_UPLOADDATACOMMON_HLSL_INCLUDED

#include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Common.hlsl"

#define APV_BRICK_PROBE_COUNT_PER_DIM 4u
#define APV_CHUNK_SIZE_IN_BRICKS      128u

float4 APVUnpackRGBA8(uint packed)
{
    return float4(
        (packed & 0xFFu) / 255.0,
        ((packed >> 8u) & 0xFFu) / 255.0,
        ((packed >> 16u) & 0xFFu) / 255.0,
        ((packed >> 24u) & 0xFFu) / 255.0
    );
}

float4 APVUnpackRGBA16F(uint loPair, uint hiPair)
{
    return float4(
        f16tof32(loPair & 0xFFFFu),
        f16tof32(loPair >> 16u),
        f16tof32(hiPair & 0xFFFFu),
        f16tof32(hiPair >> 16u)
    );
}

#endif
