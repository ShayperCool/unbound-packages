using System;
using System.Collections.Generic;
using UnityEngine;

namespace UnityEngine.ProBuilder
{
    [Serializable]
    public sealed class Vertex : IEquatable<Vertex>
    {
        [SerializeField] private Vector3 m_Position;
        [SerializeField] private Color m_Color;
        [SerializeField] private Vector3 m_Normal;
        [SerializeField] private Vector4 m_Tangent;
        [SerializeField] private Vector2 m_UV0;
        [SerializeField] private Vector2 m_UV2;
        [SerializeField] private Vector4 m_UV3;
        [SerializeField] private Vector4 m_UV4;
        [SerializeField] private MeshArrays m_Attributes;

        public Vector3 position { get => m_Position; set { m_Position = value; m_Attributes |= MeshArrays.Position; } }
        public Color color { get => m_Color; set { m_Color = value; m_Attributes |= MeshArrays.Color; } }
        public Vector3 normal { get => m_Normal; set { m_Normal = value; m_Attributes |= MeshArrays.Normal; } }
        public Vector4 tangent { get => m_Tangent; set { m_Tangent = value; m_Attributes |= MeshArrays.Tangent; } }
        public Vector2 uv0 { get => m_UV0; set { m_UV0 = value; m_Attributes |= MeshArrays.Texture0; } }
        public Vector2 uv2 { get => m_UV2; set { m_UV2 = value; m_Attributes |= MeshArrays.Texture1; } }
        public Vector4 uv3 { get => m_UV3; set { m_UV3 = value; m_Attributes |= MeshArrays.Texture2; } }
        public Vector4 uv4 { get => m_UV4; set { m_UV4 = value; m_Attributes |= MeshArrays.Texture3; } }

        internal MeshArrays attributes => m_Attributes;
        public bool HasArrays(MeshArrays attribute) => (m_Attributes & attribute) == attribute;

        public Vertex()
        {
        }

        public Vertex(Vertex vertex)
        {
            if (vertex == null)
                throw new ArgumentNullException(nameof(vertex));
            m_Position = vertex.m_Position;
            m_Color = vertex.m_Color;
            m_Normal = vertex.m_Normal;
            m_Tangent = vertex.m_Tangent;
            m_UV0 = vertex.m_UV0;
            m_UV2 = vertex.m_UV2;
            m_UV3 = vertex.m_UV3;
            m_UV4 = vertex.m_UV4;
            m_Attributes = vertex.m_Attributes;
        }

        public bool Equals(Vertex other)
        {
            if (ReferenceEquals(other, null)) return false;
            return Math.Approx3(m_Position, other.m_Position) &&
                   Math.ApproxC(m_Color, other.m_Color) &&
                   Math.Approx3(m_Normal, other.m_Normal) &&
                   Math.Approx4(m_Tangent, other.m_Tangent) &&
                   Math.Approx2(m_UV0, other.m_UV0) &&
                   Math.Approx2(m_UV2, other.m_UV2) &&
                   Math.Approx4(m_UV3, other.m_UV3) &&
                   Math.Approx4(m_UV4, other.m_UV4);
        }

        public bool Equals(Vertex other, MeshArrays mask)
        {
            if (ReferenceEquals(other, null)) return false;
            if ((mask & MeshArrays.Position) != 0 && !Math.Approx3(m_Position, other.m_Position)) return false;
            if ((mask & MeshArrays.Color) != 0 && !Math.ApproxC(m_Color, other.m_Color)) return false;
            if ((mask & MeshArrays.Normal) != 0 && !Math.Approx3(m_Normal, other.m_Normal)) return false;
            if ((mask & MeshArrays.Tangent) != 0 && !Math.Approx4(m_Tangent, other.m_Tangent)) return false;
            if ((mask & MeshArrays.Texture0) != 0 && !Math.Approx2(m_UV0, other.m_UV0)) return false;
            if ((mask & MeshArrays.Texture1) != 0 && !Math.Approx2(m_UV2, other.m_UV2)) return false;
            if ((mask & MeshArrays.Texture2) != 0 && !Math.Approx4(m_UV3, other.m_UV3)) return false;
            if ((mask & MeshArrays.Texture3) != 0 && !Math.Approx4(m_UV4, other.m_UV4)) return false;
            return true;
        }

        public override bool Equals(object obj) => obj is Vertex v && Equals(v);

