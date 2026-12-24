// Clean-room implementation for com.unbound.mathematics (1.3 compatible).
using System;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using Unity.IL2CPP.CompilerServices;

namespace Unity.Mathematics
{
    [Serializable]
    [Il2CppEagerStaticClassConstruction]
    public struct Random
    {
        public uint state;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Random(uint seed)
        {
            state = seed;
            CheckInitState();
            NextState();
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Random CreateFromIndex(uint indexPosition)
        {
            // Deterministic avalanche hash ensuring non-zero state for every uint index including 0
            uint hash = unchecked((indexPosition ^ 0x6E624EB7u) * 0x27D4EB2Du);
            hash ^= hash >> 15;
            hash = unchecked(hash * 0x85EBCA6Bu);
            hash ^= hash >> 13;
            hash = unchecked(hash * 0xC2B2AE35u);
            hash ^= hash >> 16;
            if (hash == 0u) hash = 0x6E624EB7u;
            return new Random(hash);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void InitState(uint seed = 0x6E624EB7u)
        {
            state = seed;
            CheckInitState();
            NextState();
        }

        // Bool
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool NextBool()
        {
            CheckState();
            return (NextState() & 1u) == 1u;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool2 NextBool2()
        {
            CheckState();
            uint v = NextState();
            return new bool2((v & 1u) != 0u, (v & 2u) != 0u);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool3 NextBool3()
        {
            CheckState();
            uint v = NextState();
            return new bool3((v & 1u) != 0u, (v & 2u) != 0u, (v & 4u) != 0u);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool4 NextBool4()
        {
            CheckState();
            uint v = NextState();
            return new bool4((v & 1u) != 0u, (v & 2u) != 0u, (v & 4u) != 0u, (v & 8u) != 0u);
        }

        // Int
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public int NextInt()
        {
            CheckState();
            return (int)NextState() ^ -2147483648;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public int2 NextInt2()
        {
            CheckState();
            return new int2((int)NextState() ^ -2147483648, (int)NextState() ^ -2147483648);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public int3 NextInt3()
        {
            CheckState();
            return new int3((int)NextState() ^ -2147483648, (int)NextState() ^ -2147483648, (int)NextState() ^ -2147483648);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public int4 NextInt4()
        {
            CheckState();
            return new int4((int)NextState() ^ -2147483648, (int)NextState() ^ -2147483648, (int)NextState() ^ -2147483648, (int)NextState() ^ -2147483648);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public int NextInt(int max)
        {
            CheckNextIntMax(max);
            return (int)(((ulong)NextState() * (ulong)max) >> 32);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public int2 NextInt2(int2 max)
        {
            CheckNextIntMax(max.x);
            CheckNextIntMax(max.y);
            return new int2(
                (int)(((ulong)NextState() * (ulong)max.x) >> 32),
                (int)(((ulong)NextState() * (ulong)max.y) >> 32));
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public int3 NextInt3(int3 max)
        {
            CheckNextIntMax(max.x);
            CheckNextIntMax(max.y);
            CheckNextIntMax(max.z);
            return new int3(
                (int)(((ulong)NextState() * (ulong)max.x) >> 32),
                (int)(((ulong)NextState() * (ulong)max.y) >> 32),
                (int)(((ulong)NextState() * (ulong)max.z) >> 32));
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public int4 NextInt4(int4 max)
        {
            CheckNextIntMax(max.x);
            CheckNextIntMax(max.y);
            CheckNextIntMax(max.z);
            CheckNextIntMax(max.w);
            return new int4(
                (int)(((ulong)NextState() * (ulong)max.x) >> 32),
                (int)(((ulong)NextState() * (ulong)max.y) >> 32),
                (int)(((ulong)NextState() * (ulong)max.z) >> 32),
                (int)(((ulong)NextState() * (ulong)max.w) >> 32));
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public int NextInt(int min, int max)
        {
            CheckNextIntMinMax(min, max);
            uint range = (uint)(max - min);
            return (int)(((ulong)NextState() * (ulong)range) >> 32) + min;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public int2 NextInt2(int2 min, int2 max)
        {
            CheckNextIntMinMax(min.x, max.x);
            CheckNextIntMinMax(min.y, max.y);
            uint2 range = (uint2)(max - min);
            return new int2(
                (int)(((ulong)NextState() * (ulong)range.x) >> 32) + min.x,
                (int)(((ulong)NextState() * (ulong)range.y) >> 32) + min.y);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public int3 NextInt3(int3 min, int3 max)
        {
            CheckNextIntMinMax(min.x, max.x);
            CheckNextIntMinMax(min.y, max.y);
            CheckNextIntMinMax(min.z, max.z);
            uint3 range = (uint3)(max - min);
            return new int3(
                (int)(((ulong)NextState() * (ulong)range.x) >> 32) + min.x,
                (int)(((ulong)NextState() * (ulong)range.y) >> 32) + min.y,
                (int)(((ulong)NextState() * (ulong)range.z) >> 32) + min.z);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public int4 NextInt4(int4 min, int4 max)
        {
            CheckNextIntMinMax(min.x, max.x);
            CheckNextIntMinMax(min.y, max.y);
            CheckNextIntMinMax(min.z, max.z);
            CheckNextIntMinMax(min.w, max.w);
            uint4 range = (uint4)(max - min);
            return new int4(
                (int)(((ulong)NextState() * (ulong)range.x) >> 32) + min.x,
                (int)(((ulong)NextState() * (ulong)range.y) >> 32) + min.y,
                (int)(((ulong)NextState() * (ulong)range.z) >> 32) + min.z,
                (int)(((ulong)NextState() * (ulong)range.w) >> 32) + min.w);
        }

        // UInt
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public uint NextUInt()
        {
            CheckState();
            return NextState() - 1u;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public uint2 NextUInt2()
        {
            CheckState();
            return new uint2(NextState() - 1u, NextState() - 1u);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public uint3 NextUInt3()
        {
            CheckState();
            return new uint3(NextState() - 1u, NextState() - 1u, NextState() - 1u);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public uint4 NextUInt4()
        {
            CheckState();
            return new uint4(NextState() - 1u, NextState() - 1u, NextState() - 1u, NextState() - 1u);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public uint NextUInt(uint max)
        {
            CheckState();
            return (uint)(((ulong)NextState() * (ulong)max) >> 32);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public uint2 NextUInt2(uint2 max)
        {
            CheckState();
            return new uint2(
                (uint)(((ulong)NextState() * (ulong)max.x) >> 32),
                (uint)(((ulong)NextState() * (ulong)max.y) >> 32));
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public uint3 NextUInt3(uint3 max)
        {
            CheckState();
            return new uint3(
                (uint)(((ulong)NextState() * (ulong)max.x) >> 32),
                (uint)(((ulong)NextState() * (ulong)max.y) >> 32),
                (uint)(((ulong)NextState() * (ulong)max.z) >> 32));
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public uint4 NextUInt4(uint4 max)
        {
            CheckState();
            return new uint4(
                (uint)(((ulong)NextState() * (ulong)max.x) >> 32),
                (uint)(((ulong)NextState() * (ulong)max.y) >> 32),
                (uint)(((ulong)NextState() * (ulong)max.z) >> 32),
                (uint)(((ulong)NextState() * (ulong)max.w) >> 32));
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public uint NextUInt(uint min, uint max)
        {
            CheckNextUIntMinMax(min, max);
            uint range = max - min;
            return (uint)(((ulong)NextState() * (ulong)range) >> 32) + min;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public uint2 NextUInt2(uint2 min, uint2 max)
        {
            CheckNextUIntMinMax(min.x, max.x);
            CheckNextUIntMinMax(min.y, max.y);
            uint2 range = max - min;
            return new uint2(
                (uint)(((ulong)NextState() * (ulong)range.x) >> 32) + min.x,
                (uint)(((ulong)NextState() * (ulong)range.y) >> 32) + min.y);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public uint3 NextUInt3(uint3 min, uint3 max)
        {
            CheckNextUIntMinMax(min.x, max.x);
            CheckNextUIntMinMax(min.y, max.y);
            CheckNextUIntMinMax(min.z, max.z);
            uint3 range = max - min;
            return new uint3(
                (uint)(((ulong)NextState() * (ulong)range.x) >> 32) + min.x,
                (uint)(((ulong)NextState() * (ulong)range.y) >> 32) + min.y,
                (uint)(((ulong)NextState() * (ulong)range.z) >> 32) + min.z);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public uint4 NextUInt4(uint4 min, uint4 max)
        {
            CheckNextUIntMinMax(min.x, max.x);
            CheckNextUIntMinMax(min.y, max.y);
            CheckNextUIntMinMax(min.z, max.z);
            CheckNextUIntMinMax(min.w, max.w);
            uint4 range = max - min;
            return new uint4(
                (uint)(((ulong)NextState() * (ulong)range.x) >> 32) + min.x,
                (uint)(((ulong)NextState() * (ulong)range.y) >> 32) + min.y,
                (uint)(((ulong)NextState() * (ulong)range.z) >> 32) + min.z,
                (uint)(((ulong)NextState() * (ulong)range.w) >> 32) + min.w);
        }

        // Float
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public float NextFloat()
        {
            CheckState();
            return math.asfloat(0x3F800000u | (NextState() >> 9)) - 1.0f;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public float2 NextFloat2()
        {
            CheckState();
            return new float2(
                math.asfloat(0x3F800000u | (NextState() >> 9)) - 1.0f,
                math.asfloat(0x3F800000u | (NextState() >> 9)) - 1.0f);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public float3 NextFloat3()
        {
            CheckState();
            return new float3(
                math.asfloat(0x3F800000u | (NextState() >> 9)) - 1.0f,
                math.asfloat(0x3F800000u | (NextState() >> 9)) - 1.0f,
                math.asfloat(0x3F800000u | (NextState() >> 9)) - 1.0f);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public float4 NextFloat4()
        {
            CheckState();
            return new float4(
                math.asfloat(0x3F800000u | (NextState() >> 9)) - 1.0f,
                math.asfloat(0x3F800000u | (NextState() >> 9)) - 1.0f,
                math.asfloat(0x3F800000u | (NextState() >> 9)) - 1.0f,
                math.asfloat(0x3F800000u | (NextState() >> 9)) - 1.0f);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)] public float NextFloat(float max) => NextFloat() * max;
        [MethodImpl(MethodImplOptions.AggressiveInlining)] public float2 NextFloat2(float2 max) => NextFloat2() * max;
        [MethodImpl(MethodImplOptions.AggressiveInlining)] public float3 NextFloat3(float3 max) => NextFloat3() * max;
        [MethodImpl(MethodImplOptions.AggressiveInlining)] public float4 NextFloat4(float4 max) => NextFloat4() * max;
        [MethodImpl(MethodImplOptions.AggressiveInlining)] public float NextFloat(float min, float max) => math.lerp(min, max, NextFloat());
        [MethodImpl(MethodImplOptions.AggressiveInlining)] public float2 NextFloat2(float2 min, float2 max) => math.lerp(min, max, NextFloat2());
        [MethodImpl(MethodImplOptions.AggressiveInlining)] public float3 NextFloat3(float3 min, float3 max) => math.lerp(min, max, NextFloat3());
        [MethodImpl(MethodImplOptions.AggressiveInlining)] public float4 NextFloat4(float4 min, float4 max) => math.lerp(min, max, NextFloat4());

        // Double
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public double NextDouble()
        {
            CheckState();
            ulong hi = NextState();
            ulong lo = NextState();
            ulong mantissa = (hi << 20) | (lo >> 12);
            return math.asdouble(0x3FF0000000000000UL | mantissa) - 1.0;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)] public double2 NextDouble2() => new double2(NextDouble(), NextDouble());
        [MethodImpl(MethodImplOptions.AggressiveInlining)] public double3 NextDouble3() => new double3(NextDouble(), NextDouble(), NextDouble());
        [MethodImpl(MethodImplOptions.AggressiveInlining)] public double4 NextDouble4() => new double4(NextDouble(), NextDouble(), NextDouble(), NextDouble());
        [MethodImpl(MethodImplOptions.AggressiveInlining)] public double NextDouble(double max) => NextDouble() * max;
        [MethodImpl(MethodImplOptions.AggressiveInlining)] public double2 NextDouble2(double2 max) => NextDouble2() * max;
        [MethodImpl(MethodImplOptions.AggressiveInlining)] public double3 NextDouble3(double3 max) => NextDouble3() * max;
        [MethodImpl(MethodImplOptions.AggressiveInlining)] public double4 NextDouble4(double4 max) => NextDouble4() * max;
        [MethodImpl(MethodImplOptions.AggressiveInlining)] public double NextDouble(double min, double max) => math.lerp(min, max, NextDouble());
        [MethodImpl(MethodImplOptions.AggressiveInlining)] public double2 NextDouble2(double2 min, double2 max) => math.lerp(min, max, NextDouble2());
        [MethodImpl(MethodImplOptions.AggressiveInlining)] public double3 NextDouble3(double3 min, double3 max) => math.lerp(min, max, NextDouble3());
        [MethodImpl(MethodImplOptions.AggressiveInlining)] public double4 NextDouble4(double4 min, double4 max) => math.lerp(min, max, NextDouble4());

        // Unit directions & rotations
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public float2 NextFloat2Direction()
        {
            float angle = NextFloat() * math.TAU;
            math.sincos(angle, out float s, out float c);
            return new float2(c, s);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public double2 NextDouble2Direction()
        {
            double angle = NextDouble() * math.TAU_DBL;
            math.sincos(angle, out double s, out double c);
            return new double2(c, s);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public float3 NextFloat3Direction()
        {
            float z = NextFloat() * 2.0f - 1.0f;
            float angle = NextFloat() * math.TAU;
            float r = math.sqrt(math.max(0.0f, 1.0f - z * z));
            math.sincos(angle, out float s, out float c);
            return new float3(r * c, r * s, z);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public double3 NextDouble3Direction()
        {
            double z = NextDouble() * 2.0 - 1.0;
            double angle = NextDouble() * math.TAU_DBL;
            double r = math.sqrt(math.max(0.0, 1.0 - z * z));
            math.sincos(angle, out double s, out double c);
            return new double3(r * c, r * s, z);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public quaternion NextQuaternionRotation()
        {
            // Shoemake (1992) uniform random rotation on SO(3)
            float u1 = NextFloat();
            float u2 = NextFloat() * math.TAU;
            float u3 = NextFloat() * math.TAU;
            float s1 = math.sqrt(1.0f - u1);
            float s2 = math.sqrt(u1);
            math.sincos(u2, out float sin2, out float cos2);
            math.sincos(u3, out float sin3, out float cos3);
            return new quaternion(s1 * sin2, s1 * cos2, s2 * sin3, s2 * cos3);
        }

        /// <summary>Marsaglia (2003) 32-bit xorshift step returning pre-step state.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private uint NextState()
        {
            uint t = state;
            state ^= state << 13;
            state ^= state >> 17;
            state ^= state << 5;
            return t;
        }

        [Conditional("ENABLE_UNITY_COLLECTIONS_CHECKS")]
        private void CheckInitState()
        {
#if ENABLE_UNITY_COLLECTIONS_CHECKS
            if (state == 0u)
                throw new ArgumentException("Seed must be non-zero");
#endif
        }

        [Conditional("ENABLE_UNITY_COLLECTIONS_CHECKS")]
        private void CheckState()
        {
#if ENABLE_UNITY_COLLECTIONS_CHECKS
            if (state == 0u)
                throw new ArgumentException("Invalid state 0. Random object has not been properly initialized");
#endif
        }

        [Conditional("ENABLE_UNITY_COLLECTIONS_CHECKS")]
        private void CheckNextIntMax(int max)
        {
#if ENABLE_UNITY_COLLECTIONS_CHECKS
            CheckState();
            if (max < 0)
                throw new ArgumentException("max must be positive");
#endif
        }

        [Conditional("ENABLE_UNITY_COLLECTIONS_CHECKS")]
        private void CheckNextIntMinMax(int min, int max)
        {
#if ENABLE_UNITY_COLLECTIONS_CHECKS
            CheckState();
            if (min > max)
                throw new ArgumentException("min must be less than or equal to max");
#endif
        }

        [Conditional("ENABLE_UNITY_COLLECTIONS_CHECKS")]
        private void CheckNextUIntMinMax(uint min, uint max)
        {
#if ENABLE_UNITY_COLLECTIONS_CHECKS
            CheckState();
            if (min > max)
                throw new ArgumentException("min must be less than or equal to max");
#endif
        }
    }
}
