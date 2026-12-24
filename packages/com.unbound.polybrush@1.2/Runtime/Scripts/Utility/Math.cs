// MIT License - Copyright (c) 2026 Unbound Engine Contributors

using System;
using System.Collections.Generic;
using UnityEngine;

namespace UnityEngine.Polybrush
{
    public static class Math
    {
        public const float phi = 1.618033988749895f;

        public static float SqrDistance(Vector3 a, Vector3 b)
        {
            float dx = b.x - a.x;
            float dy = b.y - a.y;
            float dz = b.z - a.z;
            return dx * dx + dy * dy + dz * dz;
        }

        public static float TriangleArea(Vector3 x, Vector3 y, Vector3 z)
        {
            float abx = y.x - x.x;
            float aby = y.y - x.y;
            float abz = y.z - x.z;

            float acx = z.x - x.x;
            float acy = z.y - x.y;
            float acz = z.z - x.z;

            float cx = aby * acz - abz * acy;
            float cy = abz * acx - abx * acz;
            float cz = abx * acy - aby * acx;

            return 0.5f * Mathf.Sqrt(cx * cx + cy * cy + cz * cz);
        }

        public static Vector2 ScaleAroundPoint(this Vector2 v, Vector2 origin, Vector2 scale)
        {
            return new Vector2(
                origin.x + (v.x - origin.x) * scale.x,
                origin.y + (v.y - origin.y) * scale.y);
        }

        public static Vector2 ReflectPoint(Vector2 point, Vector2 lineStart, Vector2 lineEnd)
        {
            float dx = lineEnd.x - lineStart.x;
            float dy = lineEnd.y - lineStart.y;
            float lenSq = dx * dx + dy * dy;
            if (lenSq <= 1e-12f)
                return point;

            float t = ((point.x - lineStart.x) * dx + (point.y - lineStart.y) * dy) / lenSq;
            float projX = lineStart.x + t * dx;
            float projY = lineStart.y + t * dy;
            return new Vector2(2f * projX - point.x, 2f * projY - point.y);
        }

        public static float DistancePointLineSegment(Vector2 point, Vector2 lineStart, Vector2 lineEnd)
        {
            float dx = lineEnd.x - lineStart.x;
            float dy = lineEnd.y - lineStart.y;
            float lenSq = dx * dx + dy * dy;
            if (lenSq <= 0f)
            {
                float px = point.x - lineStart.x;
                float py = point.y - lineStart.y;
                return Mathf.Sqrt(px * px + py * py);
            }

            float t = ((point.x - lineStart.x) * dx + (point.y - lineStart.y) * dy) / lenSq;
            if (t < 0f) t = 0f;
            else if (t > 1f) t = 1f;

            float cx = lineStart.x + t * dx - point.x;
            float cy = lineStart.y + t * dy - point.y;
            return Mathf.Sqrt(cx * cx + cy * cy);
        }

        public static float DistancePointLineSegment(Vector3 point, Vector3 lineStart, Vector3 lineEnd)
        {
            float dx = lineEnd.x - lineStart.x;
            float dy = lineEnd.y - lineStart.y;
            float dz = lineEnd.z - lineStart.z;
            float lenSq = dx * dx + dy * dy + dz * dz;
            if (lenSq <= 0f)
            {
                float px = point.x - lineStart.x;
                float py = point.y - lineStart.y;
                float pz = point.z - lineStart.z;
                return Mathf.Sqrt(px * px + py * py + pz * pz);
            }

            float t = ((point.x - lineStart.x) * dx + (point.y - lineStart.y) * dy + (point.z - lineStart.z) * dz) / lenSq;
            if (t < 0f) t = 0f;
            else if (t > 1f) t = 1f;

            float cx = lineStart.x + t * dx - point.x;
            float cy = lineStart.y + t * dy - point.y;
            float cz = lineStart.z + t * dz - point.z;
            return Mathf.Sqrt(cx * cx + cy * cy + cz * cz);
        }

        public static Vector3 GetNearestPointRayRay(Ray a, Ray b)
        {
            Vector3 u = a.direction;
            Vector3 v = b.direction;
            Vector3 w = a.origin - b.origin;

            float aDot = Vector3.Dot(u, u);
            float bDot = Vector3.Dot(u, v);
            float cDot = Vector3.Dot(v, v);
            float denom = aDot * cDot - bDot * bDot;

            if (Mathf.Abs(denom) <= 1e-6f || Mathf.Abs(bDot) <= Mathf.Epsilon)
                return a.origin;

            float dDot = Vector3.Dot(u, w);
            float eDot = Vector3.Dot(v, w);
            float s = (bDot * eDot - cDot * dDot) / denom;
            return a.origin + u * s;
        }

