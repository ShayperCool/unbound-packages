using System;
using System.Runtime.InteropServices;

namespace UnityEngine.Rendering.UnifiedRayTracing
{
    [StructLayout(LayoutKind.Sequential)]
    public struct GeoPoolMeshChunk
    {
        public uint vertexOffset;
        public uint indexOffset;
        public uint vertexCount;
        public uint indexCount;
        public uint flags;
    }

    [StructLayout(LayoutKind.Sequential)]
    internal struct GeometryPoolVertex
    {
        public Vector3 position;
        public Vector3 normal;
        public Vector2 uv0;
        public Vector2 uv1;

        public const int StrideInBytes = 40;
        public const int StrideInDwords = 10;
    }

    public struct GeometryPoolDesc
    {
        public int vertexPoolByteSize;
        public int indexPoolByteSize;
        public int meshChunkTablesByteSize;

        public static GeometryPoolDesc NewDefault()
        {
            return new GeometryPoolDesc
            {
                vertexPoolByteSize = 16 * 1024 * 1024,
                indexPoolByteSize = 8 * 1024 * 1024,
                meshChunkTablesByteSize = 1024 * 1024
            };
        }
    }

    public struct GeometryPoolEntryDesc
    {
        public Mesh mesh;
    }

    public struct GeometryPoolHandle : IEquatable<GeometryPoolHandle>
    {
        public int index;

        public bool valid => index >= 0;

        public static readonly GeometryPoolHandle Invalid = new GeometryPoolHandle { index = -1 };

        public bool Equals(GeometryPoolHandle other) => index == other.index;
        public override bool Equals(object obj) => obj is GeometryPoolHandle other && Equals(other);
        public override int GetHashCode() => index;
        public static bool operator ==(GeometryPoolHandle lhs, GeometryPoolHandle rhs) => lhs.index == rhs.index;
        public static bool operator !=(GeometryPoolHandle lhs, GeometryPoolHandle rhs) => lhs.index != rhs.index;
    }

    public struct GeometryPoolSubmeshData
    {
        public BlockAllocator.Allocation vertexAlloc;
        public BlockAllocator.Allocation indexAlloc;
        public int submeshIndex;
        public GeoPoolMeshChunk chunkInfo;
    }

    public struct GeometryPoolEntryGeomAllocation
    {
        public bool valid;
        public BlockAllocator.Allocation meshChunkTableAlloc;
        public GeometryPoolSubmeshData[] meshChunks;
    }

    public struct GeometryPoolEntryInfo
    {
        public bool valid;
        public uint refCount;
        public Mesh mesh;
    }
}
