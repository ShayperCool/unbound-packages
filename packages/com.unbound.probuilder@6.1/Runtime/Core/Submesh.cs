using System;
using System.Collections.Generic;
using UnityEngine;

namespace UnityEngine.ProBuilder
{
    [Serializable]
    public sealed class Submesh
    {
        [SerializeField] private int[] m_Indexes;
        [SerializeField] private MeshTopology m_Topology;
        [SerializeField] private int m_SubmeshIndex;

        public IEnumerable<int> indexes
        {
            get => m_Indexes;
            set
            {
                if (value == null) m_Indexes = Array.Empty<int>();
                else if (value is int[] arr) m_Indexes = (int[])arr.Clone();
                else m_Indexes = new List<int>(value).ToArray();
            }
        }

        public MeshTopology topology { get => m_Topology; set => m_Topology = value; }
        public int submeshIndex { get => m_SubmeshIndex; set => m_SubmeshIndex = value; }

        internal int[] indexesInternal => m_Indexes;

        public Submesh(int submeshIndex, MeshTopology topology, IEnumerable<int> indexes)
        {
            m_SubmeshIndex = submeshIndex;
            m_Topology = topology;
            this.indexes = indexes;
        }

        public Submesh(Mesh mesh, int subMeshIndex)
        {
            if (mesh == null) throw new ArgumentNullException(nameof(mesh));
            m_SubmeshIndex = subMeshIndex;
            m_Topology = mesh.GetTopology(subMeshIndex);
            m_Indexes = mesh.GetIndices(subMeshIndex);
        }

        public override string ToString() => $"{m_SubmeshIndex}, {m_Topology}, {m_Indexes?.Length ?? 0}";

        public static Submesh[] GetSubmeshes(IEnumerable<Face> faces, int submeshCount, MeshTopology preferredTopology = MeshTopology.Triangles)
        {
            if (faces == null)
                throw new ArgumentNullException(nameof(faces));
            int count = System.Math.Max(1, submeshCount);
            var lists = new List<int>[count];
            bool[] canBeQuad = new bool[count];
            for (int i = 0; i < count; i++)
            {
                lists[i] = new List<int>();
                canBeQuad[i] = preferredTopology == MeshTopology.Quads;
            }

            if (preferredTopology == MeshTopology.Quads)
            {
                foreach (var f in faces)
                {
                    if (f == null || f.indexesInternal == null || f.indexesInternal.Length == 0) continue;
                    int s = Math.Clamp(f.submeshIndex, 0, count - 1);
                    if (!f.IsQuad()) canBeQuad[s] = false;
                }
            }

            foreach (var f in faces)
            {
                if (f == null || f.indexesInternal == null || f.indexesInternal.Length == 0) continue;
                int s = Math.Clamp(f.submeshIndex, 0, count - 1);
                if (canBeQuad[s])
                    lists[s].AddRange(f.ToQuad());
                else
                    lists[s].AddRange(f.indexesInternal);
            }

            var submeshes = new Submesh[count];
            for (int i = 0; i < count; i++)
            {
                var topo = canBeQuad[i] && lists[i].Count > 0 ? MeshTopology.Quads : MeshTopology.Triangles;
                submeshes[i] = new Submesh(i, topo, lists[i].ToArray());
            }
            return submeshes;
        }
    }
}
