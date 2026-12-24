using System;
using System.Collections.Generic;
using UnityEngine;

namespace UnityEngine.ProBuilder
{
    public static class Math
    {
        public const float phi = 1.618033988749895f;
        internal const float k_Epsilon = 0.0001f;

        public static Vector2 Average(IList<Vector2> array, IList<int> indexes = null)
        {
            if (array == null) throw new ArgumentNullException(nameof(array));
            int count = indexes != null ? indexes.Count : array.Count;
            if (count == 0) return Vector2.zero;
            float x = 0f, y = 0f;
            if (indexes != null)
            {
                for (int i = 0; i < count; i++)
                {
                    var v = array[indexes[i]];
                    x += v.x; y += v.y;
                }
            }
            else
            {
                for (int i = 0; i < count; i++)
                {
                    var v = array[i];
                    x += v.x; y += v.y;
                }
            }
            float inv = 1f / count;
            return new Vector2(x * inv, y * inv);
        }

        public static Vector3 Average(IList<Vector3> array, IList<int> indexes = null)
        {
            if (array == null) throw new ArgumentNullException(nameof(array));
            int count = indexes != null ? indexes.Count : array.Count;
            if (count == 0) return Vector3.zero;
            float x = 0f, y = 0f, z = 0f;
            if (indexes != null)
            {
                for (int i = 0; i < count; i++)
                {
                    var v = array[indexes[i]];
                    x += v.x; y += v.y; z += v.z;
                }
            }
            else
            {
                for (int i = 0; i < count; i++)
                {
                    var v = array[i];
                    x += v.x; y += v.y; z += v.z;
                }
            }
            float inv = 1f / count;
            return new Vector3(x * inv, y * inv, z * inv);
        }

        public static Vector4 Average(IList<Vector4> array, IList<int> indexes = null)
        {
            if (array == null) throw new ArgumentNullException(nameof(array));
            int count = indexes != null ? indexes.Count : array.Count;
            if (count == 0) return Vector4.zero;
            float x = 0f, y = 0f, z = 0f, w = 0f;
            if (indexes != null)
            {
                for (int i = 0; i < count; i++)
                {
                    var v = array[indexes[i]];
                    x += v.x; y += v.y; z += v.z; w += v.w;
                }
            }
            else
            {
                for (int i = 0; i < count; i++)
                {
                    var v = array[i];
                    x += v.x; y += v.y; z += v.z; w += v.w;
                }
            }
            float inv = 1f / count;
            return new Vector4(x * inv, y * inv, z * inv, w * inv);
        }

        public static int Clamp(int value, int lowerBound, int upperBound)
        {
            return value < lowerBound ? lowerBound : (value > upperBound ? upperBound : value);
        }

        public static float DistancePointLineSegment(Vector2 point, Vector2 lineStart, Vector2 lineEnd)
        {
            float dx = lineEnd.x - lineStart.x;
            float dy = lineEnd.y - lineStart.y;
            float lenSq = dx * dx + dy * dy;
            if (lenSq < 1e-12f)
                return Vector2.Distance(point, lineStart);
            float t = Mathf.Clamp01(((point.x - lineStart.x) * dx + (point.y - lineStart.y) * dy) / lenSq);
            float px = lineStart.x + t * dx - point.x;
            float py = lineStart.y + t * dy - point.y;
            return Mathf.Sqrt(px * px + py * py);
        }

        public static float DistancePointLineSegment(Vector3 point, Vector3 lineStart, Vector3 lineEnd)
        {
            Vector3 ab = lineEnd - lineStart;
            float lenSq = ab.sqrMagnitude;
            if (lenSq < 1e-12f)
                return Vector3.Distance(point, lineStart);
            float t = Mathf.Clamp01(Vector3.Dot(point - lineStart, ab) / lenSq);
            return Vector3.Distance(point, lineStart + ab * t);
        }

        public static Vector3 GetNearestPointRayRay(Ray a, Ray b)
        {
            Vector3 p1 = a.origin, d1 = a.direction.normalized;
            Vector3 p2 = b.origin, d2 = b.direction.normalized;
            Vector3 r = p1 - p2;
            float dot = Vector3.Dot(d1, d2);
            float denom = 1f - dot * dot;
            if (denom < 1e-6f)
                return p1;
            float t = (dot * Vector3.Dot(d2, r) - Vector3.Dot(d1, r)) / denom;
            return p1 + d1 * t;
        }

        public static Vector3 Normal(Vector3 p0, Vector3 p1, Vector3 p2)
        {
            float ax = p1.x - p0.x, ay = p1.y - p0.y, az = p1.z - p0.z;
            float bx = p2.x - p0.x, by = p2.y - p0.y, bz = p2.z - p0.z;
            float nx = ay * bz - az * by;
            float ny = az * bx - ax * bz;
            float nz = ax * by - ay * bx;
            float lenSq = nx * nx + ny * ny + nz * nz;
            if (lenSq < 1e-12f)
                return Vector3.zero;
            float inv = 1f / Mathf.Sqrt(lenSq);
            return new Vector3(nx * inv, ny * inv, nz * inv);
        }

        public static Vector3 Normal(ProBuilderMesh mesh, Face face)
        {
            if (mesh == null || face == null) return Vector3.zero;
            var pos = mesh.positionsInternal;
            var idx = face.indexesInternal;
            if (pos == null || idx == null || idx.Length < 3) return Vector3.zero;

            if (idx.Length == 3)
                return Normal(pos[idx[0]], pos[idx[1]], pos[idx[2]]);

            Vector3 sum = Vector3.zero;
            for (int i = 0; i + 2 < idx.Length; i += 3)
            {
                Vector3 p0 = pos[idx[i]];
                Vector3 p1 = pos[idx[i + 1]];
                Vector3 p2 = pos[idx[i + 2]];
                sum += Vector3.Cross(p1 - p0, p2 - p0);
            }
            float mag = sum.magnitude;
            return mag > 1e-8f ? sum / mag : Vector3.zero;
        }

