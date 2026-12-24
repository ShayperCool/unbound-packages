// Clean-room implementation for com.unbound.mathematics (1.3 compatible).
using System;
using System.Runtime.CompilerServices;
using Unity.IL2CPP.CompilerServices;

namespace Unity.Mathematics
{
    [Serializable]
    [Il2CppEagerStaticClassConstruction]
    public partial struct quaternion : IEquatable<quaternion>, IFormattable
    {
        public float4 value;

        public static readonly quaternion identity = new quaternion(0.0f, 0.0f, 0.0f, 1.0f);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static implicit operator quaternion(float4 v) => new quaternion(v);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public quaternion(float x, float y, float z, float w)
        {
            value.x = x;
            value.y = y;
            value.z = z;
            value.w = w;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public quaternion(float4 value)
        {
            this.value = value;
        }

        /// <summary>Constructs a unit quaternion from an orthonormal 3x3 rotation matrix (Shepperd's method).</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public quaternion(float3x3 m)
        {
            float3 u = m.c0;
            float3 v = m.c1;
            float3 w = m.c2;

            float trace = u.x + v.y + w.z;
            if (trace > 0.0f)
            {
                float s = math.sqrt(trace + 1.0f) * 2.0f;
                float invS = 1.0f / s;
                value = new float4((v.z - w.y) * invS, (w.x - u.z) * invS, (u.y - v.x) * invS, 0.25f * s);
            }
            else if (u.x > v.y && u.x > w.z)
            {
                float s = math.sqrt(1.0f + u.x - v.y - w.z) * 2.0f;
                float invS = 1.0f / s;
                value = new float4(0.25f * s, (v.x + u.y) * invS, (w.x + u.z) * invS, (v.z - w.y) * invS);
            }
            else if (v.y > w.z)
            {
                float s = math.sqrt(1.0f + v.y - u.x - w.z) * 2.0f;
                float invS = 1.0f / s;
                value = new float4((v.x + u.y) * invS, 0.25f * s, (w.y + v.z) * invS, (w.x - u.z) * invS);
            }
            else
            {
                float s = math.sqrt(1.0f + w.z - u.x - v.y) * 2.0f;
                float invS = 1.0f / s;
                value = new float4((w.x + u.z) * invS, (w.y + v.z) * invS, 0.25f * s, (u.y - v.x) * invS);
            }
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public quaternion(float4x4 m)
            : this(new float3x3(m.c0.xyz, m.c1.xyz, m.c2.xyz))
        {
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static quaternion AxisAngle(float3 axis, float angle)
        {
            math.sincos(0.5f * angle, out float sina, out float cosa);
            return new quaternion(new float4(axis * sina, cosa));
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static quaternion RotateX(float angle)
        {
            math.sincos(0.5f * angle, out float s, out float c);
            return new quaternion(s, 0.0f, 0.0f, c);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static quaternion RotateY(float angle)
        {
            math.sincos(0.5f * angle, out float s, out float c);
            return new quaternion(0.0f, s, 0.0f, c);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static quaternion RotateZ(float angle)
        {
            math.sincos(0.5f * angle, out float s, out float c);
            return new quaternion(0.0f, 0.0f, s, c);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static quaternion EulerXYZ(float3 xyz)
        {
            math.sincos(0.5f * xyz, out float3 s, out float3 c);
            return new quaternion(
                s.x * c.y * c.z - c.x * s.y * s.z,
                c.x * s.y * c.z + s.x * c.y * s.z,
                c.x * c.y * s.z - s.x * s.y * c.z,
                c.x * c.y * c.z + s.x * s.y * s.z);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static quaternion EulerXZY(float3 xyz)
        {
            math.sincos(0.5f * xyz, out float3 s, out float3 c);
            return new quaternion(
                s.x * c.y * c.z + c.x * s.y * s.z,
                c.x * s.y * c.z + s.x * c.y * s.z,
                c.x * c.y * s.z - s.x * s.y * c.z,
                c.x * c.y * c.z - s.x * s.y * s.z);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static quaternion EulerYXZ(float3 xyz)
        {
            math.sincos(0.5f * xyz, out float3 s, out float3 c);
            return new quaternion(
                s.x * c.y * c.z - c.x * s.y * s.z,
                c.x * s.y * c.z + s.x * c.y * s.z,
                c.x * c.y * s.z + s.x * s.y * c.z,
                c.x * c.y * c.z - s.x * s.y * s.z);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static quaternion EulerYZX(float3 xyz)
        {
            math.sincos(0.5f * xyz, out float3 s, out float3 c);
            return new quaternion(
                s.x * c.y * c.z - c.x * s.y * s.z,
                c.x * s.y * c.z - s.x * c.y * s.z,
                c.x * c.y * s.z + s.x * s.y * c.z,
                c.x * c.y * c.z + s.x * s.y * s.z);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static quaternion EulerZXY(float3 xyz)
        {
            math.sincos(0.5f * xyz, out float3 s, out float3 c);
            return new quaternion(
                s.x * c.y * c.z + c.x * s.y * s.z,
                c.x * s.y * c.z - s.x * c.y * s.z,
                c.x * c.y * s.z - s.x * s.y * c.z,
                c.x * c.y * c.z + s.x * s.y * s.z);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static quaternion EulerZYX(float3 xyz)
        {
            math.sincos(0.5f * xyz, out float3 s, out float3 c);
            return new quaternion(
                s.x * c.y * c.z + c.x * s.y * s.z,
                c.x * s.y * c.z - s.x * c.y * s.z,
                c.x * c.y * s.z + s.x * s.y * c.z,
                c.x * c.y * c.z - s.x * s.y * s.z);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)] public static quaternion EulerXYZ(float x, float y, float z) => EulerXYZ(new float3(x, y, z));
        [MethodImpl(MethodImplOptions.AggressiveInlining)] public static quaternion EulerXZY(float x, float y, float z) => EulerXZY(new float3(x, y, z));
        [MethodImpl(MethodImplOptions.AggressiveInlining)] public static quaternion EulerYXZ(float x, float y, float z) => EulerYXZ(new float3(x, y, z));
        [MethodImpl(MethodImplOptions.AggressiveInlining)] public static quaternion EulerYZX(float x, float y, float z) => EulerYZX(new float3(x, y, z));
        [MethodImpl(MethodImplOptions.AggressiveInlining)] public static quaternion EulerZXY(float x, float y, float z) => EulerZXY(new float3(x, y, z));
        [MethodImpl(MethodImplOptions.AggressiveInlining)] public static quaternion EulerZYX(float x, float y, float z) => EulerZYX(new float3(x, y, z));

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static quaternion Euler(float3 xyz, math.RotationOrder order = math.RotationOrder.Default)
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
        public static quaternion Euler(float x, float y, float z, math.RotationOrder order = math.RotationOrder.Default) =>
            Euler(new float3(x, y, z), order);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static quaternion LookRotation(float3 forward, float3 up)
        {
            float3 z = math.normalize(forward);
            float3 x = math.normalize(math.cross(up, z));
            float3 y = math.cross(z, x);
            return new quaternion(new float3x3(x, y, z));
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static quaternion LookRotationSafe(float3 forward, float3 up)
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
            quaternion q = new quaternion(new float3x3(x, y, z));
            return math.normalizesafe(q);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool Equals(quaternion x) => value.Equals(x.value);

        public override bool Equals(object x) => x is quaternion converted && Equals(converted);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public override int GetHashCode() => (int)math.hash(this);

        public override string ToString() => string.Format("quaternion({0}f, {1}f, {2}f, {3}f)", value.x, value.y, value.z, value.w);

        public string ToString(string format, IFormatProvider formatProvider) =>
            string.Format("quaternion({0}f, {1}f, {2}f, {3}f)",
                value.x.ToString(format, formatProvider),
                value.y.ToString(format, formatProvider),
                value.z.ToString(format, formatProvider),
                value.w.ToString(format, formatProvider));
    }

    public static partial class math
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)] public static quaternion quaternion(float x, float y, float z, float w) => new quaternion(x, y, z, w);
        [MethodImpl(MethodImplOptions.AggressiveInlining)] public static quaternion quaternion(float4 value) => new quaternion(value);
        [MethodImpl(MethodImplOptions.AggressiveInlining)] public static quaternion quaternion(float3x3 m) => new quaternion(m);
        [MethodImpl(MethodImplOptions.AggressiveInlining)] public static quaternion quaternion(float4x4 m) => new quaternion(m);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static quaternion conjugate(quaternion q) => new quaternion(new float4(-q.value.xyz, q.value.w));

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static quaternion inverse(quaternion q)
        {
            float4 x = q.value;
            return new quaternion(rcp(dot(x, x)) * new float4(-x.xyz, x.w));
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)] public static float dot(quaternion a, quaternion b) => dot(a.value, b.value);
        [MethodImpl(MethodImplOptions.AggressiveInlining)] public static float length(quaternion q) => sqrt(dot(q.value, q.value));
        [MethodImpl(MethodImplOptions.AggressiveInlining)] public static float lengthsq(quaternion q) => dot(q.value, q.value);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static quaternion normalize(quaternion q)
        {
            float4 x = q.value;
            return new quaternion(rsqrt(dot(x, x)) * x);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static quaternion normalizesafe(quaternion q)
        {
            float4 x = q.value;
            float len = dot(x, x);
            return new quaternion(select(Unity.Mathematics.quaternion.identity.value, x * rsqrt(len), len > FLT_MIN_NORMAL));
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static quaternion normalizesafe(quaternion q, quaternion defaultvalue)
        {
            float4 x = q.value;
            float len = dot(x, x);
            return new quaternion(select(defaultvalue.value, x * rsqrt(len), len > FLT_MIN_NORMAL));
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static quaternion unitexp(quaternion q)
        {
            float v_len_sq = dot(q.value.xyz, q.value.xyz);
            if (v_len_sq > FLT_MIN_NORMAL)
            {
                float v_rcp_len = rsqrt(v_len_sq);
                float v_len = v_len_sq * v_rcp_len;
                sincos(v_len, out float sin_v_len, out float cos_v_len);
                return new quaternion(new float4(q.value.xyz * (v_rcp_len * sin_v_len), cos_v_len));
            }
            return new quaternion(new float4(q.value.xyz, 1.0f));
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static quaternion exp(quaternion q)
        {
            float v_len_sq = dot(q.value.xyz, q.value.xyz);
            float ew = exp(q.value.w);
            if (v_len_sq > FLT_MIN_NORMAL)
            {
                float v_rcp_len = rsqrt(v_len_sq);
                float v_len = v_len_sq * v_rcp_len;
                sincos(v_len, out float sin_v_len, out float cos_v_len);
                return new quaternion(new float4(q.value.xyz * (v_rcp_len * sin_v_len), cos_v_len) * ew);
            }
            return new quaternion(new float4(q.value.xyz * ew, ew));
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static quaternion unitlog(quaternion q)
        {
            float v_len_sq = dot(q.value.xyz, q.value.xyz);
            if (v_len_sq > FLT_MIN_NORMAL)
            {
                float v_rcp_len = rsqrt(v_len_sq);
                float v_len = v_len_sq * v_rcp_len;
                float s = atan2(v_len, q.value.w) * v_rcp_len;
                return new quaternion(new float4(q.value.xyz * s, 0.0f));
            }
            return new quaternion(0.0f, 0.0f, 0.0f, 0.0f);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static quaternion log(quaternion q)
        {
            float v_len_sq = dot(q.value.xyz, q.value.xyz);
            float q_len_sq = v_len_sq + q.value.w * q.value.w;
            float logLen = 0.5f * log(q_len_sq);
            if (v_len_sq > FLT_MIN_NORMAL)
            {
                float v_rcp_len = rsqrt(v_len_sq);
                float v_len = v_len_sq * v_rcp_len;
                float s = atan2(v_len, q.value.w) * v_rcp_len;
                return new quaternion(new float4(q.value.xyz * s, logLen));
            }
            return new quaternion(0.0f, 0.0f, 0.0f, logLen);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static quaternion mul(quaternion a, quaternion b)
        {
            float4 av = a.value;
            float4 bv = b.value;
            return new quaternion(
                av.w * bv.x + av.x * bv.w + av.y * bv.z - av.z * bv.y,
                av.w * bv.y - av.x * bv.z + av.y * bv.w + av.z * bv.x,
                av.w * bv.z + av.x * bv.y - av.y * bv.x + av.z * bv.w,
                av.w * bv.w - av.x * bv.x - av.y * bv.y - av.z * bv.z);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float3 mul(quaternion q, float3 v)
        {
            float3 t = 2.0f * cross(q.value.xyz, v);
            return v + q.value.w * t + cross(q.value.xyz, t);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float3 rotate(quaternion q, float3 v) => mul(q, v);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static quaternion nlerp(quaternion q1, quaternion q2, float t)
        {
            float dt = dot(q1, q2);
            if (dt < 0.0f)
            {
                q2.value = -q2.value;
            }
            return normalize(new quaternion(lerp(q1.value, q2.value, t)));
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static quaternion slerp(quaternion q1, quaternion q2, float t)
        {
            float dt = dot(q1, q2);
            if (dt < 0.0f)
            {
                dt = -dt;
                q2.value = -q2.value;
            }

            if (dt < 0.9995f)
            {
                float theta = acos(dt);
                float invSin = rsqrt(1.0f - dt * dt);
                float w1 = sin(theta * (1.0f - t)) * invSin;
                float w2 = sin(theta * t) * invSin;
                return new quaternion(q1.value * w1 + q2.value * w2);
            }

            return normalize(new quaternion(lerp(q1.value, q2.value, t)));
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float angle(quaternion q1, quaternion q2)
        {
            float d = min(abs(dot(q1, q2)), 1.0f);
            return 2.0f * acos(d);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float3 forward(quaternion q) => mul(q, new float3(0.0f, 0.0f, 1.0f));

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint hash(quaternion q) => hash(q.value);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint4 hashwide(quaternion q) => hashwide(q.value);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float3 EulerXYZ(quaternion q)
        {
            float3x3 m = new float3x3(q);
            float sy = clamp(-m.c0.z, -1.0f, 1.0f);
            float y = asin(sy);
            if (abs(sy) < 0.999999f)
                return new float3(atan2(m.c1.z, m.c2.z), y, atan2(m.c0.y, m.c0.x));
            return new float3(atan2(-m.c2.y, m.c1.y), y, 0.0f);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float3 EulerXZY(quaternion q)
        {
            float3x3 m = new float3x3(q);
            float sz = clamp(m.c0.y, -1.0f, 1.0f);
            float z = asin(sz);
            if (abs(sz) < 0.999999f)
                return new float3(atan2(-m.c2.y, m.c1.y), atan2(-m.c0.z, m.c0.x), z);
            return new float3(atan2(m.c1.z, m.c2.z), 0.0f, z);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float3 EulerYXZ(quaternion q)
        {
            float3x3 m = new float3x3(q);
            float sx = clamp(m.c1.z, -1.0f, 1.0f);
            float x = asin(sx);
            if (abs(sx) < 0.999999f)
                return new float3(x, atan2(-m.c0.z, m.c2.z), atan2(-m.c1.x, m.c1.y));
            return new float3(x, atan2(m.c2.x, m.c0.x), 0.0f);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float3 EulerYZX(quaternion q)
        {
            float3x3 m = new float3x3(q);
            float sz = clamp(-m.c1.x, -1.0f, 1.0f);
            float z = asin(sz);
            if (abs(sz) < 0.999999f)
                return new float3(atan2(m.c1.z, m.c1.y), atan2(m.c2.x, m.c0.x), z);
            return new float3(0.0f, atan2(-m.c0.z, m.c2.z), z);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float3 EulerZXY(quaternion q)
        {
            float3x3 m = new float3x3(q);
            float sx = clamp(-m.c2.y, -1.0f, 1.0f);
            float x = asin(sx);
            if (abs(sx) < 0.999999f)
                return new float3(x, atan2(m.c2.x, m.c2.z), atan2(m.c0.y, m.c1.y));
            return new float3(x, atan2(-m.c0.z, m.c0.x), 0.0f);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float3 EulerZYX(quaternion q)
        {
            float3x3 m = new float3x3(q);
            float sy = clamp(m.c2.x, -1.0f, 1.0f);
            float y = asin(sy);
            if (abs(sy) < 0.999999f)
                return new float3(atan2(-m.c2.y, m.c2.z), y, atan2(-m.c1.x, m.c0.x));
            return new float3(0.0f, y, atan2(m.c0.y, m.c1.y));
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float3 Euler(quaternion q, RotationOrder order = RotationOrder.Default)
        {
            switch (order)
            {
                case RotationOrder.XYZ: return EulerXYZ(q);
                case RotationOrder.XZY: return EulerXZY(q);
                case RotationOrder.YXZ: return EulerYXZ(q);
                case RotationOrder.YZX: return EulerYZX(q);
                case RotationOrder.ZXY: return EulerZXY(q);
                case RotationOrder.ZYX: return EulerZYX(q);
                default: return Unity.Mathematics.float3.zero;
            }
        }
    }
}
