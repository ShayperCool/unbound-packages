using System;
using System.Collections.Generic;
using System.ComponentModel;
using UnityEngine;

namespace UnityEngine.ProBuilder
{
    [EditorBrowsable(EditorBrowsableState.Never)]
    public class SceneSelection : IEquatable<SceneSelection>
    {
        public GameObject gameObject;
        public ProBuilderMesh mesh;

        private List<int> m_Vertices = new List<int>();
        private List<Edge> m_Edges = new List<Edge>();
        private List<Face> m_Faces = new List<Face>();

        [Obsolete("Use SetSingleVertex")]
        public int vertex;

        [Obsolete("Use SetSingleEdge")]
        public Edge edge;

        [Obsolete("Use SetSingleFace")]
        public Face face;

        public List<int> vertexes { get => m_Vertices; set => m_Vertices = value ?? new List<int>(); }
        public List<Edge> edges { get => m_Edges; set => m_Edges = value ?? new List<Edge>(); }
        public List<Face> faces { get => m_Faces; set => m_Faces = value ?? new List<Face>(); }

        public SceneSelection(GameObject gameObject = null)
        {
            this.gameObject = gameObject;
            if (gameObject != null)
                mesh = gameObject.GetComponent<ProBuilderMesh>();
        }

        public SceneSelection(ProBuilderMesh mesh, int vertex)
        {
            this.mesh = mesh;
            gameObject = mesh != null ? mesh.gameObject : null;
            SetSingleVertex(vertex);
        }

        public SceneSelection(ProBuilderMesh mesh, Edge edge)
        {
            this.mesh = mesh;
            gameObject = mesh != null ? mesh.gameObject : null;
            SetSingleEdge(edge);
        }

        public SceneSelection(ProBuilderMesh mesh, Face face)
        {
            this.mesh = mesh;
            gameObject = mesh != null ? mesh.gameObject : null;
            SetSingleFace(face);
        }

        public void SetSingleFace(Face face)
        {
            m_Faces.Clear();
            if (face != null) m_Faces.Add(face);
        }

        public void SetSingleVertex(int vertex)
        {
            m_Vertices.Clear();
            m_Vertices.Add(vertex);
        }

        public void SetSingleEdge(Edge edge)
        {
            m_Edges.Clear();
            m_Edges.Add(edge);
        }

        public void Clear()
        {
            gameObject = null;
            mesh = null;
            m_Faces.Clear();
            m_Edges.Clear();
            m_Vertices.Clear();
        }

        public void CopyTo(SceneSelection dst)
        {
            if (dst == null) return;
            dst.gameObject = gameObject;
            dst.mesh = mesh;
            dst.m_Faces.Clear(); dst.m_Faces.AddRange(m_Faces);
            dst.m_Edges.Clear(); dst.m_Edges.AddRange(m_Edges);
            dst.m_Vertices.Clear(); dst.m_Vertices.AddRange(m_Vertices);
        }

        public override string ToString()
        {
            return $"GameObject: {gameObject?.name}, Mesh: {mesh?.name}, Faces: {m_Faces.Count}, Edges: {m_Edges.Count}, Vertices: {m_Vertices.Count}";
        }

        public bool Equals(SceneSelection other)
        {
            if (ReferenceEquals(other, null)) return false;
            if (ReferenceEquals(this, other)) return true;
            if (gameObject != other.gameObject || mesh != other.mesh) return false;
            if (m_Vertices.Count != other.m_Vertices.Count || m_Edges.Count != other.m_Edges.Count || m_Faces.Count != other.m_Faces.Count)
                return false;
            for (int i = 0; i < m_Vertices.Count; i++) if (m_Vertices[i] != other.m_Vertices[i]) return false;
            for (int i = 0; i < m_Edges.Count; i++) if (!m_Edges[i].Equals(other.m_Edges[i])) return false;
            for (int i = 0; i < m_Faces.Count; i++) if (!ReferenceEquals(m_Faces[i], other.m_Faces[i])) return false;
            return true;
        }

        public override bool Equals(object obj) => obj is SceneSelection s && Equals(s);

        public override int GetHashCode()
        {
            unchecked
            {
                int hash = gameObject != null ? gameObject.GetHashCode() : 0;
                hash = (hash * 397) ^ (mesh != null ? mesh.GetHashCode() : 0);
                hash = (hash * 397) ^ m_Vertices.Count;
                hash = (hash * 397) ^ m_Edges.Count;
                hash = (hash * 397) ^ m_Faces.Count;
                return hash;
            }
        }

        public static bool operator ==(SceneSelection left, SceneSelection right) =>
            ReferenceEquals(left, right) || (!ReferenceEquals(left, null) && left.Equals(right));

        public static bool operator !=(SceneSelection left, SceneSelection right) => !(left == right);
    }
}
