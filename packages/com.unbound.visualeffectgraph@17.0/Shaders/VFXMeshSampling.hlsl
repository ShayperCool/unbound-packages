#ifndef UNBOUND_VFX_MESH_SAMPLING_HLSL
#define UNBOUND_VFX_MESH_SAMPLING_HLSL

#define VERTEXATTRIBUTEFORMAT_FLOAT32 0u
#define VERTEXATTRIBUTEFORMAT_FLOAT16 1u
#define VERTEXATTRIBUTEFORMAT_UNORM8  2u
#define VERTEXATTRIBUTEFORMAT_SNORM8  3u
#define VERTEXATTRIBUTEFORMAT_UNORM16 4u
#define VERTEXATTRIBUTEFORMAT_SNORM16 5u
#define VERTEXATTRIBUTEFORMAT_UINT8   6u
#define VERTEXATTRIBUTEFORMAT_SINT8   7u
#define VERTEXATTRIBUTEFORMAT_UINT16  8u
#define VERTEXATTRIBUTEFORMAT_SINT16  9u
#define VERTEXATTRIBUTEFORMAT_UINT32  10u
#define VERTEXATTRIBUTEFORMAT_SINT32  11u

#define INDEXFORMAT_FORMAT16 0u
#define INDEXFORMAT_FORMAT32 1u

uint FetchBuffer(ByteAddressBuffer buf, uint byteOffset)
{
    return buf.Load(byteOffset & ~3u);
}

uint SampleMeshIndex(ByteAddressBuffer indexBuffer, uint index, uint indexFormat)
{
    if (indexFormat == INDEXFORMAT_FORMAT16)
    {
        uint byteOff = index * 2u;
        uint word = indexBuffer.Load(byteOff & ~3u);
        return (byteOff & 2u) != 0u ? (word >> 16u) : (word & 0xFFFFu);
    }
    return indexBuffer.Load(index * 4u);
}

float SampleMeshFloat(ByteAddressBuffer vertexBuffer, uint vertexIndex, uint stride, uint offset)
{
    return asfloat(vertexBuffer.Load(vertexIndex * stride + offset));
}

float2 SampleMeshFloat2(ByteAddressBuffer vertexBuffer, uint vertexIndex, uint stride, uint offset)
{
    return asfloat(vertexBuffer.Load2(vertexIndex * stride + offset));
}

float3 SampleMeshFloat3(ByteAddressBuffer vertexBuffer, uint vertexIndex, uint stride, uint offset)
{
    return asfloat(vertexBuffer.Load3(vertexIndex * stride + offset));
}

float4 SampleMeshFloat4(ByteAddressBuffer vertexBuffer, uint vertexIndex, uint stride, uint offset)
{
    return asfloat(vertexBuffer.Load4(vertexIndex * stride + offset));
}

float4 SampleMeshColor(ByteAddressBuffer vertexBuffer, uint vertexIndex, uint stride, uint offset, uint format)
{
    if (format == VERTEXATTRIBUTEFORMAT_UNORM8)
    {
        uint packed = vertexBuffer.Load(vertexIndex * stride + offset);
        return float4(
            (packed & 0xFFu) / 255.0f,
            ((packed >> 8u) & 0xFFu) / 255.0f,
            ((packed >> 16u) & 0xFFu) / 255.0f,
            ((packed >> 24u) & 0xFFu) / 255.0f);
    }
    return SampleMeshFloat4(vertexBuffer, vertexIndex, stride, offset);
}

#endif // UNBOUND_VFX_MESH_SAMPLING_HLSL
