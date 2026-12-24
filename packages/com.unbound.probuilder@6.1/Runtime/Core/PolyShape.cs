using System.Collections.Generic;
using System.Collections.ObjectModel;
using UnityEngine;
using UnityEngine.Serialization;

namespace UnityEngine.ProBuilder
{
    [AddComponentMenu("")]
    [DisallowMultipleComponent]
    [ExcludeFromObjectFactory]
    [ExcludeFromPreset]
    [HelpURL("https://docs.unity3d.com/Packages/com.unity.probuilder@latest")]
    [Icon("Packages/com.unity.probuilder/Editor Default Resources/Icons/EditableMesh/EditableMesh.png")]
    [ProGridsConditionalSnap]
    public sealed class PolyShape : MonoBehaviour
    {
        internal enum PolyEditMode
        {
            None = 0,
            Path = 1,
            Height = 2,
            Edit = 3
        }

        [SerializeField, FormerlySerializedAs("points")]
        internal List<Vector3> m_Points = new List<Vector3>();

        [SerializeField, FormerlySerializedAs("extrude")]
        private float m_Extrude;

        [SerializeField, FormerlySerializedAs("polyEditMode")]
        private PolyEditMode m_EditMode;

        [SerializeField, FormerlySerializedAs("flipNormals")]
        private bool m_FlipNormals;

        [SerializeField]
        internal bool isOnGrid = true;

        private ProBuilderMesh m_Mesh;

        internal ProBuilderMesh mesh
        {
            get
            {
                if (m_Mesh == null)
                    m_Mesh = GetComponent<ProBuilderMesh>();
                return m_Mesh;
            }
            set => m_Mesh = value;
        }

        internal PolyEditMode polyEditMode
        {
            get => m_EditMode;
            set => m_EditMode = value;
        }

        public ReadOnlyCollection<Vector3> controlPoints => new ReadOnlyCollection<Vector3>(m_Points);

        public void SetControlPoints(IList<Vector3> points)
        {
            m_Points = points != null ? new List<Vector3>(points) : new List<Vector3>();
        }

        public float extrude
        {
            get => m_Extrude;
            set => m_Extrude = value;
        }

        public bool flipNormals
        {
            get => m_FlipNormals;
            set => m_FlipNormals = value;
        }
    }
}
