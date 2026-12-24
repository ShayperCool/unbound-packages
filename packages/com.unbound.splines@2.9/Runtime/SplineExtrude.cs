using System;
using System.Collections.Generic;
using Unity.Mathematics;
using UnityEngine.Splines.ExtrusionShapes;

namespace UnityEngine.Splines
{
    [AddComponentMenu("Splines/Spline Extrude")]
    [ExecuteAlways]
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    [HelpURL("https://docs.unity3d.com/Packages/com.unity.splines@latest/index.html?subfolder=/manual/extrude-component.html")]
    public class SplineExtrude : MonoBehaviour
    {
        [SerializeField]
        private SplineContainer m_Container;

        [SerializeField]
        private Mesh m_TargetMesh;

        [SerializeField]
        private bool m_RebuildOnSplineChange = true;

        [SerializeField]
        private int m_RebuildFrequency = 30;

        [SerializeField]
        private bool m_UpdateColliders = true;

        [SerializeField]
        private int m_Sides = 8;

        [SerializeField]
        private float m_SegmentsPerUnit = 4f;

        [SerializeField]
        private bool m_Capped = true;

        [SerializeField]
        private float m_Radius = 0.25f;

        [SerializeField]
        private Vector2 m_Range = new Vector2(0f, 1f);

        [SerializeField]
        private bool m_FlipNormals;

        [SerializeReference]
        private IExtrudeShape m_Shape;

        [NonSerialized]
        private Mesh m_OwnedMesh;

        [NonSerialized]
        private bool m_RebuildRequested;

        [NonSerialized]
        private float m_NextScheduledRebuild;

        public SplineContainer Container
        {
            get => m_Container;
            set => m_Container = value;
        }

        [Obsolete("Use Container instead.", false)]
        public SplineContainer container => Container;

        public bool RebuildOnSplineChange
        {
            get => m_RebuildOnSplineChange;
            set => m_RebuildOnSplineChange = value;
        }

        [Obsolete("Use RebuildOnSplineChange instead.", false)]
        public bool rebuildOnSplineChange => RebuildOnSplineChange;

        public int RebuildFrequency
        {
            get => m_RebuildFrequency;
            set => m_RebuildFrequency = math.max(1, value);
        }

        [Obsolete("Use RebuildFrequency instead.", false)]
        public int rebuildFrequency => RebuildFrequency;

        public float SegmentsPerUnit
        {
            get => m_SegmentsPerUnit;
            set => m_SegmentsPerUnit = math.max(0.0001f, value);
        }

        [Obsolete("Use SegmentsPerUnit instead.", false)]
        public float segmentsPerUnit => SegmentsPerUnit;

        public bool Capped
        {
            get => m_Capped;
            set => m_Capped = value;
        }

        [Obsolete("Use Capped instead.", false)]
        public bool capped => Capped;

        public float Radius
        {
            get => m_Radius;
            set => m_Radius = math.max(0.00001f, value);
        }

        [Obsolete("Use Radius instead.", false)]
        public float radius => Radius;

        public int Sides
        {
            get => m_Sides;
            set
            {
                m_Sides = math.max(2, value);
                if (m_Shape is Circle circle)
                    circle.SideCount = m_Sides;
            }
        }

        [Obsolete("Use Sides instead.", false)]
        public int sides => Sides;

        public Vector2 Range
        {
            get => m_Range;
            set => m_Range = new Vector2(math.min(value.x, value.y), math.max(value.x, value.y));
        }

        [Obsolete("Use Range instead.", false)]
        public Vector2 range => Range;

        public bool FlipNormals
        {
            get => m_FlipNormals;
            set => m_FlipNormals = value;
        }

        public Mesh targetMesh
        {
            get => m_TargetMesh;
            set => m_TargetMesh = value;
        }

        public Spline Spline => m_Container != null ? m_Container.Spline : null;

        [Obsolete("Use Spline instead.", false)]
        public Spline spline => Spline;

        public IReadOnlyList<Spline> Splines => m_Container != null ? m_Container.Splines : Array.Empty<Spline>();

        internal IExtrudeShape Shape
        {
            get
            {
                if (m_Shape == null)
                    m_Shape = new Circle { SideCount = math.max(2, m_Sides) };
                return m_Shape;
            }
            set => m_Shape = value;
        }

        private void Reset()
        {
            TryGetComponent(out m_Container);
            m_Shape = new Circle { SideCount = m_Sides };
        }

        private void OnEnable()
        {
            if (m_Container == null)
                TryGetComponent(out m_Container);
            Spline.Changed += OnSplineChanged;
        }

        private void OnDisable()
        {
            Spline.Changed -= OnSplineChanged;
        }

        private void OnDestroy()
        {
            if (m_OwnedMesh != null)
            {
                if (Application.isPlaying)
                    Destroy(m_OwnedMesh);
                else
                    DestroyImmediate(m_OwnedMesh);
                m_OwnedMesh = null;
            }
        }

        private void OnSplineChanged(Spline spline, int knotIndex, SplineModification modificationType)
        {
            if (!m_RebuildOnSplineChange || m_Container == null || m_Container.Splines == null)
                return;
            for (int i = 0; i < m_Container.Splines.Count; i++)
            {
                if (ReferenceEquals(m_Container.Splines[i], spline))
                {
                    m_RebuildRequested = true;
                    break;
                }
            }
        }

        private void Update()
        {
            if (m_RebuildRequested && Time.realtimeSinceStartup >= m_NextScheduledRebuild)
            {
                m_RebuildRequested = false;
                m_NextScheduledRebuild = Time.realtimeSinceStartup + 1f / math.max(1, m_RebuildFrequency);
                Rebuild();
            }
        }

        public void Rebuild()
        {
            if (m_Container == null || m_Container.Splines == null || m_Container.Splines.Count == 0)
                return;

            Mesh mesh = m_TargetMesh;
            if (mesh == null)
            {
                if (TryGetComponent<MeshFilter>(out var mf) && mf.sharedMesh != null)
                {
                    mesh = mf.sharedMesh;
                }
                else
                {
                    if (m_OwnedMesh == null)
                        m_OwnedMesh = new Mesh { name = "SplineExtrudeMesh" };
                    mesh = m_OwnedMesh;
                }
            }

            if (m_Shape == null)
                m_Shape = new Circle { SideCount = math.max(2, m_Sides) };
            else if (m_Shape is Circle c)
                c.SideCount = math.max(2, m_Sides);

            SplineMesh.ExtrudeMultiple(
                m_Container.Splines,
                mesh,
                m_Radius,
                m_SegmentsPerUnit,
                m_Capped,
                new float2(m_Range.x, m_Range.y),
                m_FlipNormals,
                m_Shape);

            if (TryGetComponent<MeshFilter>(out var filter))
                filter.sharedMesh = mesh;

#if UNITY_PHYSICS_MODULE
            if (m_UpdateColliders && TryGetComponent<MeshCollider>(out var meshCollider))
            {
                meshCollider.sharedMesh = null;
                meshCollider.sharedMesh = mesh;
            }
#endif
        }
    }
}
