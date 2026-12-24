// Clean-room implementation for com.unbound.mathematics (1.3 compatible).
using System;
using System.Runtime.CompilerServices;
using Unity.IL2CPP.CompilerServices;

namespace Unity.Mathematics
{
    [Serializable]
    [Il2CppEagerStaticClassConstruction]
    public struct RigidTransform
    {
        public quaternion rot;
        public float3 pos;

        public static readonly RigidTransform identity = new RigidTransform(new quaternion(0.0f, 0.0f, 0.0f, 1.0f), new float3(0.0f, 0.0f, 0.0f));

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public RigidTransform(quaternion rotation, float3 translation)
        {
            rot = rotation;
            pos = translation;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public RigidTransform(float3x3 rotation, float3 translation)
        {
            rot = new quaternion(rotation);
            pos = translation;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public RigidTransform(float4x4 transform)
        {
            rot = new quaternion(transform);
            pos = transform.c3.xyz;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static RigidTransform AxisAngle(float3 axis, float angle) =>
            new RigidTransform(quaternion.AxisAngle(axis, angle), float3.zero);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static RigidTransform EulerXYZ(float3 xyz) => new RigidTransform(quaternion.EulerXYZ(xyz), float3.zero);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static RigidTransform EulerXZY(float3 xyz) => new RigidTransform(quaternion.EulerXZY(xyz), float3.zero);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static RigidTransform EulerYXZ(float3 xyz) => new RigidTransform(quaternion.EulerYXZ(xyz), float3.zero);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static RigidTransform EulerYZX(float3 xyz) => new RigidTransform(quaternion.EulerYZX(xyz), float3.zero);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static RigidTransform EulerZXY(float3 xyz) => new RigidTransform(quaternion.EulerZXY(xyz), float3.zero);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static RigidTransform EulerZYX(float3 xyz) => new RigidTransform(quaternion.EulerZYX(xyz), float3.zero);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static RigidTransform EulerXYZ(float x, float y, float z) => EulerXYZ(new float3(x, y, z));

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static RigidTransform EulerXZY(float x, float y, float z) => EulerXZY(new float3(x, y, z));

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static RigidTransform EulerYXZ(float x, float y, float z) => EulerYXZ(new float3(x, y, z));

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static RigidTransform EulerYZX(float x, float y, float z) => EulerYZX(new float3(x, y, z));

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static RigidTransform EulerZXY(float x, float y, float z) => EulerZXY(new float3(x, y, z));

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static RigidTransform EulerZYX(float x, float y, float z) => EulerZYX(new float3(x, y, z));

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static RigidTransform Euler(float3 xyz, math.RotationOrder order = math.RotationOrder.Default) =>
            new RigidTransform(quaternion.Euler(xyz, order), float3.zero);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static RigidTransform Euler(float x, float y, float z, math.RotationOrder order = math.RotationOrder.Default) =>
            new RigidTransform(quaternion.Euler(x, y, z, order), float3.zero);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static RigidTransform RotateX(float angle) => new RigidTransform(quaternion.RotateX(angle), float3.zero);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static RigidTransform RotateY(float angle) => new RigidTransform(quaternion.RotateY(angle), float3.zero);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static RigidTransform RotateZ(float angle) => new RigidTransform(quaternion.RotateZ(angle), float3.zero);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static RigidTransform Translate(float3 vector) => new RigidTransform(quaternion.identity, vector);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool Equals(RigidTransform x) => rot.Equals(x.rot) && pos.Equals(x.pos);

        public override bool Equals(object x) => x is RigidTransform converted && Equals(converted);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public override int GetHashCode() => (int)math.hash(this);

        public override string ToString() =>
            string.Format("RigidTransform(({0}f, {1}f, {2}f, {3}f),  ({4}f, {5}f, {6}f))",
                rot.value.x, rot.value.y, rot.value.z, rot.value.w, pos.x, pos.y, pos.z);

        public string ToString(string format, IFormatProvider formatProvider) =>
            string.Format("RigidTransform(({0}f, {1}f, {2}f, {3}f),  ({4}f, {5}f, {6}f))",
                rot.value.x.ToString(format, formatProvider),
                rot.value.y.ToString(format, formatProvider),
                rot.value.z.ToString(format, formatProvider),
                rot.value.w.ToString(format, formatProvider),
                pos.x.ToString(format, formatProvider),
                pos.y.ToString(format, formatProvider),
                pos.z.ToString(format, formatProvider));
    }

    public static partial class math
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static RigidTransform RigidTransform(quaternion rot, float3 pos) => new RigidTransform(rot, pos);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static RigidTransform RigidTransform(float3x3 rotation, float3 translation) => new RigidTransform(rotation, translation);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static RigidTransform RigidTransform(float4x4 transform) => new RigidTransform(transform);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static RigidTransform inverse(RigidTransform t)
        {
            quaternion invRotation = inverse(t.rot);
            float3 invTranslation = mul(invRotation, -t.pos);
            return new RigidTransform(invRotation, invTranslation);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static RigidTransform mul(RigidTransform a, RigidTransform b) =>
            new RigidTransform(mul(a.rot, b.rot), mul(a.rot, b.pos) + a.pos);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float4 mul(RigidTransform a, float4 pos) =>
            new float4(mul(a.rot, pos.xyz) + a.pos * pos.w, pos.w);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float3 rotate(RigidTransform a, float3 dir) => mul(a.rot, dir);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float3 transform(RigidTransform a, float3 pos) => mul(a.rot, pos) + a.pos;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint hash(RigidTransform t) => hash(t.rot) + 0xC5C5394Bu * hash(t.pos);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint4 hashwide(RigidTransform t) => hashwide(t.rot) + 0xC5C5394Bu * hashwide(t.pos).xyzz;
    }
}