        public static bool RayIntersectsTriangle(
            Ray InRay,
            Vector3 InTriangleA,
            Vector3 InTriangleB,
            Vector3 InTriangleC,
            out float OutDistance,
            out Vector3 OutPoint)
        {
            OutDistance = 0f;
            OutPoint = Vector3.zero;

            Vector3 e1 = InTriangleB - InTriangleA;
            Vector3 e2 = InTriangleC - InTriangleA;
            Vector3 dir = InRay.direction;

            Vector3 p = Vector3.Cross(dir, e2);
            float det = Vector3.Dot(e1, p);

            if (det > -Mathf.Epsilon && det < Mathf.Epsilon)
                return false;

            float invDet = 1f / det;
            Vector3 tVec = InRay.origin - InTriangleA;
            float u = Vector3.Dot(tVec, p) * invDet;
            if (u < 0f || u > 1f)
                return false;

            Vector3 q = Vector3.Cross(tVec, e1);
            float v = Vector3.Dot(dir, q) * invDet;
            if (v < 0f || u + v > 1f)
                return false;

            float dist = Vector3.Dot(e2, q) * invDet;
            if (dist > Mathf.Epsilon)
            {
                OutDistance = dist;
                OutPoint = InRay.origin + dir * dist;
                return true;
            }

            return false;
        }

        public static float Secant(float x)
        {
            return 1f / Mathf.Cos(x);
        }

        public static Vector3 Normal(Vector3 p0, Vector3 p1, Vector3 p2)
        {
            float e1x = p1.x - p0.x;
            float e1y = p1.y - p0.y;
            float e1z = p1.z - p0.z;

            float e2x = p2.x - p0.x;
            float e2y = p2.y - p0.y;
            float e2z = p2.z - p0.z;

            float nx = e1y * e2z - e1z * e2y;
            float ny = e1z * e2x - e1x * e2z;
            float nz = e1x * e2y - e1y * e2x;

            float sqrMag = nx * nx + ny * ny + nz * nz;
            if (sqrMag <= 1e-12f)
                return Vector3.zero;

            float inv = 1f / Mathf.Sqrt(sqrMag);
            return new Vector3(nx * inv, ny * inv, nz * inv);
        }

        internal static Vector3 Normal(Vector3[] vertices, int i0, int i1, int i2)
        {
            return Normal(vertices[i0], vertices[i1], vertices[i2]);
        }

        public static Vector2 Average(IList<Vector2> array, IList<int> indexes = null)
        {
            if (array == null)
                throw new ArgumentNullException(nameof(array));

            float x = 0f, y = 0f;
            int count = indexes != null ? indexes.Count : array.Count;
            if (count == 0)
                return Vector2.zero;

            if (indexes != null)
            {
                for (int i = 0; i < count; i++)
                {
                    Vector2 item = array[indexes[i]];
                    x += item.x;
                    y += item.y;
                }
            }
            else
            {
                for (int i = 0; i < count; i++)
                {
                    Vector2 item = array[i];
                    x += item.x;
                    y += item.y;
                }
            }

            float inv = 1f / count;
            return new Vector2(x * inv, y * inv);
        }

        public static Vector3 Average(IList<Vector3> array, IList<int> indexes = null)
        {
            if (array == null)
                throw new ArgumentNullException(nameof(array));

            float x = 0f, y = 0f, z = 0f;
            int count = indexes != null ? indexes.Count : array.Count;
            if (count == 0)
                return Vector3.zero;

            if (indexes != null)
            {
                for (int i = 0; i < count; i++)
                {
                    Vector3 item = array[indexes[i]];
                    x += item.x;
                    y += item.y;
                    z += item.z;
                }
            }
            else
            {
                for (int i = 0; i < count; i++)
                {
                    Vector3 item = array[i];
                    x += item.x;
                    y += item.y;
                    z += item.z;
                }
            }

            float inv = 1f / count;
            return new Vector3(x * inv, y * inv, z * inv);
        }

        public static Vector4 Average(IList<Vector4> v, IList<int> indexes = null)
        {
            if (v == null)
                throw new ArgumentNullException(nameof(v));

            float x = 0f, y = 0f, z = 0f, w = 0f;
            int count = indexes != null ? indexes.Count : v.Count;
            if (count == 0)
                return Vector4.zero;

            if (indexes != null)
            {
                for (int i = 0; i < count; i++)
                {
                    Vector4 item = v[indexes[i]];
                    x += item.x;
                    y += item.y;
                    z += item.z;
                    w += item.w;
                }
            }
            else
            {
                for (int i = 0; i < count; i++)
                {
                    Vector4 item = v[i];
                    x += item.x;
                    y += item.y;
                    z += item.z;
                    w += item.w;
                }
            }

            float inv = 1f / count;
            return new Vector4(x * inv, y * inv, z * inv, w * inv);
        }

        public static int Clamp(int value, int lowerBound, int upperBound)
        {
            if (value < lowerBound)
                return lowerBound;
            if (value > upperBound)
                return upperBound;
            return value;
        }
    }
}
