using System;
using UnityEngine;

namespace Unity.Cinemachine
{
    public static partial class UnityVectorExtensions
    {
        public const float Epsilon = 0.0001f;

        public static bool IsNaN(this Vector2 v) => float.IsNaN(v.x) || float.IsNaN(v.y);
        public static bool IsNaN(this Vector3 v) => float.IsNaN(v.x) || float.IsNaN(v.y) || float.IsNaN(v.z);

        public static float ClosestPointOnSegment(this Vector3 p, Vector3 s0, Vector3 s1)
        {
            Vector3 s = s1 - s0;
            float len2 = Vector3.SqrMagnitude(s);
            if (len2 < Epsilon)
                return 0f;
            return Mathf.Clamp01(Vector3.Dot(p - s0, s) / len2);
        }

        public static float ClosestPointOnSegment(this Vector2 p, Vector2 s0, Vector2 s1)
        {
            Vector2 s = s1 - s0;
            float len2 = Vector2.SqrMagnitude(s);
            if (len2 < Epsilon)
                return 0f;
            return Mathf.Clamp01(Vector2.Dot(p - s0, s) / len2);
        }

        public static Vector3 ProjectOntoPlane(this Vector3 vector, Vector3 planeNormal)
        {
            return vector - Vector3.Dot(vector, planeNormal) * planeNormal;
        }

        public static Vector2 SquareNormalize(this Vector2 v)
        {
            float max = Mathf.Max(Mathf.Abs(v.x), Mathf.Abs(v.y));
            return max > Epsilon ? v / max : Vector2.zero;
        }

        public static int FindIntersection(
            in Vector2 p1, in Vector2 p2, in Vector2 q1, in Vector2 q2,
            out Vector2 intersection)
        {
            Vector2 r = p2 - p1;
            Vector2 s = q2 - q1;
            Vector2 qp = q1 - p1;
            float rxs = r.x * s.y - r.y * s.x;
            float qpxr = qp.x * r.y - qp.y * r.x;

            if (Mathf.Abs(rxs) < 1e-6f)
            {
                intersection = Vector2.zero;
                return Mathf.Abs(qpxr) < 1e-6f ? 1 : 0;
            }

            float t = (qp.x * s.y - qp.y * s.x) / rxs;
            float u = qpxr / rxs;
            intersection = p1 + t * r;
            if (t >= 0f && t <= 1f && u >= 0f && u <= 1f)
                return 2;
            return 1;
        }

        public static Vector2 Abs(this Vector2 v) => new Vector2(Mathf.Abs(v.x), Mathf.Abs(v.y));
        public static Vector3 Abs(this Vector3 v) => new Vector3(Mathf.Abs(v.x), Mathf.Abs(v.y), Mathf.Abs(v.z));
        public static bool AlmostZero(this Vector3 v) => v.sqrMagnitude < Epsilon * Epsilon;
        public static bool IsUniform(this Vector2 v) => Mathf.Abs(v.x - v.y) < Epsilon;
        public static bool IsUniform(this Vector3 v) => Mathf.Abs(v.x - v.y) < Epsilon && Mathf.Abs(v.y - v.z) < Epsilon;

        public static float Angle(Vector3 v1, Vector3 v2)
        {
            float m1 = v1.magnitude;
            float m2 = v2.magnitude;
            if (m1 < Epsilon || m2 < Epsilon)
                return 0f;
            Vector3 u1 = v1 / m1;
            Vector3 u2 = v2 / m2;
            if (Vector3.Dot(u1, u2) < 0f)
                return 180f - 2f * Mathf.Asin(Mathf.Min(1f, (u1 + u2).magnitude * 0.5f)) * Mathf.Rad2Deg;
            return 2f * Mathf.Asin(Mathf.Min(1f, (u1 - u2).magnitude * 0.5f)) * Mathf.Rad2Deg;
        }

        public static float SignedAngle(Vector3 v1, Vector3 v2, Vector3 up)
        {
            float angle = Angle(v1, v2);
            float sign = Mathf.Sign(Vector3.Dot(up, Vector3.Cross(v1, v2)));
            return sign < 0f ? -angle : angle;
        }

        public static Quaternion SafeFromToRotation(Vector3 v1, Vector3 v2, Vector3 up)
        {
            Vector3 cross = Vector3.Cross(v1, v2);
            if (cross.AlmostZero())
            {
                if (Vector3.Dot(v1, v2) < 0f)
                {
                    Vector3 axis = up.AlmostZero() ? Vector3.up : up;
                    return Quaternion.AngleAxis(180f, axis);
                }
                return Quaternion.identity;
            }
            return Quaternion.FromToRotation(v1, v2);
        }

        public static Vector3 SlerpWithReferenceUp(Vector3 vA, Vector3 vB, float t, Vector3 up)
        {
            float dA = vA.magnitude;
            float dB = vB.magnitude;
            if (dA < Epsilon || dB < Epsilon)
                return Vector3.Lerp(vA, vB, t);

            Vector3 dirA = vA / dA;
            Vector3 dirB = vB / dB;
            Quaternion qA = Quaternion.LookRotation(dirA, up);
            Quaternion qB = Quaternion.LookRotation(dirB, up);
            Quaternion q = UnityQuaternionExtensions.SlerpWithReferenceUp(qA, qB, t, up);
            return (q * Vector3.forward) * Mathf.Lerp(dA, dB, t);
        }

        public static float NormalizeAngle(float angle)
        {
            angle %= 360f;
            if (angle > 180f) angle -= 360f;
            if (angle < -180f) angle += 360f;
            return angle;
        }
    }
}
