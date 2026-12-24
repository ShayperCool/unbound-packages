// Clean-room implementation for com.unbound.mathematics (1.3 compatible).
using System.Runtime.CompilerServices;

namespace Unity.Mathematics
{
    public partial struct float2x2
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float2x2 Rotate(float angle)
        {
            math.sincos(angle, out float s, out float c);
            return new float2x2(c, -s, s, c);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float2x2 Scale(float s) => new float2x2(s, 0.0f, 0.0f, s);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float2x2 Scale(float x, float y) => new float2x2(x, 0.0f, 0.0f, y);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float2x2 Scale(float2 v) => Scale(v.x, v.y);
    }

    public partial struct float3x3
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public float3x3(float4x4 f4x4)
        {
            c0 = f4x4.c0.xyz;
            c1 = f4x4.c1.xyz;
            c2 = f4x4.c2.xyz;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator float3x3(float4x4 f4x4) => new float3x3(f4x4);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public float3x3(quaternion q)
        {
            float4 v = q.value;
            float x2 = v.x + v.x;
            float y2 = v.y + v.y;
            float z2 = v.z + v.z;
            float xx = v.x * x2;
            float xy = v.x * y2;
            float xz = v.x * z2;
            float yy = v.y * y2;
            float yz = v.y * z2;
            float zz = v.z * z2;
            float wx = v.w * x2;
            float wy = v.w * y2;
            float wz = v.w * z2;

            c0 = new float3(1.0f - (yy + zz), xy + wz, xz - wy);
            c1 = new float3(xy - wz, 1.0f - (xx + zz), yz + wx);
            c2 = new float3(xz + wy, yz - wx, 1.0f - (xx + yy));
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float3x3 AxisAngle(float3 axis, float angle)
        {
            math.sincos(angle, out float s, out float c);
            float t = 1.0f - c;
            float x = axis.x, y = axis.y, z = axis.z;
            float tx = t * x, ty = t * y, tz = t * z;
            float sx = s * x, sy = s * y, sz = s * z;
            return new float3x3(
                new float3(tx * x + c, tx * y + sz, tx * z - sy),
                new float3(ty * x - sz, ty * y + c, ty * z + sx),
                new float3(tz * x + sy, tz * y - sx, tz * z + c));
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float3x3 RotateX(float angle)
        {
            math.sincos(angle, out float s, out float c);
            return new float3x3(
                1.0f, 0.0f, 0.0f,
                0.0f, c, -s,
                0.0f, s, c);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float3x3 RotateY(float angle)
        {
            math.sincos(angle, out float s, out float c);
            return new float3x3(
                c, 0.0f, s,
                0.0f, 1.0f, 0.0f,
                -s, 0.0f, c);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float3x3 RotateZ(float angle)
        {
            math.sincos(angle, out float s, out float c);
            return new float3x3(
                c, -s, 0.0f,
                s, c, 0.0f,
                0.0f, 0.0f, 1.0f);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float3x3 EulerXYZ(float3 xyz)
        {
            math.sincos(xyz, out float3 s, out float3 c);
            return new float3x3(
                c.y * c.z, s.x * s.y * c.z - c.x * s.z, c.x * s.y * c.z + s.x * s.z,
                c.y * s.z, s.x * s.y * s.z + c.x * c.z, c.x * s.y * s.z - s.x * c.z,
                -s.y, s.x * c.y, c.x * c.y);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float3x3 EulerXZY(float3 xyz)
        {
            math.sincos(xyz, out float3 s, out float3 c);
            return new float3x3(
                c.y * c.z, -c.x * c.y * s.z + s.x * s.y, s.x * c.y * s.z + c.x * s.y,
                s.z, c.x * c.z, -s.x * c.z,
                -s.y * c.z, c.x * s.y * s.z + s.x * c.y, -s.x * s.y * s.z + c.x * c.y);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float3x3 EulerYXZ(float3 xyz)
        {
            math.sincos(xyz, out float3 s, out float3 c);
            return new float3x3(
                c.y * c.z - s.x * s.y * s.z, -c.x * s.z, s.y * c.z + s.x * c.y * s.z,
                c.y * s.z + s.x * s.y * c.z, c.x * c.z, s.y * s.z - s.x * c.y * c.z,
                -c.x * s.y, s.x, c.x * c.y);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float3x3 EulerYZX(float3 xyz)
        {
            math.sincos(xyz, out float3 s, out float3 c);
            return new float3x3(
                c.y * c.z, -s.z, s.y * c.z,
                c.x * c.y * s.z + s.x * s.y, c.x * c.z, c.x * s.y * s.z - s.x * c.y,
                s.x * c.y * s.z - c.x * s.y, s.x * c.z, s.x * s.y * s.z + c.x * c.y);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float3x3 EulerZXY(float3 xyz)
        {
            math.sincos(xyz, out float3 s, out float3 c);
            return new float3x3(
                c.y * c.z + s.x * s.y * s.z, -c.y * s.z + s.x * s.y * c.z, c.x * s.y,
                c.x * s.z, c.x * c.z, -s.x,
                -s.y * c.z + s.x * c.y * s.z, s.y * s.z + s.x * c.y * c.z, c.x * c.y);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float3x3 EulerZYX(float3 xyz)
        {
            math.sincos(xyz, out float3 s, out float3 c);
            return new float3x3(
                c.y * c.z, -c.y * s.z, s.y,
                c.x * s.z + s.x * s.y * c.z, c.x * c.z - s.x * s.y * s.z, -s.x * c.y,
                s.x * s.z - c.x * s.y * c.z, s.x * c.z + c.x * s.y * s.z, c.x * c.y);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)] public static float3x3 EulerXYZ(float x, float y, float z) => EulerXYZ(new float3(x, y, z));
        [MethodImpl(MethodImplOptions.AggressiveInlining)] public static float3x3 EulerXZY(float x, float y, float z) => EulerXZY(new float3(x, y, z));
        [MethodImpl(MethodImplOptions.AggressiveInlining)] public static float3x3 EulerYXZ(float x, float y, float z) => EulerYXZ(new float3(x, y, z));
        [MethodImpl(MethodImplOptions.AggressiveInlining)] public static float3x3 EulerYZX(float x, float y, float z) => EulerYZX(new float3(x, y, z));
        [MethodImpl(MethodImplOptions.AggressiveInlining)] public static float3x3 EulerZXY(float x, float y, float z) => EulerZXY(new float3(x, y, z));
        [MethodImpl(MethodImplOptions.AggressiveInlining)] public static float3x3 EulerZYX(float x, float y, float z) => EulerZYX(new float3(x, y, z));

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float3x3 Euler(float3 xyz, math.RotationOrder order = math.RotationOrder.Default)
        {
            switch (order)
            {
                case math.RotationOrder.XYZ: return EulerXYZ(xyz);
                case math.RotationOrder.XZY: return EulerXZY(xyz);
                case math.RotationOrder.YXZ: return EulerYXZ(xyz);
                case math.RotationOrder.YZX: return EulerYZX(xyz);
                case math.RotationOrder.ZXY: return EulerZXY(xyz);
                case math.RotationOrder.ZYX: return EulerZYX(xyz);
                default: return identity;
            }
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float3x3 Euler(float x, float y, float z, math.RotationOrder order = math.RotationOrder.Default) =>
            Euler(new float3(x, y, z), order);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float3x3 Scale(float s) => new float3x3(s, 0.0f, 0.0f, 0.0f, s, 0.0f, 0.0f, 0.0f, s);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float3x3 Scale(float x, float y, float z) => new float3x3(x, 0.0f, 0.0f, 0.0f, y, 0.0f, 0.0f, 0.0f, z);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float3x3 Scale(float3 v) => Scale(v.x, v.y, v.z);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float3x3 LookRotation(float3 forward, float3 up)
        {
            float3 z = math.normalize(forward);
            float3 x = math.normalize(math.cross(up, z));
            float3 y = math.cross(z, x);
            return new float3x3(x, y, z);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float3x3 LookRotationSafe(float3 forward, float3 up)
        {
            float forwardLengthSq = math.dot(forward, forward);
            float upLengthSq = math.dot(up, up);
            if (forwardLengthSq < math.FLT_MIN_NORMAL || upLengthSq < math.FLT_MIN_NORMAL)
                return identity;

            float3 z = forward * math.rsqrt(forwardLengthSq);
            float3 x = math.cross(up, z);
            float xLengthSq = math.dot(x, x);
            if (xLengthSq < math.FLT_MIN_NORMAL)
                return identity;

            x *= math.rsqrt(xLengthSq);
            float3 y = math.cross(z, x);
            return new float3x3(x, y, z);
        }
    }

    public partial struct float4x4
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public float4x4(float3x3 rotation, float3 translation)
        {
            c0 = new float4(rotation.c0, 0.0f);
            c1 = new float4(rotation.c1, 0.0f);
            c2 = new float4(rotation.c2, 0.0f);
            c3 = new float4(translation, 1.0f);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public float4x4(quaternion rotation, float3 translation)
            : this(new float3x3(rotation), translation)
        {
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public float4x4(RigidTransform transform)
            : this(new float3x3(transform.rot), transform.pos)
        {
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float4x4 AxisAngle(float3 axis, float angle) => new float4x4(float3x3.AxisAngle(axis, angle), float3.zero);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float4x4 RotateX(float angle) => new float4x4(float3x3.RotateX(angle), float3.zero);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float4x4 RotateY(float angle) => new float4x4(float3x3.RotateY(angle), float3.zero);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float4x4 RotateZ(float angle) => new float4x4(float3x3.RotateZ(angle), float3.zero);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float4x4 EulerXYZ(float3 xyz) => new float4x4(float3x3.EulerXYZ(xyz), float3.zero);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float4x4 EulerXZY(float3 xyz) => new float4x4(float3x3.EulerXZY(xyz), float3.zero);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float4x4 EulerYXZ(float3 xyz) => new float4x4(float3x3.EulerYXZ(xyz), float3.zero);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float4x4 EulerYZX(float3 xyz) => new float4x4(float3x3.EulerYZX(xyz), float3.zero);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float4x4 EulerZXY(float3 xyz) => new float4x4(float3x3.EulerZXY(xyz), float3.zero);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float4x4 EulerZYX(float3 xyz) => new float4x4(float3x3.EulerZYX(xyz), float3.zero);

        [MethodImpl(MethodImplOptions.AggressiveInlining)] public static float4x4 EulerXYZ(float x, float y, float z) => EulerXYZ(new float3(x, y, z));
        [MethodImpl(MethodImplOptions.AggressiveInlining)] public static float4x4 EulerXZY(float x, float y, float z) => EulerXZY(new float3(x, y, z));
        [MethodImpl(MethodImplOptions.AggressiveInlining)] public static float4x4 EulerYXZ(float x, float y, float z) => EulerYXZ(new float3(x, y, z));
        [MethodImpl(MethodImplOptions.AggressiveInlining)] public static float4x4 EulerYZX(float x, float y, float z) => EulerYZX(new float3(x, y, z));
        [MethodImpl(MethodImplOptions.AggressiveInlining)] public static float4x4 EulerZXY(float x, float y, float z) => EulerZXY(new float3(x, y, z));
        [MethodImpl(MethodImplOptions.AggressiveInlining)] public static float4x4 EulerZYX(float x, float y, float z) => EulerZYX(new float3(x, y, z));

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float4x4 Euler(float3 xyz, math.RotationOrder order = math.RotationOrder.Default) =>
            new float4x4(float3x3.Euler(xyz, order), float3.zero);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float4x4 Euler(float x, float y, float z, math.RotationOrder order = math.RotationOrder.Default) =>
            new float4x4(float3x3.Euler(x, y, z, order), float3.zero);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float4x4 Scale(float s) => new float4x4(
            s, 0.0f, 0.0f, 0.0f,
            0.0f, s, 0.0f, 0.0f,
            0.0f, 0.0f, s, 0.0f,
            0.0f, 0.0f, 0.0f, 1.0f);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float4x4 Scale(float x, float y, float z) => new float4x4(
            x, 0.0f, 0.0f, 0.0f,
            0.0f, y, 0.0f, 0.0f,
            0.0f, 0.0f, z, 0.0f,
            0.0f, 0.0f, 0.0f, 1.0f);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float4x4 Scale(float3 scales) => Scale(scales.x, scales.y, scales.z);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float4x4 Translate(float3 vector) => new float4x4(
            new float4(1.0f, 0.0f, 0.0f, 0.0f),
            new float4(0.0f, 1.0f, 0.0f, 0.0f),
            new float4(0.0f, 0.0f, 1.0f, 0.0f),
            new float4(vector.x, vector.y, vector.z, 1.0f));

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float4x4 TRS(float3 translation, quaternion rotation, float3 scale)
        {
            float3x3 r = new float3x3(rotation);
            return new float4x4(
                new float4(r.c0 * scale.x, 0.0f),
                new float4(r.c1 * scale.y, 0.0f),
                new float4(r.c2 * scale.z, 0.0f),
                new float4(translation, 1.0f));
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float4x4 LookAt(float3 eye, float3 target, float3 up)
        {
            float3x3 rot = float3x3.LookRotation(target - eye, up);
            return new float4x4(
                new float4(rot.c0, 0.0f),
                new float4(rot.c1, 0.0f),
                new float4(rot.c2, 0.0f),
                new float4(eye, 1.0f));
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float4x4 Ortho(float width, float height, float near, float far)
        {
            float rcpdx = 1.0f / width;
            float rcpdy = 1.0f / height;
            float rcpdz = 1.0f / (far - near);
            return new float4x4(
                2.0f * rcpdx, 0.0f, 0.0f, 0.0f,
                0.0f, 2.0f * rcpdy, 0.0f, 0.0f,
                0.0f, 0.0f, -2.0f * rcpdz, -(far + near) * rcpdz,
                0.0f, 0.0f, 0.0f, 1.0f);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float4x4 OrthoOffCenter(float left, float right, float bottom, float top, float near, float far)
        {
            float rcpdx = 1.0f / (right - left);
            float rcpdy = 1.0f / (top - bottom);
            float rcpdz = 1.0f / (far - near);
            return new float4x4(
                2.0f * rcpdx, 0.0f, 0.0f, -(right + left) * rcpdx,
                0.0f, 2.0f * rcpdy, 0.0f, -(top + bottom) * rcpdy,
                0.0f, 0.0f, -2.0f * rcpdz, -(far + near) * rcpdz,
                0.0f, 0.0f, 0.0f, 1.0f);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float4x4 PerspectiveFov(float verticalFov, float aspect, float near, float far)
        {
            float cotangent = 1.0f / math.tan(verticalFov * 0.5f);
            float rcpdz = 1.0f / (near - far);
            return new float4x4(
                cotangent / aspect, 0.0f, 0.0f, 0.0f,
                0.0f, cotangent, 0.0f, 0.0f,
                0.0f, 0.0f, (far + near) * rcpdz, 2.0f * near * far * rcpdz,
                0.0f, 0.0f, -1.0f, 0.0f);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float4x4 PerspectiveOffCenter(float left, float right, float bottom, float top, float near, float far)
        {
            float rcpdz = 1.0f / (near - far);
            float rcpWidth = 1.0f / (right - left);
            float rcpHeight = 1.0f / (top - bottom);
            return new float4x4(
                2.0f * near * rcpWidth, 0.0f, (left + right) * rcpWidth, 0.0f,
                0.0f, 2.0f * near * rcpHeight, (bottom + top) * rcpHeight, 0.0f,
                0.0f, 0.0f, (far + near) * rcpdz, 2.0f * near * far * rcpdz,
                0.0f, 0.0f, -1.0f, 0.0f);
        }
    }

    public static partial class math
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)] public static float3x3 float3x3(float4x4 f4x4) => new float3x3(f4x4);
        [MethodImpl(MethodImplOptions.AggressiveInlining)] public static float3x3 float3x3(quaternion rotation) => new float3x3(rotation);
        [MethodImpl(MethodImplOptions.AggressiveInlining)] public static float4x4 float4x4(float3x3 rotation, float3 translation) => new float4x4(rotation, translation);
        [MethodImpl(MethodImplOptions.AggressiveInlining)] public static float4x4 float4x4(quaternion rotation, float3 translation) => new float4x4(rotation, translation);
        [MethodImpl(MethodImplOptions.AggressiveInlining)] public static float4x4 float4x4(RigidTransform transform) => new float4x4(transform);

        // Determinants
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int determinant(int2x2 m) => m.c0.x * m.c1.y - m.c0.y * m.c1.x;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float determinant(float2x2 m) => m.c0.x * m.c1.y - m.c0.y * m.c1.x;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double determinant(double2x2 m) => m.c0.x * m.c1.y - m.c0.y * m.c1.x;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int determinant(int3x3 m)
        {
            int3 c0 = m.c0, c1 = m.c1, c2 = m.c2;
            return c0.x * (c1.y * c2.z - c1.z * c2.y)
                 - c1.x * (c0.y * c2.z - c0.z * c2.y)
                 + c2.x * (c0.y * c1.z - c0.z * c1.y);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float determinant(float3x3 m)
        {
            float3 c0 = m.c0, c1 = m.c1, c2 = m.c2;
            return c0.x * (c1.y * c2.z - c1.z * c2.y)
                 - c1.x * (c0.y * c2.z - c0.z * c2.y)
                 + c2.x * (c0.y * c1.z - c0.z * c1.y);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double determinant(double3x3 m)
        {
            double3 c0 = m.c0, c1 = m.c1, c2 = m.c2;
            return c0.x * (c1.y * c2.z - c1.z * c2.y)
                 - c1.x * (c0.y * c2.z - c0.z * c2.y)
                 + c2.x * (c0.y * c1.z - c0.z * c1.y);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int determinant(int4x4 m)
        {
            int4 c0 = m.c0, c1 = m.c1, c2 = m.c2, c3 = m.c3;
            int s0 = c0.x * c1.y - c1.x * c0.y;
            int s1 = c0.x * c2.y - c2.x * c0.y;
            int s2 = c0.x * c3.y - c3.x * c0.y;
            int s3 = c1.x * c2.y - c2.x * c1.y;
            int s4 = c1.x * c3.y - c3.x * c1.y;
            int s5 = c2.x * c3.y - c3.x * c2.y;

            int t5 = c2.z * c3.w - c3.z * c2.w;
            int t4 = c1.z * c3.w - c3.z * c1.w;
            int t3 = c1.z * c2.w - c2.z * c1.w;
            int t2 = c0.z * c3.w - c3.z * c0.w;
            int t1 = c0.z * c2.w - c2.z * c0.w;
            int t0 = c0.z * c1.w - c1.z * c0.w;

            return s0 * t5 - s1 * t4 + s2 * t3 + s3 * t2 - s4 * t1 + s5 * t0;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float determinant(float4x4 m)
        {
            float4 c0 = m.c0, c1 = m.c1, c2 = m.c2, c3 = m.c3;
            float s0 = c0.x * c1.y - c1.x * c0.y;
            float s1 = c0.x * c2.y - c2.x * c0.y;
            float s2 = c0.x * c3.y - c3.x * c0.y;
            float s3 = c1.x * c2.y - c2.x * c1.y;
            float s4 = c1.x * c3.y - c3.x * c1.y;
            float s5 = c2.x * c3.y - c3.x * c2.y;

            float t5 = c2.z * c3.w - c3.z * c2.w;
            float t4 = c1.z * c3.w - c3.z * c1.w;
            float t3 = c1.z * c2.w - c2.z * c1.w;
            float t2 = c0.z * c3.w - c3.z * c0.w;
            float t1 = c0.z * c2.w - c2.z * c0.w;
            float t0 = c0.z * c1.w - c1.z * c0.w;

            return s0 * t5 - s1 * t4 + s2 * t3 + s3 * t2 - s4 * t1 + s5 * t0;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double determinant(double4x4 m)
        {
            double4 c0 = m.c0, c1 = m.c1, c2 = m.c2, c3 = m.c3;
            double s0 = c0.x * c1.y - c1.x * c0.y;
            double s1 = c0.x * c2.y - c2.x * c0.y;
            double s2 = c0.x * c3.y - c3.x * c0.y;
            double s3 = c1.x * c2.y - c2.x * c1.y;
            double s4 = c1.x * c3.y - c3.x * c1.y;
            double s5 = c2.x * c3.y - c3.x * c2.y;

            double t5 = c2.z * c3.w - c3.z * c2.w;
            double t4 = c1.z * c3.w - c3.z * c1.w;
            double t3 = c1.z * c2.w - c2.z * c1.w;
            double t2 = c0.z * c3.w - c3.z * c0.w;
            double t1 = c0.z * c2.w - c2.z * c0.w;
            double t0 = c0.z * c1.w - c1.z * c0.w;

            return s0 * t5 - s1 * t4 + s2 * t3 + s3 * t2 - s4 * t1 + s5 * t0;
        }

        // Exact inverses
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float2x2 inverse(float2x2 m)
        {
            float invDet = 1.0f / (m.c0.x * m.c1.y - m.c0.y * m.c1.x);
            return new float2x2(m.c1.y * invDet, -m.c1.x * invDet, -m.c0.y * invDet, m.c0.x * invDet);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double2x2 inverse(double2x2 m)
        {
            double invDet = 1.0 / (m.c0.x * m.c1.y - m.c0.y * m.c1.x);
            return new double2x2(m.c1.y * invDet, -m.c1.x * invDet, -m.c0.y * invDet, m.c0.x * invDet);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float3x3 inverse(float3x3 m)
        {
            float3 c0 = m.c0, c1 = m.c1, c2 = m.c2;
            float3 t0 = cross(c1, c2);
            float3 t1 = cross(c2, c0);
            float3 t2 = cross(c0, c1);
            float invDet = 1.0f / dot(c0, t0);
            return new float3x3(
                new float3(t0.x, t1.x, t2.x) * invDet,
                new float3(t0.y, t1.y, t2.y) * invDet,
                new float3(t0.z, t1.z, t2.z) * invDet);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double3x3 inverse(double3x3 m)
        {
            double3 c0 = m.c0, c1 = m.c1, c2 = m.c2;
            double3 t0 = cross(c1, c2);
            double3 t1 = cross(c2, c0);
            double3 t2 = cross(c0, c1);
            double invDet = 1.0 / dot(c0, t0);
            return new double3x3(
                new double3(t0.x, t1.x, t2.x) * invDet,
                new double3(t0.y, t1.y, t2.y) * invDet,
                new double3(t0.z, t1.z, t2.z) * invDet);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float4x4 inverse(float4x4 m)
        {
            float4 c0 = m.c0, c1 = m.c1, c2 = m.c2, c3 = m.c3;
            float s0 = c0.x * c1.y - c1.x * c0.y;
            float s1 = c0.x * c2.y - c2.x * c0.y;
            float s2 = c0.x * c3.y - c3.x * c0.y;
            float s3 = c1.x * c2.y - c2.x * c1.y;
            float s4 = c1.x * c3.y - c3.x * c1.y;
            float s5 = c2.x * c3.y - c3.x * c2.y;

            float t5 = c2.z * c3.w - c3.z * c2.w;
            float t4 = c1.z * c3.w - c3.z * c1.w;
            float t3 = c1.z * c2.w - c2.z * c1.w;
            float t2 = c0.z * c3.w - c3.z * c0.w;
            float t1 = c0.z * c2.w - c2.z * c0.w;
            float t0 = c0.z * c1.w - c1.z * c0.w;

            float invDet = 1.0f / (s0 * t5 - s1 * t4 + s2 * t3 + s3 * t2 - s4 * t1 + s5 * t0);

            return new float4x4(
                new float4(
                    (c1.y * t5 - c2.y * t4 + c3.y * t3) * invDet,
                    (-c0.y * t5 + c2.y * t2 - c3.y * t1) * invDet,
                    (c0.y * t4 - c1.y * t2 + c3.y * t0) * invDet,
                    (-c0.y * t3 + c1.y * t1 - c2.y * t0) * invDet),
                new float4(
                    (-c1.x * t5 + c2.x * t4 - c3.x * t3) * invDet,
                    (c0.x * t5 - c2.x * t2 + c3.x * t1) * invDet,
                    (-c0.x * t4 + c1.x * t2 - c3.x * t0) * invDet,
                    (c0.x * t3 - c1.x * t1 + c2.x * t0) * invDet),
                new float4(
                    (c1.w * s5 - c2.w * s4 + c3.w * s3) * invDet,
                    (-c0.w * s5 + c2.w * s2 - c3.w * s1) * invDet,
                    (c0.w * s4 - c1.w * s2 + c3.w * s0) * invDet,
                    (-c0.w * s3 + c1.w * s1 - c2.w * s0) * invDet),
                new float4(
                    (-c1.z * s5 + c2.z * s4 - c3.z * s3) * invDet,
                    (c0.z * s5 - c2.z * s2 + c3.z * s1) * invDet,
                    (-c0.z * s4 + c1.z * s2 - c3.z * s0) * invDet,
                    (c0.z * s3 - c1.z * s1 + c2.z * s0) * invDet));
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double4x4 inverse(double4x4 m)
        {
            double4 c0 = m.c0, c1 = m.c1, c2 = m.c2, c3 = m.c3;
            double s0 = c0.x * c1.y - c1.x * c0.y;
            double s1 = c0.x * c2.y - c2.x * c0.y;
            double s2 = c0.x * c3.y - c3.x * c0.y;
            double s3 = c1.x * c2.y - c2.x * c1.y;
            double s4 = c1.x * c3.y - c3.x * c1.y;
            double s5 = c2.x * c3.y - c3.x * c2.y;

            double t5 = c2.z * c3.w - c3.z * c2.w;
            double t4 = c1.z * c3.w - c3.z * c1.w;
            double t3 = c1.z * c2.w - c2.z * c1.w;
            double t2 = c0.z * c3.w - c3.z * c0.w;
            double t1 = c0.z * c2.w - c2.z * c0.w;
            double t0 = c0.z * c1.w - c1.z * c0.w;

            double invDet = 1.0 / (s0 * t5 - s1 * t4 + s2 * t3 + s3 * t2 - s4 * t1 + s5 * t0);

            return new double4x4(
                new double4(
                    (c1.y * t5 - c2.y * t4 + c3.y * t3) * invDet,
                    (-c0.y * t5 + c2.y * t2 - c3.y * t1) * invDet,
                    (c0.y * t4 - c1.y * t2 + c3.y * t0) * invDet,
                    (-c0.y * t3 + c1.y * t1 - c2.y * t0) * invDet),
                new double4(
                    (-c1.x * t5 + c2.x * t4 - c3.x * t3) * invDet,
                    (c0.x * t5 - c2.x * t2 + c3.x * t1) * invDet,
                    (-c0.x * t4 + c1.x * t2 - c3.x * t0) * invDet,
                    (c0.x * t3 - c1.x * t1 + c2.x * t0) * invDet),
                new double4(
                    (c1.w * s5 - c2.w * s4 + c3.w * s3) * invDet,
                    (-c0.w * s5 + c2.w * s2 - c3.w * s1) * invDet,
                    (c0.w * s4 - c1.w * s2 + c3.w * s0) * invDet,
                    (-c0.w * s3 + c1.w * s1 - c2.w * s0) * invDet),
                new double4(
                    (-c1.z * s5 + c2.z * s4 - c3.z * s3) * invDet,
                    (c0.z * s5 - c2.z * s2 + c3.z * s1) * invDet,
                    (-c0.z * s4 + c1.z * s2 - c3.z * s0) * invDet,
                    (c0.z * s3 - c1.z * s1 + c2.z * s0) * invDet));
        }

        // Fast rigid-body inverse (orthonormal upper 3x3)
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float3x4 fastinverse(float3x4 m)
        {
            float3 c0 = m.c0, c1 = m.c1, c2 = m.c2, pos = m.c3;
            float3 r0 = new float3(c0.x, c1.x, c2.x);
            float3 r1 = new float3(c0.y, c1.y, c2.y);
            float3 r2 = new float3(c0.z, c1.z, c2.z);
            float3 invPos = -(r0 * pos.x + r1 * pos.y + r2 * pos.z);
            return new float3x4(r0, r1, r2, invPos);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double3x4 fastinverse(double3x4 m)
        {
            double3 c0 = m.c0, c1 = m.c1, c2 = m.c2, pos = m.c3;
            double3 r0 = new double3(c0.x, c1.x, c2.x);
            double3 r1 = new double3(c0.y, c1.y, c2.y);
            double3 r2 = new double3(c0.z, c1.z, c2.z);
            double3 invPos = -(r0 * pos.x + r1 * pos.y + r2 * pos.z);
            return new double3x4(r0, r1, r2, invPos);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float4x4 fastinverse(float4x4 m)
        {
            float3 c0 = m.c0.xyz, c1 = m.c1.xyz, c2 = m.c2.xyz, pos = m.c3.xyz;
            float3 r0 = new float3(c0.x, c1.x, c2.x);
            float3 r1 = new float3(c0.y, c1.y, c2.y);
            float3 r2 = new float3(c0.z, c1.z, c2.z);
            float3 invPos = -(r0 * pos.x + r1 * pos.y + r2 * pos.z);
            return new float4x4(
                new float4(r0, 0.0f),
                new float4(r1, 0.0f),
                new float4(r2, 0.0f),
                new float4(invPos, 1.0f));
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double4x4 fastinverse(double4x4 m)
        {
            double3 c0 = m.c0.xyz, c1 = m.c1.xyz, c2 = m.c2.xyz, pos = m.c3.xyz;
            double3 r0 = new double3(c0.x, c1.x, c2.x);
            double3 r1 = new double3(c0.y, c1.y, c2.y);
            double3 r2 = new double3(c0.z, c1.z, c2.z);
            double3 invPos = -(r0 * pos.x + r1 * pos.y + r2 * pos.z);
            return new double4x4(
                new double4(r0, 0.0),
                new double4(r1, 0.0),
                new double4(r2, 0.0),
                new double4(invPos, 1.0));
        }

        // Transform / Rotate helpers
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float3 transform(float4x4 a, float3 b) =>
            a.c0.xyz * b.x + a.c1.xyz * b.y + a.c2.xyz * b.z + a.c3.xyz;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double3 transform(double4x4 a, double3 b) =>
            a.c0.xyz * b.x + a.c1.xyz * b.y + a.c2.xyz * b.z + a.c3.xyz;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float3 rotate(float4x4 a, float3 b) =>
            a.c0.xyz * b.x + a.c1.xyz * b.y + a.c2.xyz * b.z;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double3 rotate(double4x4 a, double3 b) =>
            a.c0.xyz * b.x + a.c1.xyz * b.y + a.c2.xyz * b.z;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float3x3 orthonormalize(float3x3 i)
        {
            float3 u = normalize(i.c0);
            float3 v = normalize(i.c1 - dot(i.c1, u) * u);
            float3 w = cross(u, v);
            return new float3x3(u, v, w);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float3x3 mulScale(float3x3 m, float3 s) =>
            new float3x3(m.c0 * s.x, m.c1 * s.y, m.c2 * s.z);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float3x3 scaleMul(float3 s, float3x3 m) =>
            new float3x3(m.c0 * s, m.c1 * s, m.c2 * s);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float3x3 pseudoinverse(float3x3 m) => svd.svdInverse(m);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static quaternion rotation(float3x3 m) => svd.svdRotation(m);
    }
}
