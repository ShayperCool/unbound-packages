using System;
using UnityEngine;

namespace UnityEngine.ProBuilder.Shapes
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(ProBuilderMesh))]
    internal sealed class ProBuilderShape : MonoBehaviour
    {
        [SerializeReference]
        private Shape m_Shape;

        [SerializeField]
        private Quaternion m_ShapeRotation = Quaternion.identity;

        [SerializeField]
        private ushort m_UnmodifiedMeshVersion;

        [SerializeField]
        private Vector3 m_Size = Vector3.one;

        [SerializeField]
        private Vector3 m_LocalCenter;

        [SerializeField]
        private Vector3 m_PivotRatio;

        private ProBuilderMesh m_Mesh;

        public Shape shape { get => m_Shape; set => m_Shape = value; }
        public Quaternion rotation { get => m_ShapeRotation; set => m_ShapeRotation = value; }
        public Vector3 size { get => m_Size; set => m_Size = value; }
        public Vector3 localCenter { get => m_LocalCenter; set => m_LocalCenter = value; }
        public Vector3 pivotRatio { get => m_PivotRatio; set => m_PivotRatio = value; }

        public ProBuilderMesh mesh
        {
            get
            {
                if (m_Mesh == null)
                    m_Mesh = GetComponent<ProBuilderMesh>();
                return m_Mesh;
            }
        }

        public void Rebuild()
        {
            if (m_Shape == null || mesh == null)
                return;
            Bounds bounds = m_Shape.RebuildMesh(mesh, m_Size, m_ShapeRotation);
            m_Shape.UpdateBounds(mesh, m_Size, m_ShapeRotation, bounds);
            mesh.ToMesh();
            mesh.Refresh();
            m_UnmodifiedMeshVersion = mesh.versionIndex;
        }
    }
}
