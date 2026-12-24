// Clean-room implementation for com.unbound.mathematics (1.3 compatible).
using System;
using System.Runtime.CompilerServices;
using Unity.IL2CPP.CompilerServices;

namespace Unity.Mathematics
{
    [Serializable]
    [Il2CppEagerStaticClassConstruction]
    public struct AffineTransform : IEquatable<AffineTransform>, IFormattable
    {
        public float3x3 rs;
        public float3 t;

        public static readonly AffineTransform identity = new AffineTransform(float3.zero, float3x3.identity);
        public static readonly AffineTransform zero = new AffineTransform(float3.zero, float3x3.zero);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public AffineTransform(float3 translation, quaternion rotation, float3 scale)
        {
            rs = math.mulScale(new float3x3(rotation), scale);
            t = translation;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public AffineTransform(float3 translation, quaternion rotation)
        {
            rs = new float3x3(rotation);
            t = translation;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public AffineTransform(float3 translation, float3x3 rotationScale)
        {
            rs = rotationScale;
            t = translation;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public AffineTransform(float3x3 rotationScale)
        {
            rs = rotationScale;
            t = float3.zero;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public AffineTransform(RigidTransform rigid)
        {
            rs = new float3x3(rigid.rot);
            t = rigid.pos;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public AffineTransform(float3x4 m)
        {
            rs = new float3x3(m.c0, m.c1, m.c2);
            t = m.c3;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public AffineTransform(float4x4 m)
        {
            rs = new float3x3(m.c0.xyz, m.c1.xyz, m.c2.xyz);
            t = m.c3.xyz;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static implicit operator float3x4(AffineTransform m) => new float3x4(m.rs.c0, m.rs.c1, m.rs.c2, m.t);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static implicit operator float4x4(AffineTransform m) =>
            new float4x4(new float4(m.rs.c0, 0.0f), new float4(m.rs.c1, 0.0f), new float4(m.rs.c2, 0.0f), new float4(m.t, 1.0f));

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool Equals(AffineTransform rhs) => rs.Equals(rhs.rs) && t.Equals(rhs.t);

        public override bool Equals(object o) => o is AffineTransform converted && Equals(converted);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public override int GetHashCode() => (int)math.hash(this);

        public override string ToString() =>
            string.Format("AffineTransform(({0}f, {1}f, {2}f,  {3}f, {4}f, {5}f,  {6}f, {7}f, {8}f), ({9}f, {10}f, {11}f))",
                rs.c0.x, rs.c1.x, rs.c2.x, rs.c0.y, rs.c1.y, rs.c2.y, rs.c0.z, rs.c1.z, rs.c2.z, t.x, t.y, t.z);

        public string ToString(string format, IFormatProvider formatProvider) =>
            string.Format("AffineTransform(({0}f, {1}f, {2}f,  {3}f, {4}f, {5}f,  {6}f, {7}f, {8}f), ({9}f, {10}f, {11}f))",
                rs.c0.x.ToString(format, formatProvider), rs.c1.x.ToString(format, formatProvider), rs.c2.x.ToString(format, formatProvider),
                rs.c0.y.ToString(format, formatProvider), rs.c1.y.ToString(format, formatProvider), rs.c2.y.ToString(format, formatProvider),
                rs.c0.z.ToString(format, formatProvider), rs.c1.z.ToString(format, formatProvider), rs.c2.z.ToString(format, formatProvider),
                t.x.ToString(format, formatProvider), t.y.ToString(format, formatProvider), t.z.ToString(format, formatProvider));
    }

    public static partial class math
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static AffineTransform AffineTransform(float3 translation, quaternion rotation, float3 scale) =>
            new AffineTransform(translation, rotation, scale);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static AffineTransform AffineTransform(float3 translation, quaternion rotation) =>
            new AffineTransform(translation, rotation);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static AffineTransform AffineTransform(float3 translation, float3x3 rotationScale) =>
            new AffineTransform(translation, rotationScale);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static AffineTransform AffineTransform(float3x3 rotationScale) =>
            new AffineTransform(rotationScale);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static AffineTransform AffineTransform(RigidTransform rigid) =>
            new AffineTransform(rigid);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static AffineTransform AffineTransform(float3x4 m) =>
            new AffineTransform(m);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static AffineTransform AffineTransform(float4x4 m) =>
            new AffineTransform(m);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float3x4 float3x4(AffineTransform m) => m;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float4x4 float4x4(AffineTransform m) => m;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static AffineTransform mul(AffineTransform a, AffineTransform b) =>
            new AffineTransform(mul(a.rs, b.t) + a.t, mul(a.rs, b.rs));

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static AffineTransform mul(AffineTransform a, float3x3 b) =>
            new AffineTransform(a.t, mul(a.rs, b));

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static AffineTransform mul(float3x3 a, AffineTransform b) =>
            new AffineTransform(mul(a, b.t), mul(a, b.rs));

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float4 mul(AffineTransform a, float4 pos) =>
            new float4(mul(a.rs, pos.xyz) + a.t * pos.w, pos.w);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float3 rotate(AffineTransform a, float3 dir) => mul(a.rs, dir);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float3 transform(AffineTransform a, float3 pos) => mul(a.rs, pos) + a.t;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static AffineTransform inverse(AffineTransform a)
        {
            float3x3 invRs = pseudoinverse(a.rs);
            return new AffineTransform(mul(invRs, -a.t), invRs);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static void decompose(AffineTransform a, out float3 translation, out quaternion rotation, out float3 scale)
        {
            translation = a.t;
            rotation = svd.svdRotation(a.rs);
            float3x3 sm = mul(new float3x3(conjugate(rotation)), a.rs);
            scale = new float3(sm.c0.x, sm.c1.y, sm.c2.z);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint hash(AffineTransform a) => hash(a.rs) + 0xC5C5394Bu * hash(a.t);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint4 hashwide(AffineTransform a) => hashwide(a.rs).xyzz + 0xC5C5394Bu * hashwide(a.t).xyzz;
    }
}
