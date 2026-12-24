using System;
using System.Collections.Generic;
using UnityEngine;

namespace UnityEngine.ProBuilder
{
    public static class Projection
    {
        public static Plane FindBestPlane(IList<Vector3> points, IList<int> indexes = null)
        {
            if (points == null)
                throw new ArgumentNullException(nameof(points));

            int count = indexes != null ? indexes.Count : points.Count;
            if (count < 3)
                return new Plane(Vector3.up, Vector3.zero);

            Vector3 centroid = Math.Average(points, indexes);

            // Compute Newell's method normal (handles arbitrary ordered polygons cleanly)
            Vector3 newell = Vector3.zero;
            for (int i = 0; i < count; i++)
            {
                Vector3 cur = indexes != null ? points[indexes[i]] : points[i];
                Vector3 nxt = indexes != null ? points[indexes[(i + 1) % count]] : points[(i + 1) % count];
                newell.x += (cur.y - nxt.y) * (cur.z + nxt.z);
                newell.y += (cur.z - nxt.z) * (cur.x + nxt.x);
                newell.z += (cur.x - nxt.x) * (cur.y + nxt.y);
            }

            if (newell.sqrMagnitude > 1e-8f)
                return new Plane(newell.normalized, centroid);

            // Fallback: covariance matrix smallest-variance eigenvector / cross products
            float xx = 0f, xy = 0f, xz = 0f, yy = 0f, yz = 0f, zz = 0f;
            for (int i = 0; i < count; i++)
            {
                Vector3 p = (indexes != null ? points[indexes[i]] : points[i]) - centroid;
                xx += p.x * p.x; xy += p.x * p.y; xz += p.x * p.z;
                yy += p.y * p.y; yz += p.y * p.z; zz += p.z * p.z;
            }

            float detX = yy * zz - yz * yz;
            float detY = xx * zz - xz * xz;
            float detZ = xx * yy - xy * xy;

            Vector3 n;
            if (detX >= detY && detX >= detZ)
                n = new Vector3(detX, xz * yz - xy * zz, xy * yz - xz * yy);
            else if (detY >= detZ)
                n = new Vector3(xz * yz - xy * zz, detY, xy * xz - yz * xx);
            else
                n = new Vector3(xy * yz - xz * yy, xy * xz - yz * xx, detZ);

            if (n.sqrMagnitude < 1e-10f)
            {
                Vector3 p0 = indexes != null ? points[indexes[0]] : points[0];
                for (int i = 1; i + 1 < count; i++)
                {
                    Vector3 p1 = indexes != null ? points[indexes[i]] : points[i];
                    Vector3 p2 = indexes != null ? points[indexes[i + 1]] : points[i + 1];
                    Vector3 c = Vector3.Cross(p1 - p0, p2 - p0);
                    if (c.sqrMagnitude > 1e-10f)
                    {
                        n = c;
                        break;
                    }
                }
            }

            return new Plane(n.sqrMagnitude > 1e-10f ? n.normalized : Vector3.up, centroid);
        }

        public static Vector2[] PlanarProject(IList<Vector3> positions, IList<int> indexes = null)
        {
            if (positions == null) throw new ArgumentNullException(nameof(positions));
            var plane = FindBestPlane(positions, indexes);
            return PlanarProject(positions, indexes, plane.normal);
        }

        public static Vector2[] PlanarProject(IList<Vector3> positions, IList<int> indexes, Vector3 direction)
        {
            if (positions == null) throw new ArgumentNullException(nameof(positions));
            int count = indexes != null ? indexes.Count : positions.Count;
            var result = new Vector2[count];
            if (count == 0) return result;

            GetProjectionBasis(direction, out Vector3 uAxis, out Vector3 vAxis);
            for (int i = 0; i < count; i++)
            {
                Vector3 p = indexes != null ? positions[indexes[i]] : positions[i];
                result[i] = new Vector2(Vector3.Dot(p, uAxis), Vector3.Dot(p, vAxis));
            }
            return result;
        }

        internal static void GetProjectionBasis(Vector3 normal, out Vector3 uAxis, out Vector3 vAxis)
        {
            float ax = Mathf.Abs(normal.x);
            float ay = Mathf.Abs(normal.y);
            float az = Mathf.Abs(normal.z);

            if (ax >= ay && ax >= az)
            {
                // Dominant X -> project onto ZY
                uAxis = normal.x >= 0f ? Vector3.forward : Vector3.back;
                vAxis = Vector3.up;
            }
            else if (ay >= ax && ay >= az)
            {
                // Dominant Y -> project onto XZ
                uAxis = Vector3.right;
                vAxis = normal.y >= 0f ? Vector3.forward : Vector3.back;
            }
            else
            {
                // Dominant Z -> project onto XY
                uAxis = normal.z >= 0f ? Vector3.left : Vector3.right;
                vAxis = Vector3.up;
            }
        }
    }
}
