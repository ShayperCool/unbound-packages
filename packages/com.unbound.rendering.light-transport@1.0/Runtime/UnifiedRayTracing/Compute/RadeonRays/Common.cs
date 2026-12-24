using System.Runtime.InteropServices;

namespace UnityEngine.Rendering.RadeonRays
{
    internal static class Common
    {
        public const uint LeafFlag = 0x80000000u;
        public const uint InvalidNode = 0xFFFFFFFFu;
        public const int MaxLeafPrimitives = 4;
    }

    [StructLayout(LayoutKind.Sequential)]
    internal struct RRAabb
    {
        public Vector3 min;
        public uint pad0;
        public Vector3 max;
        public uint pad1;

        public static RRAabb Empty => new RRAabb
        {
            min = new Vector3(float.PositiveInfinity, float.PositiveInfinity, float.PositiveInfinity),
            max = new Vector3(float.NegativeInfinity, float.NegativeInfinity, float.NegativeInfinity)
        };

        public void Encapsulate(Vector3 p)
        {
            if (float.IsNaN(p.x) || float.IsNaN(p.y) || float.IsNaN(p.z) ||
                float.IsInfinity(p.x) || float.IsInfinity(p.y) || float.IsInfinity(p.z))
                return;

            if (p.x < min.x) min.x = p.x;
            if (p.y < min.y) min.y = p.y;
            if (p.z < min.z) min.z = p.z;
            if (p.x > max.x) max.x = p.x;
            if (p.y > max.y) max.y = p.y;
            if (p.z > max.z) max.z = p.z;
        }

        public void Encapsulate(in RRAabb other)
        {
            if (other.min.x <= other.max.x)
            {
                if (other.min.x < min.x) min.x = other.min.x;
                if (other.min.y < min.y) min.y = other.min.y;
                if (other.min.z < min.z) min.z = other.min.z;
                if (other.max.x > max.x) max.x = other.max.x;
                if (other.max.y > max.y) max.y = other.max.y;
                if (other.max.z > max.z) max.z = other.max.z;
            }
        }

        public Vector3 Centroid => (min + max) * 0.5f;

        public float SurfaceArea
        {
            get
            {
                Vector3 e = max - min;
                if (e.x < 0f || e.y < 0f || e.z < 0f)
                    return 0f;
                return 2.0f * (e.x * e.y + e.y * e.z + e.z * e.x);
            }
        }
    }

    [StructLayout(LayoutKind.Sequential)]
    internal struct RRBvhNode
    {
        public Vector3 aabbMin;
        public uint leftOrFirstPrim;
        public Vector3 aabbMax;
        public uint rightOrPrimCount;

        public bool IsLeaf => (rightOrPrimCount & Common.LeafFlag) != 0u;
    }

    [StructLayout(LayoutKind.Sequential)]
    internal struct RRTriangleIndices
    {
        public uint i0;
        public uint i1;
        public uint i2;
        public uint originalPrimitiveIndex;
    }

    [StructLayout(LayoutKind.Sequential)]
    internal struct RRInstance
    {
        public Matrix4x4 worldToLocal;
        public uint blasRootNodeIndex;
        public uint blasVertexOffset;
        public uint blasTriangleOffset;
        public uint instanceID;
        public uint mask;
        public uint flags;
        public uint pad0;
        public uint pad1;
    }
}