        private static int QuantizeHash(float v)
        {
            if (float.IsNaN(v) || float.IsInfinity(v)) return 0;
            double scaled = System.Math.Round(v * 1000.0);
            if (scaled > int.MaxValue) return int.MaxValue;
            if (scaled < int.MinValue) return int.MinValue;
            return (int)scaled;
        }

        public override int GetHashCode()
        {
            unchecked
            {
                int hash = QuantizeHash(m_Position.x);
                hash = (hash * 397) ^ QuantizeHash(m_Position.y);
                hash = (hash * 397) ^ QuantizeHash(m_Position.z);
                hash = (hash * 397) ^ QuantizeHash(m_UV0.x);
                hash = (hash * 397) ^ QuantizeHash(m_UV0.y);
                hash = (hash * 397) ^ QuantizeHash(m_Normal.x);
                hash = (hash * 397) ^ QuantizeHash(m_Normal.y);
                hash = (hash * 397) ^ QuantizeHash(m_Normal.z);
                return hash;
            }
        }

        public static bool operator ==(Vertex a, Vertex b) => ReferenceEquals(a, b) || (!ReferenceEquals(a, null) && a.Equals(b));
        public static bool operator !=(Vertex a, Vertex b) => !(a == b);

        public static Vertex operator +(Vertex a, Vertex b) => Add(a, b);
        public static Vertex operator -(Vertex a, Vertex b) => Subtract(a, b);
        public static Vertex operator *(Vertex a, float value) => Multiply(a, value);
        public static Vertex operator /(Vertex a, float value) => Divide(a, value);

        public static Vertex Add(Vertex a, Vertex b) { var r = new Vertex(a); r.Add(b); return r; }
        public static Vertex Subtract(Vertex a, Vertex b) { var r = new Vertex(a); r.Subtract(b); return r; }
        public static Vertex Multiply(Vertex a, float value) { var r = new Vertex(a); r.Multiply(value); return r; }
        public static Vertex Divide(Vertex a, float value) { var r = new Vertex(a); r.Divide(value); return r; }

        public void Add(Vertex b)
        {
            if (b == null) throw new ArgumentNullException(nameof(b));
            m_Position += b.m_Position;
            m_Color += b.m_Color;
            m_Normal += b.m_Normal;
            m_Tangent += b.m_Tangent;
            m_UV0 += b.m_UV0;
            m_UV2 += b.m_UV2;
            m_UV3 += b.m_UV3;
            m_UV4 += b.m_UV4;
            m_Attributes |= b.m_Attributes;
        }

        public void Subtract(Vertex b)
        {
            if (b == null) throw new ArgumentNullException(nameof(b));
            m_Position -= b.m_Position;
            m_Color -= b.m_Color;
            m_Normal -= b.m_Normal;
            m_Tangent -= b.m_Tangent;
            m_UV0 -= b.m_UV0;
            m_UV2 -= b.m_UV2;
            m_UV3 -= b.m_UV3;
            m_UV4 -= b.m_UV4;
            m_Attributes |= b.m_Attributes;
        }

        public void Multiply(float value)
        {
            m_Position *= value;
            m_Color *= value;
            m_Normal *= value;
            m_Tangent *= value;
            m_UV0 *= value;
            m_UV2 *= value;
            m_UV3 *= value;
            m_UV4 *= value;
        }

        public void Divide(float value)
        {
            if (Mathf.Approximately(value, 0f)) return;
            Multiply(1f / value);
        }

        public void Normalize()
        {
            if (m_Normal.sqrMagnitude > 1e-12f)
                m_Normal.Normalize();
            var t3 = new Vector3(m_Tangent.x, m_Tangent.y, m_Tangent.z);
            if (t3.sqrMagnitude > 1e-12f)
            {
                t3.Normalize();
                m_Tangent = new Vector4(t3.x, t3.y, t3.z, m_Tangent.w < 0f ? -1f : 1f);
            }
        }

        public static Vertex Mix(Vertex x, Vertex y, float weight)
        {
            if (x == null || y == null)
                throw new ArgumentNullException(x == null ? nameof(x) : nameof(y));
            float inv = 1f - weight;
            var v = new Vertex
            {
                m_Position = x.m_Position * inv + y.m_Position * weight,
                m_Color = x.m_Color * inv + y.m_Color * weight,
                m_Normal = x.m_Normal * inv + y.m_Normal * weight,
                m_Tangent = x.m_Tangent * inv + y.m_Tangent * weight,
                m_UV0 = x.m_UV0 * inv + y.m_UV0 * weight,
                m_UV2 = x.m_UV2 * inv + y.m_UV2 * weight,
                m_UV3 = x.m_UV3 * inv + y.m_UV3 * weight,
                m_UV4 = x.m_UV4 * inv + y.m_UV4 * weight,
                m_Attributes = x.m_Attributes | y.m_Attributes
            };
            v.Normalize();
            return v;
        }

