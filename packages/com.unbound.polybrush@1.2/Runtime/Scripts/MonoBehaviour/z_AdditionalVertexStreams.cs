// MIT License - Copyright (c) 2026 Unbound Engine Contributors

using System;
using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace Polybrush
{
    [Obsolete]
    [ExecuteInEditMode]
    public class z_AdditionalVertexStreams : MonoBehaviour
    {
        public Mesh m_AdditionalVertexStreamMesh = null;

        [NonSerialized]
        private MeshRenderer m_MeshRenderer;

        MeshRenderer meshRenderer
        {
            get
            {
                if (m_MeshRenderer == null)
                    m_MeshRenderer = GetComponent<MeshRenderer>();
                return m_MeshRenderer;
            }
        }

        void Start()
        {
            SetAdditionalVertexStreamsMesh(m_AdditionalVertexStreamMesh);
        }

        public void SetAdditionalVertexStreamsMesh(Mesh mesh)
        {
            var mr = meshRenderer;
            if (mr != null)
            {
                m_AdditionalVertexStreamMesh = mesh;
                mr.additionalVertexStreams = mesh;
            }
        }

#if UNITY_EDITOR
        void Update()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || Application.isPlaying)
                return;

            var mr = meshRenderer;
            if (mr != null && mr.additionalVertexStreams != m_AdditionalVertexStreamMesh)
                mr.additionalVertexStreams = m_AdditionalVertexStreamMesh;
        }
#endif
    }
}
