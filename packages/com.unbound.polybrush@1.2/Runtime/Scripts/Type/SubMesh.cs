// MIT License - Copyright (c) 2026 Unbound Engine Contributors

using System;
using System.Collections.Generic;
using UnityEngine;

namespace UnityEngine.Polybrush
{
    [Serializable]
    internal class SubMesh
    {
        [SerializeField]
        private int[] m_Indexes;

        [SerializeField]
        private MeshTopology m_Topology;

        internal int[] indexes
        {
            get => m_Indexes;
            set => m_Indexes = value;
        }

        internal MeshTopology topology
        {
            get => m_Topology;
            set => m_Topology = value;
        }

        internal SubMesh(int submeshIndex, MeshTopology topology, IEnumerable<int> indexes)
        {
            m_Topology = topology;
            if (indexes == null)
            {
                m_Indexes = Array.Empty<int>();
            }
            else if (indexes is int[] arr)
            {
                m_Indexes = new int[arr.Length];
                Array.Copy(arr, m_Indexes, arr.Length);
            }
            else if (indexes is ICollection<int> col)
            {
                m_Indexes = new int[col.Count];
                col.CopyTo(m_Indexes, 0);
            }
            else
            {
                var list = new List<int>();
                foreach (int idx in indexes)
                    list.Add(idx);
                m_Indexes = list.ToArray();
            }
        }

        internal SubMesh(Mesh mesh, int subMeshIndex)
        {
            if (mesh == null || subMeshIndex < 0 || subMeshIndex >= mesh.subMeshCount)
            {
                m_Topology = MeshTopology.Triangles;
                m_Indexes = Array.Empty<int>();
                return;
            }

            m_Topology = mesh.GetTopology(subMeshIndex);
            m_Indexes = mesh.GetIndices(subMeshIndex) ?? Array.Empty<int>();
        }

        public override string ToString()
        {
            int count = m_Indexes != null ? m_Indexes.Length : 0;
            return $"{m_Topology}, {count}";
        }
    }
}