        public static Vertex Average(IList<Vertex> vertices, IList<int> indexes = null)
        {
            if (vertices == null)
                throw new ArgumentNullException(nameof(vertices));
            var avg = new Vertex();
            int count = indexes != null ? indexes.Count : vertices.Count;
            if (count == 0) return avg;

            for (int i = 0; i < count; i++)
            {
                var v = indexes != null ? vertices[indexes[i]] : vertices[i];
                avg.Add(v);
            }
            avg.Divide(count);
            avg.Normalize();
            return avg;
        }

        public static void GetArrays(
            IList<Vertex> vertices,
            out Vector3[] position,
            out Color[] color,
            out Vector2[] uv0,
            out Vector3[] normal,
            out Vector4[] tangent,
            out Vector2[] uv2,
            out List<Vector4> uv3,
            out List<Vector4> uv4)
        {
            GetArrays(vertices, out position, out color, out uv0, out normal, out tangent, out uv2, out uv3, out uv4, MeshArrays.All);
        }

        public static void GetArrays(
            IList<Vertex> vertices,
            out Vector3[] position,
            out Color[] color,
            out Vector2[] uv0,
            out Vector3[] normal,
            out Vector4[] tangent,
            out Vector2[] uv2,
            out List<Vector4> uv3,
            out List<Vector4> uv4,
            MeshArrays attributes)
        {
            if (vertices == null)
                throw new ArgumentNullException(nameof(vertices));

            int count = vertices.Count;
            var present = count > 0 ? vertices[0].m_Attributes & attributes : (MeshArrays)0;

            bool hasPos = (present & MeshArrays.Position) != 0;
            bool hasCol = (present & MeshArrays.Color) != 0;
            bool hasUv0 = (present & MeshArrays.Texture0) != 0;
            bool hasNorm = (present & MeshArrays.Normal) != 0;
            bool hasTan = (present & MeshArrays.Tangent) != 0;
            bool hasUv2 = (present & MeshArrays.Texture1) != 0;
            bool hasUv3 = (present & MeshArrays.Texture2) != 0;
            bool hasUv4 = (present & MeshArrays.Texture3) != 0;

            position = hasPos ? new Vector3[count] : null;
            color = hasCol ? new Color[count] : null;
            uv0 = hasUv0 ? new Vector2[count] : null;
            normal = hasNorm ? new Vector3[count] : null;
            tangent = hasTan ? new Vector4[count] : null;
            uv2 = hasUv2 ? new Vector2[count] : null;
            uv3 = hasUv3 ? new List<Vector4>(count) : null;
            uv4 = hasUv4 ? new List<Vector4>(count) : null;

            for (int i = 0; i < count; i++)
            {
                var v = vertices[i];
                if (hasPos) position[i] = v.m_Position;
                if (hasCol) color[i] = v.m_Color;
                if (hasUv0) uv0[i] = v.m_UV0;
                if (hasNorm) normal[i] = v.m_Normal;
                if (hasTan) tangent[i] = v.m_Tangent;
                if (hasUv2) uv2[i] = v.m_UV2;
                if (hasUv3) uv3.Add(v.m_UV3);
                if (hasUv4) uv4.Add(v.m_UV4);
            }
        }

        public static void SetMesh(Mesh mesh, IList<Vertex> vertices)
        {
            if (mesh == null) throw new ArgumentNullException(nameof(mesh));
            if (vertices == null) throw new ArgumentNullException(nameof(vertices));

            GetArrays(vertices, out var pos, out var col, out var uv0, out var norm, out var tan, out var uv2, out var uv3, out var uv4);
            mesh.Clear();
            if (vertices.Count > 65535)
                mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            if (pos != null) mesh.vertices = pos;
            if (col != null) mesh.colors = col;
            if (uv0 != null) mesh.uv = uv0;
            if (norm != null) mesh.normals = norm;
            if (tan != null) mesh.tangents = tan;
            if (uv2 != null) mesh.uv2 = uv2;
            if (uv3 != null) mesh.SetUVs(2, uv3);
            if (uv4 != null) mesh.SetUVs(3, uv4);
        }

        public string ToString(string args = null)
        {
            return $"Position: {m_Position}, Normal: {m_Normal}, UV0: {m_UV0}, Color: {m_Color}";
        }
    }
}
