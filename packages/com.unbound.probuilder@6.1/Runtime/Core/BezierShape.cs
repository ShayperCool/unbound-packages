using System;
using System.Collections.Generic;
using UnityEngine;

namespace UnityEngine.ProBuilder
{
    [Serializable]
    internal struct BezierPoint
    {
        public Vector3 position;
        public Vector3 tangentIn;
        public Vector3 tangentOut;
        public Quaternion rotation;

        public BezierPoint(Vector3 position, Vector3 tangentIn, Vector3 tangentOut, Quaternion rotation)
        {
            this.position = position;
            this.tangentIn = tangentIn;
            this.tangentOut = tangentOut;
            this.rotation = rotation;
        }

        public static Vector3 CubicPosition(BezierPoint a, BezierPoint b, float t)
        {
            t = Mathf.Clamp01(t);
            float u = 1f - t;
            return u * u * u * a.position
                 + 3f * u * u * t * a.tangentOut
                 + 3f * u * t * t * b.tangentIn
                 + t * t * t * b.position;
        }

        public static Vector3 CubicTangent(BezierPoint a, BezierPoint b, float t)
        {
            t = Mathf.Clamp01(t);
            float u = 1f - t;
            return 3f * u * u * (a.tangentOut - a.position)
                 + 6f * u * t * (b.tangentIn - a.tangentOut)
                 + 3f * t * t * (b.position - b.tangentIn);
        }
    }

    [RequireComponent(typeof(ProBuilderMesh))]
    internal sealed class BezierShape : MonoBehaviour
    {
        public List<BezierPoint> points = new List<BezierPoint>();
        public bool closeLoop;
        public float radius = 0.5f;
        public int rows = 8;
        public int columns = 16;
        public bool smooth = true;

        [SerializeField]
        private bool m_IsEditing;

        private ProBuilderMesh m_Mesh;

        public bool isEditing { get => m_IsEditing; set => m_IsEditing = value; }

        public ProBuilderMesh mesh
        {
            get
            {
                if (m_Mesh == null) m_Mesh = GetComponent<ProBuilderMesh>();
                return m_Mesh;
            }
            set => m_Mesh = value;
        }

        public void Refresh()
        {
            if (mesh == null || points == null || points.Count < 2)
                return;

            int segCount = closeLoop ? points.Count : points.Count - 1;
            int radial = System.Math.Max(3, rows);
            int subCols = System.Math.Max(1, columns);
            float rad = Mathf.Max(0.001f, radius);

            var spine = new List<Vector3>(segCount * subCols + 1);
            var tangents = new List<Vector3>(segCount * subCols + 1);

            for (int s = 0; s < segCount; s++)
            {
                var p0 = points[s];
                var p1 = points[(s + 1) % points.Count];
                int steps = (s == segCount - 1 && !closeLoop) ? subCols + 1 : subCols;
                for (int c = 0; c < steps; c++)
                {
                    float t = (float)c / subCols;
                    spine.Add(BezierPoint.CubicPosition(p0, p1, t));
                    Vector3 tan = BezierPoint.CubicTangent(p0, p1, t);
                    tangents.Add(tan.sqrMagnitude > 1e-8f ? tan.normalized : Vector3.forward);
                }
            }

            if (spine.Count < 2) return;

            // Parallel-transport frame along spine
            int ringCount = spine.Count;
            var rings = new Vector3[ringCount][];
            Vector3 up = Mathf.Abs(Vector3.Dot(tangents[0], Vector3.up)) < 0.95f ? Vector3.up : Vector3.right;
            Vector3 right = Vector3.Cross(up, tangents[0]).normalized;
            up = Vector3.Cross(tangents[0], right).normalized;

            for (int i = 0; i < ringCount; i++)
            {
                if (i > 0)
                {
                    Quaternion delta = Quaternion.FromToRotation(tangents[i - 1], tangents[i]);
                    right = (delta * right).normalized;
                    up = Vector3.Cross(tangents[i], right).normalized;
                }
                rings[i] = new Vector3[radial];
                for (int r = 0; r < radial; r++)
                {
                    float a = (2f * Mathf.PI * r) / radial;
                    rings[i][r] = spine[i] + (right * Mathf.Cos(a) + up * Mathf.Sin(a)) * rad;
                }
            }

            var positions = new List<Vector3>();
            var faces = new List<Face>();
            int ringQuads = closeLoop ? ringCount : ringCount - 1;
            int sg = smooth ? 1 : 0;

            for (int i = 0; i < ringQuads; i++)
            {
                int iNext = (i + 1) % ringCount;
                for (int r = 0; r < radial; r++)
                {
                    int rNext = (r + 1) % radial;
                    int baseIdx = positions.Count;
                    positions.Add(rings[i][r]);
                    positions.Add(rings[i][rNext]);
                    positions.Add(rings[iNext][r]);
                    positions.Add(rings[iNext][rNext]);
                    var f = new Face(new[] { baseIdx, baseIdx + 2, baseIdx + 1, baseIdx + 1, baseIdx + 2, baseIdx + 3 })
                    {
                        smoothingGroup = sg
                    };
                    faces.Add(f);
                }
            }

            mesh.RebuildWithPositionsAndFaces(positions, faces);
        }
    }
}
