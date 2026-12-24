// MIT License - Copyright (c) 2026 Unbound Engine Contributors

using System;
using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace UnityEngine.Polybrush
{
    [ExecuteInEditMode]
    internal class PolybrushMesh : MonoBehaviour
    {
        internal enum Mode
        {
            Mesh = 0,
            AdditionalVertexStream = 1
        }

        internal enum ObjectType
        {
            Mesh = 0,
            SkinnedMesh = 1
        }

        [SerializeField]
        private PolyMesh m_PolyMesh;

        [SerializeField]
        private Mesh m_SkinMeshRef;

        [SerializeField]
        private Mesh m_OriginalMeshObject;

        [SerializeField]
        private Mode m_Mode;

        [NonSerialized]
        private MeshFilter m_MeshFilter;

        [NonSerialized]
        private MeshRenderer m_MeshRenderer;

        [NonSerialized]
        private SkinnedMeshRenderer m_SkinMeshRenderer;

        [NonSerialized]
        private ObjectType m_Type;

        [NonSerialized]
        private bool m_Initialized;

        internal PolyMesh polyMesh
        {
            get
            {
                if (m_PolyMesh == null)
                    m_PolyMesh = new PolyMesh();
                return m_PolyMesh;
            }
        }

        internal Mesh storedMesh => m_PolyMesh != null ? m_PolyMesh.mesh : null;

        internal Mesh sourceMesh => m_OriginalMeshObject;

        internal Mesh skinMeshRef
        {
            get => m_SkinMeshRef;
            set => m_SkinMeshRef = value;
        }

        internal Mode mode
        {
            get => m_Mode;
            set => UpdateMode(value);
        }

        internal ObjectType type => m_Type;

        internal bool isInitialized => m_Initialized;

        internal bool hasAppliedChanges
        {
            get
            {
                if (m_PolyMesh == null || m_PolyMesh.mesh == null)
                    return false;

                if (m_SkinMeshRenderer != null)
                    return m_SkinMeshRenderer.sharedMesh == m_PolyMesh.mesh;

                if (m_Mode == Mode.Mesh)
                    return m_MeshFilter != null && m_MeshFilter.sharedMesh == m_PolyMesh.mesh;

                return hasAppliedAdditionalVertexStreams;
            }
        }

        internal bool hasAppliedAdditionalVertexStreams
        {
            get
            {
                if (m_MeshRenderer == null)
                    m_MeshRenderer = GetComponent<MeshRenderer>();
                return m_MeshRenderer != null && m_MeshRenderer.additionalVertexStreams != null;
            }
        }

        void OnEnable()
        {
            m_Initialized = false;
            Initialize();
        }

        internal void Initialize()
        {
            m_MeshFilter = GetComponent<MeshFilter>();
            m_MeshRenderer = GetComponent<MeshRenderer>();
            m_SkinMeshRenderer = GetComponent<SkinnedMeshRenderer>();

            m_Type = m_SkinMeshRenderer != null ? ObjectType.SkinnedMesh : ObjectType.Mesh;

            if (m_PolyMesh == null)
                m_PolyMesh = new PolyMesh();

            if (m_Type == ObjectType.SkinnedMesh)
            {
                m_Mode = Mode.Mesh;
                Mesh skinShared = m_SkinMeshRenderer.sharedMesh;
                if (m_SkinMeshRef == null && skinShared != null)
                    m_SkinMeshRef = skinShared;
                if (m_OriginalMeshObject == null && skinShared != null)
                    m_OriginalMeshObject = skinShared;

                if (!m_PolyMesh.IsValid())
                {
                    if (skinShared != null)
                    {
                        m_PolyMesh.InitializeWithUnityMesh(skinShared);
                        SynchronizeWithMeshRenderer();
                    }
                }
                else if (skinShared == null || skinShared.vertexCount != m_PolyMesh.vertexCount)
                {
                    SynchronizeWithMeshRenderer();
                }

                m_Initialized = true;
                return;
            }

            Mesh currentShared = m_MeshFilter != null ? m_MeshFilter.sharedMesh : null;
            if (m_OriginalMeshObject == null && currentShared != null)
                m_OriginalMeshObject = currentShared;

            if (!m_PolyMesh.IsValid())
            {
                if (currentShared != null)
                {
                    m_PolyMesh.InitializeWithUnityMesh(currentShared);
                    SynchronizeWithMeshRenderer();
                }
            }
            else
            {
                if (m_Mode == Mode.Mesh)
                {
                    if (currentShared == null || currentShared.vertexCount != m_PolyMesh.vertexCount)
                        SynchronizeWithMeshRenderer();
                }
                else
                {
                    bool mismatch = currentShared != null && currentShared.vertexCount != m_PolyMesh.vertexCount;
                    bool missingAvs = m_MeshRenderer != null && m_MeshRenderer.additionalVertexStreams == null;
                    if (currentShared == null || mismatch || missingAvs)
                        SynchronizeWithMeshRenderer();
                }
            }

            m_Initialized = true;
        }

        internal void SetMesh(Mesh unityMesh)
        {
            if (m_SkinMeshRenderer != null)
            {
#if UNITY_EDITOR
                if (!Application.isPlaying)
                    Undo.RecordObject(m_SkinMeshRenderer, "Apply Polybrush Skinned Mesh");
#endif
                m_SkinMeshRenderer.sharedMesh = unityMesh;
                return;
            }

            if (m_MeshFilter == null)
                m_MeshFilter = GetComponent<MeshFilter>();

            if (m_MeshFilter != null)
            {
#if UNITY_EDITOR
                if (!Application.isPlaying)
                    Undo.RecordObject(m_MeshFilter, "Apply Polybrush Mesh");
#endif
                m_MeshFilter.sharedMesh = unityMesh;
            }
        }

        internal void SetAdditionalVertexStreams(Mesh vertexStreams)
        {
            if (m_MeshRenderer == null)
                m_MeshRenderer = GetComponent<MeshRenderer>();

            if (m_MeshRenderer != null)
                m_MeshRenderer.additionalVertexStreams = vertexStreams;
        }

        internal void SynchronizeWithMeshRenderer()
        {
            if (m_PolyMesh == null || !m_PolyMesh.IsValid())
                return;

            m_PolyMesh.UpdateMeshFromData();
            Mesh generated = m_PolyMesh.mesh;

            if (m_SkinMeshRenderer != null)
            {
                if (m_SkinMeshRef != null && generated != null)
                {
                    var weights = m_SkinMeshRef.boneWeights;
                    if (weights != null && weights.Length == generated.vertexCount)
                        generated.boneWeights = weights;
                    var poses = m_SkinMeshRef.bindposes;
                    if (poses != null && poses.Length > 0)
                        generated.bindposes = poses;
                }

                SetMesh(generated);
                return;
            }

            if (m_Mode == Mode.Mesh)
            {
                SetMesh(generated);
                SetAdditionalVertexStreams(null);
            }
            else
            {
                if (!CanApplyAdditionalVertexStreams())
                {
                    if (hasAppliedAdditionalVertexStreams)
                        RemoveAdditionalVertexStreams();

                    Debug.LogWarningFormat(
                        "Warning! The GameObject \"{0}\" cannot apply it's 'Additional Vertex Streams' mesh, because it's base mesh has changed and has a different vertex count.",
                        gameObject.name);
                    return;
                }

                SetAdditionalVertexStreams(generated);
            }
        }

        internal bool CanApplyAdditionalVertexStreams()
        {
            if (m_Type == ObjectType.SkinnedMesh)
                return false;

            if (m_PolyMesh == null || !m_PolyMesh.IsValid())
                return false;

            if (m_MeshFilter == null)
                m_MeshFilter = GetComponent<MeshFilter>();

            if (m_MeshFilter != null && m_MeshFilter.sharedMesh != null &&
                m_MeshFilter.sharedMesh.vertexCount != m_PolyMesh.vertexCount)
            {
                return false;
            }

            return true;
        }

        internal void RemoveAdditionalVertexStreams()
        {
            SetAdditionalVertexStreams(null);
        }

        void UpdateMode(Mode newMode)
        {
            if (m_Type == ObjectType.SkinnedMesh)
            {
                m_Mode = Mode.Mesh;
                return;
            }

            m_Mode = newMode;

            if (m_Mode == Mode.AdditionalVertexStream)
            {
                if (m_OriginalMeshObject != null)
                    SetMesh(m_OriginalMeshObject);
                SynchronizeWithMeshRenderer();
            }
            else
            {
                RemoveAdditionalVertexStreams();
                SynchronizeWithMeshRenderer();
            }
        }

        void OnDestroy()
        {
            Mesh ownedMesh = m_PolyMesh != null && m_PolyMesh.ownsMesh ? m_PolyMesh.mesh : null;
            if (m_PolyMesh != null)
            {
                m_PolyMesh.ClearBuffers();
                PolyMeshUtility.ClearCache(m_PolyMesh);
            }

#if UNITY_EDITOR
            if (Application.isEditor && !Application.isPlaying && Time.frameCount > 0)
            {
                if (m_MeshFilter != null && m_OriginalMeshObject != null && m_MeshFilter.sharedMesh != m_OriginalMeshObject)
                    m_MeshFilter.sharedMesh = m_OriginalMeshObject;

                if (m_MeshRenderer != null && m_MeshRenderer.additionalVertexStreams != null)
                    m_MeshRenderer.additionalVertexStreams = null;
            }
#endif

            if (ownedMesh != null && ownedMesh != m_OriginalMeshObject && ownedMesh != m_SkinMeshRef)
            {
#if UNITY_EDITOR
                if (!EditorUtility.IsPersistent(ownedMesh))
                {
                    if (Application.isPlaying)
                        Destroy(ownedMesh);
                    else
                        DestroyImmediate(ownedMesh);
                }
#else
                if (Application.isPlaying)
                    Destroy(ownedMesh);
                else
                    DestroyImmediate(ownedMesh);
#endif
                m_PolyMesh.ownsMesh = false;
            }
        }
    }
}
