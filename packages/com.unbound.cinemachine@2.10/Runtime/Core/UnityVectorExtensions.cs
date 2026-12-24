// MIT License - Copyright (c) 2026 Unbound Contributors
using System;
using UnityEngine;

namespace Cinemachine.Utility
{
    public static class UnityVectorExtensions
    {
        public const float Epsilon = 0.0001f;

        public static bool IsNaN(this Vector2 v)
        {
            return float.IsNaN(v.x) || float.IsNaN(v.y);
        }

        public static bool IsNaN(this Vector3 v)
        {
            return float.IsNaN(v.x) || float.IsNaN(v.y) || float.IsNaN(v.z);
        }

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
            if (max < Epsilon)
                return Vector2.zero;
            return v / max;
        }

        public static int FindIntersection(in Vector2 p1, in Vector2 p2, in Vector2 q1, in Vector2 q2, out Vector2 intersection)
        {
            Vector2 r = p2 - p1;
            Vector2 s = q2 - q1;
            Vector2 qp = q1 - p1;
            float rxs = r.x * s.y - r.y * s.x;
            float qpxr = qp.x * r.y - qp.y * r.x;

            if (Mathf.Abs(rxs) < 1e-6f)
            {
                intersection = Vector2.positiveInfinity;
                if (Mathf.Abs(qpxr) < 1e-6f)
                {
                    float rr = Vector2.Dot(r, r);
                    if (rr < 1e-6f)
                        return 0;
                    float t0 = Vector2.Dot(qp, r) / rr;
                    float t1 = t0 + Vector2.Dot(s, r) / rr;
                    if ((t0 >= 0f && t0 <= 1f) || (t1 >= 0f && t1 <= 1f) || (t0 < 0f && t1 > 1f) || (t1 < 0f && t0 > 1f))
                    {
                        intersection = p1 + Mathf.Clamp01(t0) * r;
                        return 2;
                    }
                }
                return 0;
            }

            float t = (qp.x * s.y - qp.y * s.x) / rxs;
            float u = qpxr / rxs;
            intersection = p1 + t * r;
            if (t >= 0f && t <= 1f && u >= 0f && u <= 1f)
                return 2;
            return 1;
        }

        public static Vector2 Abs(this Vector2 v)
        {
            return new Vector2(Mathf.Abs(v.x), Mathf.Abs(v.y));
        }

        public static Vector3 Abs(this Vector3 v)
        {
            return new Vector3(Mathf.Abs(v.x), Mathf.Abs(v.y), Mathf.Abs(v.z));
        }

        public static bool IsUniform(this Vector2 v)
        {
            return Math.Abs(v.x - v.y) < Epsilon;
        }

        public static bool IsUniform(this Vector3 v)
        {
            return Math.Abs(v.x - v.y) < Epsilon && Math.Abs(v.x - v.z) < Epsilon;
        }

        public static bool AlmostZero(this Vector3 v)
        {
            return v.sqrMagnitude < Epsilon * Epsilon;
        }

        public static float Angle(Vector3 v1, Vector3 v2)
        {
            v1.Normalize();
            v2.Normalize();
            return Mathf.Atan2((v1 - v2).magnitude, (v1 + v2).magnitude) * 2f * Mathf.Rad2Deg;
        }

        public static float SignedAngle(Vector3 v1, Vector3 v2, Vector3 up)
        {
            float angle = Angle(v1, v2);
            if (Mathf.Sign(Vector3.Dot(up, Vector3.Cross(v1, v2))) < 0f)
                return -angle;
            return angle;
        }

        public static Quaternion SafeFromToRotation(Vector3 v1, Vector3 v2, Vector3 up)
        {
            Vector3 axis = Vector3.Cross(v1, v2);
            if (axis.AlmostZero())
                axis = up;
            if (axis.AlmostZero())
                axis = Vector3.up;
            return Quaternion.AngleAxis(Angle(v1, v2), axis);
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
    }

    public static class UnityQuaternionExtensions
    {
        public static Quaternion SlerpWithReferenceUp(Quaternion qA, Quaternion qB, float t, Vector3 up)
        {
            Vector3 dirA = (qA * Vector3.forward).ProjectOntoPlane(up);
            Vector3 dirB = (qB * Vector3.forward).ProjectOntoPlane(up);
            if (dirA.AlmostZero() || dirB.AlmostZero())
                return Quaternion.Slerp(qA, qB, t);

            Quaternion qBase = Quaternion.LookRotation(dirA, up);
            Quaternion qBaseInv = Quaternion.Inverse(qBase);
            Quaternion qA1 = qBaseInv * qA;
            Quaternion qB1 = qBaseInv * qB;
            Vector3 eA = qA1.eulerAngles;
            Vector3 eB = qB1.eulerAngles;
            return qBase * Quaternion.Euler(
                Mathf.LerpAngle(eA.x, eB.x, t),
                Mathf.LerpAngle(eA.y, eB.y, t),
                Mathf.LerpAngle(eA.z, eB.z, t));
        }

        public static Quaternion Normalized(this Quaternion q)
        {
            Vector4 v = new Vector4(q.x, q.y, q.z, q.w).normalized;
            if (v.sqrMagnitude < UnityVectorExtensions.Epsilon)
                return Quaternion.identity;
            return new Quaternion(v.x, v.y, v.z, v.w);
        }

        public static Vector2 GetCameraRotationToTarget(this Quaternion orient, Vector3 lookAtDir, Vector3 worldUp)
        {
            if (lookAtDir.AlmostZero())
                return Vector2.zero;

            Quaternion worldToLocal = Quaternion.Inverse(orient);
            Vector3 up = worldToLocal * worldUp;
            lookAtDir = worldToLocal * lookAtDir;

            float angleH = 0f;
            Vector3 targetDirH = lookAtDir.ProjectOntoPlane(up);
            if (!targetDirH.AlmostZero())
            {
                Vector3 currentDirH = Vector3.forward.ProjectOntoPlane(up);
                if (currentDirH.AlmostZero())
                {
                    if (Vector3.Dot(Vector3.forward, up) > 0f)
                        currentDirH = Vector3.down.ProjectOntoPlane(up);
                    else
                        currentDirH = Vector3.up.ProjectOntoPlane(up);
                }
                angleH = UnityVectorExtensions.SignedAngle(currentDirH, targetDirH, up);
            }

            Quaternion q = Quaternion.AngleAxis(angleH, up);
            float angleV = UnityVectorExtensions.SignedAngle(
                q * Vector3.forward, lookAtDir, q * Vector3.right);

            return new Vector2(angleV, angleH);
        }

        public static Quaternion ApplyCameraRotation(this Quaternion orient, Vector2 rot, Vector3 worldUp)
        {
            if (rot.sqrMagnitude < 0.0001f)
                return orient;
            Quaternion q = Quaternion.AngleAxis(rot.x, Vector3.right);
            return (Quaternion.AngleAxis(rot.y, worldUp) * orient) * q;
        }
    }

    public static class UnityRectExtensions
    {
        public static Rect Inflated(this Rect r, Vector2 delta)
        {
            return new Rect(
                r.xMin - delta.x,
                r.yMin - delta.y,
                r.width + delta.x * 2f,
                r.height + delta.y * 2f);
        }
    }
}
