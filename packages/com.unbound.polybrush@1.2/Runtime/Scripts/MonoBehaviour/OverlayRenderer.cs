// MIT License - Copyright (c) 2026 Unbound Engine Contributors

using System.Collections.Generic;
using UnityEngine;

namespace UnityEngine.Polybrush
{
    [ExecuteInEditMode]
    internal class OverlayRenderer : ZoomOverride
    {
        [SerializeField]
        private Material _overlayMaterial;

        [SerializeField]
        private Material _billboardMaterial;

        private Mesh m_OverlayMesh;
        private Mesh m_BillboardMesh;
        private Gradient m_ColorGradient;
        private readonly List<int> m_WeightedIndices = new List<int>(256);

        private Color[] m_OverlayColors;
        private Vector3[] m_BillboardVerts;
        private Vector2[] m_BillboardUv0;
        private Vector2[] m_BillboardUv1;
        private Color[] m_BillboardColors;
        private int[] m_BillboardTris;
        private bool m_HasActiveBillboards;

        internal bool fullColor { get; set; }

        internal Material overlayMaterial
        {
            get
            {
                if (_overlayMaterial == null)
                {
                    Shader shader = Shader.Find("Hidden/Polybrush/Overlay");
                    if (shader != null)
                    {
                        _overlayMaterial = new Material(shader)
                        {
                            hideFlags = HideFlags.HideAndDontSave
                        };
                        _overlayMaterial.SetFloat("_Alpha", 0.5f);
                    }
                }
                return _overlayMaterial;
            }
        }

        internal Material billboardMaterial
        {
            get
            {
                if (_billboardMaterial == null)
                {
                    Shader shader = Shader.Find("Hidden/Polybrush/VertexBillboard");
                    if (shader != null)
                    {
                        _billboardMaterial = new Material(shader)
                        {
                            hideFlags = HideFlags.HideAndDontSave
                        };
                        _billboardMaterial.SetFloat("_Scale", 2.0f);
                    }
                }
                return _billboardMaterial;
            }
        }

        internal override void SetMesh(PolyMesh polyMesh)
        {
            if (ReferenceEquals(mesh, polyMesh))
                return;

            base.SetMesh(polyMesh);
            DestroyOverlayMeshes();
            if (polyMesh != null)
            {
                m_OverlayMesh = PolyMeshUtility.CreateOverlayMesh(polyMesh);
                m_OverlayColors = polyMesh.vertexCount > 0 ? new Color[polyMesh.vertexCount] : null;
                m_BillboardMesh = new Mesh { name = "PolybrushVertexBillboards" };
                m_BillboardMesh.MarkDynamic();
                m_HasActiveBillboards = false;
            }
        }

        internal void SetGradient(Gradient gradient)
        {
            m_ColorGradient = gradient;
        }

        internal override void SetWeights(float[] vertexWeights, float strength)
        {
            base.SetWeights(vertexWeights, strength);

            if (mesh == null || mesh.vertices == null)
                return;

            if (m_OverlayMesh == null)
                m_OverlayMesh = PolyMeshUtility.CreateOverlayMesh(mesh);

            int vCount = mesh.vertices.Length;
            if (m_OverlayMesh != null)
            {
                m_OverlayMesh.vertices = mesh.vertices;
                if (m_OverlayColors == null || m_OverlayColors.Length != vCount)
                    m_OverlayColors = new Color[vCount];

                m_WeightedIndices.Clear();
                for (int i = 0; i < vCount; i++)
                {
                    float w = (vertexWeights != null && i < vertexWeights.Length) ? vertexWeights[i] : 0f;
                    if (w > 0.0001f)
                    {
                        m_WeightedIndices.Add(i);
                        Color c = m_ColorGradient != null
                            ? m_ColorGradient.Evaluate(Mathf.Clamp01(w))
                            : Color.Lerp(Color.cyan, Color.green, Mathf.Clamp01(w));
                        c.a = fullColor ? 1f : Mathf.Clamp01(w * Mathf.Max(strength, 0.25f));
                        m_OverlayColors[i] = c;
                    }
                    else
                    {
                        m_OverlayColors[i] = PolyMeshUtility.clear;
                    }
                }

                m_OverlayMesh.colors = m_OverlayColors;
            }

            if (m_WeightedIndices.Count > 0)
            {
                if (m_BillboardMesh == null)
                {
                    m_BillboardMesh = new Mesh { name = "PolybrushVertexBillboards" };
                    m_BillboardMesh.MarkDynamic();
                }

                PolyMeshUtility.UpdateVertexBillboardMesh(
                    m_BillboardMesh,
                    mesh,
                    m_WeightedIndices,
                    ref m_BillboardVerts,
                    ref m_BillboardUv0,
                    ref m_BillboardUv1,
                    ref m_BillboardColors,
                    ref m_BillboardTris);
                m_HasActiveBillboards = true;
            }
            else
            {
                m_HasActiveBillboards = false;
            }
        }

        void OnRenderObject()
        {
#if UNITY_EDITOR
            Camera cam = Camera.current;
            if (cam == null || cam.cameraType != CameraType.SceneView)
                return;

            Matrix4x4 matrix = transform.localToWorldMatrix;

            if (m_OverlayMesh != null && overlayMaterial != null)
            {
                overlayMaterial.SetPass(0);
                Graphics.DrawMeshNow(m_OverlayMesh, matrix);
            }

            if (m_HasActiveBillboards && m_BillboardMesh != null && billboardMaterial != null)
            {
                billboardMaterial.SetPass(0);
                Graphics.DrawMeshNow(m_BillboardMesh, matrix);
            }
#endif
        }

        void OnDestroy()
        {
            DestroyOverlayMeshes();
            if (_overlayMaterial != null)
            {
                DestroyOwnedObject(_overlayMaterial);
                _overlayMaterial = null;
            }
            if (_billboardMaterial != null)
            {
                DestroyOwnedObject(_billboardMaterial);
                _billboardMaterial = null;
            }
        }

        void DestroyOverlayMeshes()
        {
            if (m_OverlayMesh != null)
            {
                DestroyOwnedObject(m_OverlayMesh);
                m_OverlayMesh = null;
            }
            if (m_BillboardMesh != null)
            {
                DestroyOwnedObject(m_BillboardMesh);
                m_BillboardMesh = null;
            }
            m_BillboardVerts = null;
            m_HasActiveBillboards = false;
        }

        static void DestroyOwnedObject(Object obj)
        {
            if (obj == null)
                return;
            if (Application.isPlaying)
                Destroy(obj);
            else
                DestroyImmediate(obj);
        }
    }
}