        public static Normal NormalTangentBitangent(ProBuilderMesh mesh, Face face)
        {
            if (mesh == null || face == null || face.indexesInternal == null || face.indexesInternal.Length < 3)
                return default;

            var pos = mesh.positionsInternal;
            var idx = face.indexesInternal;
            Vector3 n = Normal(mesh, face);
            if (n.sqrMagnitude < 1e-8f) n = Vector3.up;

            Vector3 t = pos[idx[1]] - pos[idx[0]];
            t = (t - n * Vector3.Dot(n, t));
            if (t.sqrMagnitude < 1e-8f)
            {
                t = Mathf.Abs(n.y) < 0.99f ? Vector3.Cross(Vector3.up, n) : Vector3.Cross(Vector3.right, n);
            }
            t.Normalize();
            Vector3 b = Vector3.Cross(n, t).normalized;
            return new Normal
            {
                normal = n,
                tangent = new Vector4(t.x, t.y, t.z, 1f),
                bitangent = b
            };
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

            // Moller-Trumbore ray-triangle intersection
            const float eps = 1e-7f;
            Vector3 e1 = InTriangleB - InTriangleA;
            Vector3 e2 = InTriangleC - InTriangleA;
            Vector3 p = Vector3.Cross(InRay.direction, e2);
            float det = Vector3.Dot(e1, p);
            if (det > -eps && det < eps)
                return false;

            float invDet = 1f / det;
            Vector3 t = InRay.origin - InTriangleA;
            float u = Vector3.Dot(t, p) * invDet;
            if (u < 0f || u > 1f)
                return false;

            Vector3 q = Vector3.Cross(t, e1);
            float v = Vector3.Dot(InRay.direction, q) * invDet;
            if (v < 0f || u + v > 1f)
                return false;

            float dist = Vector3.Dot(e2, q) * invDet;
            if (dist < eps)
                return false;

            OutDistance = dist;
            OutPoint = InRay.origin + InRay.direction * dist;
            return true;
        }

        public static Vector2 ReflectPoint(Vector2 point, Vector2 lineStart, Vector2 lineEnd)
        {
            Vector2 dir = lineEnd - lineStart;
            float lenSq = dir.sqrMagnitude;
            if (lenSq < 1e-12f) return point;
            float t = Vector2.Dot(point - lineStart, dir) / lenSq;
            Vector2 proj = lineStart + dir * t;
            return proj * 2f - point;
        }

        public static Vector2 ScaleAroundPoint(this Vector2 v, Vector2 origin, Vector2 scale)
        {
            return new Vector2(
                (v.x - origin.x) * scale.x + origin.x,
                (v.y - origin.y) * scale.y + origin.y
            );
        }

        public static float Secant(float x) => 1f / Mathf.Cos(x);

        public static float SqrDistance(Vector3 a, Vector3 b)
        {
            float dx = b.x - a.x, dy = b.y - a.y, dz = b.z - a.z;
            return dx * dx + dy * dy + dz * dz;
        }

        public static float TriangleArea(Vector3 x, Vector3 y, Vector3 z)
        {
            float ax = y.x - x.x, ay = y.y - x.y, az = y.z - x.z;
            float bx = z.x - x.x, by = z.y - x.y, bz = z.z - x.z;
            float cx = ay * bz - az * by;
            float cy = az * bx - ax * bz;
            float cz = ax * by - ay * bx;
            return 0.5f * Mathf.Sqrt(cx * cx + cy * cy + cz * cz);
        }

        internal static bool Approx(float a, float b, float delta = k_Epsilon) => Mathf.Abs(a - b) <= delta;
        internal static bool Approx2(Vector2 a, Vector2 b, float delta = k_Epsilon) => Approx(a.x, b.x, delta) && Approx(a.y, b.y, delta);
        internal static bool Approx3(Vector3 a, Vector3 b, float delta = k_Epsilon) => Approx(a.x, b.x, delta) && Approx(a.y, b.y, delta) && Approx(a.z, b.z, delta);
        internal static bool Approx4(Vector4 a, Vector4 b, float delta = k_Epsilon) => Approx(a.x, b.x, delta) && Approx(a.y, b.y, delta) && Approx(a.z, b.z, delta) && Approx(a.w, b.w, delta);
        internal static bool ApproxC(Color a, Color b, float delta = k_Epsilon) => Approx(a.r, b.r, delta) && Approx(a.g, b.g, delta) && Approx(a.b, b.b, delta) && Approx(a.a, b.a, delta);

        internal static Bounds GetBounds(IList<Vector3> positions, IList<int> indexes = null)
        {
            if (positions == null || positions.Count == 0)
                return new Bounds(Vector3.zero, Vector3.zero);
            int count = indexes != null ? indexes.Count : positions.Count;
            if (count == 0)
                return new Bounds(Vector3.zero, Vector3.zero);

            Vector3 first = indexes != null ? positions[indexes[0]] : positions[0];
            Vector3 min = first, max = first;
            for (int i = 1; i < count; i++)
            {
                Vector3 p = indexes != null ? positions[indexes[i]] : positions[i];
                if (p.x < min.x) min.x = p.x; else if (p.x > max.x) max.x = p.x;
                if (p.y < min.y) min.y = p.y; else if (p.y > max.y) max.y = p.y;
                if (p.z < min.z) min.z = p.z; else if (p.z > max.z) max.z = p.z;
            }
            var b = new Bounds();
            b.SetMinMax(min, max);
            return b;
        }
    }
}
