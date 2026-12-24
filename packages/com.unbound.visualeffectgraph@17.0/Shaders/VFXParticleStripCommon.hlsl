#ifndef UNBOUND_VFX_PARTICLE_STRIP_COMMON_HLSL
#define UNBOUND_VFX_PARTICLE_STRIP_COMMON_HLSL

#define STRIP_DATA_STRIDE 5u

struct StripData
{
    uint firstIndex;
    uint nextIndex;
    uint relativeIndexInStrip;
    uint stripIndex;
    uint aliveCount;
};

StripData GetStripDataFromStripIndex(uint stripIndex, uint particlePerStripCount, StructuredBuffer<uint> stripDataBuffer)
{
    StripData data;
    uint base = 1u + stripIndex * STRIP_DATA_STRIDE;
    data.stripIndex = stripIndex;
    data.firstIndex = stripDataBuffer[base + 0u];
    data.aliveCount = stripDataBuffer[base + 1u];
    data.nextIndex = (data.firstIndex + data.aliveCount) % max(particlePerStripCount, 1u);
    data.relativeIndexInStrip = 0u;
    return data;
}

StripData GetStripDataFromParticleIndex(uint particleIndex, uint particlePerStripCount, StructuredBuffer<uint> stripDataBuffer)
{
    uint pps = max(particlePerStripCount, 1u);
    uint stripIndex = particleIndex / pps;
    uint localIndex = particleIndex % pps;
    StripData data = GetStripDataFromStripIndex(stripIndex, pps, stripDataBuffer);
    data.relativeIndexInStrip = (localIndex + pps - data.firstIndex) % pps;
    return data;
}

uint GetParticleIndex(uint relativeIndex, StripData stripData, uint particlePerStripCount)
{
    uint pps = max(particlePerStripCount, 1u);
    return stripData.stripIndex * pps + ((stripData.firstIndex + relativeIndex) % pps);
}

uint GetRelativeIndex(uint particleIndex, StripData stripData, uint particlePerStripCount)
{
    uint pps = max(particlePerStripCount, 1u);
    uint localIndex = particleIndex % pps;
    return (localIndex + pps - stripData.firstIndex) % pps;
}

float3 VFXStripTangent(float3 prevPos, float3 curPos, float3 nextPos, bool hasPrev, bool hasNext)
{
    float3 d = hasNext && hasPrev ? (nextPos - prevPos) : (hasNext ? (nextPos - curPos) : (curPos - prevPos));
    float len = length(d);
    return len > 1e-6f ? (d / len) : float3(0.0f, 1.0f, 0.0f);
}

#endif // UNBOUND_VFX_PARTICLE_STRIP_COMMON_HLSL
