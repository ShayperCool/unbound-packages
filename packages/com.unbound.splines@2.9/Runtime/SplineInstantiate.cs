using System;
using System.Collections.Generic;
using Unity.Mathematics;
using UnityEngine.Serialization;

namespace UnityEngine.Splines
{
    [AddComponentMenu("Splines/Spline Instantiate")]
    [ExecuteInEditMode]
    [HelpURL("https://docs.unity3d.com/Packages/com.unity.splines@latest/index.html?subfolder=/manual/instantiate-component.html")]
    public class SplineInstantiate : SplineComponent
    {
        [Serializable]
        public struct InstantiableItem
        {
            [Obsolete("Use Prefab instead.", false)]
            [HideInInspector]
            public GameObject prefab;

            public GameObject Prefab;

            [Obsolete("Use Probability instead.", false)]
            [HideInInspector]
            public float probability;

            public float Probability;
        }

        public enum Method
        {
            InstanceCount = 0,
            SpacingDistance = 1,
            LinearDistance = 2
        }

        public enum Space
        {
            Spline = 0,
            Local = 1,
            World = 2
        }

        public enum OffsetSpace
        {
            Spline = 0,
            Local = 1,
            World = 2,
            Object = 3
        }

        [Serializable]
        internal struct Vector3Offset
        {
            [Flags]
            public enum Setup
            {
                None = 0,
                HasOffset = 1,
                HasCustomSpace = 2
            }

            public Setup setup;
            public Vector3 min;
            public Vector3 max;
            public bool randomX;
            public bool randomY;
            public bool randomZ;
            public OffsetSpace space;

            public bool hasOffset => (setup & Setup.HasOffset) != 0;

            public Vector3 Evaluate(System.Random rng)
            {
                float rx = (randomX || min.x != max.x) ? math.lerp(min.x, max.x, (float)rng.NextDouble()) : min.x;
                float ry = (randomY || min.y != max.y) ? math.lerp(min.y, max.y, (float)rng.NextDouble()) : min.y;
                float rz = (randomZ || min.z != max.z) ? math.lerp(min.z, max.z, (float)rng.NextDouble()) : min.z;
                return new Vector3(rx, ry, rz);
            }
        }

        [SerializeField]
        private SplineContainer m_Container;

        [SerializeField]
        private List<InstantiableItem> m_ItemsToInstantiate = new List<InstantiableItem>();

        [SerializeField]
        private Method m_Method = Method.SpacingDistance;

        [SerializeField]
        private Space m_Space = Space.Spline;

        [SerializeField]
        private Vector2 m_Spacing = new Vector2(1f, 1f);

        [SerializeField]
        private AlignAxis m_Up = AlignAxis.YAxis;

        [SerializeField]
        private AlignAxis m_Forward = AlignAxis.ZAxis;

        [SerializeField]
        private Vector3Offset m_PositionOffset;

        [SerializeField]
        private Vector3Offset m_RotationOffset;

        [SerializeField]
        private Vector3Offset m_ScaleOffset = new Vector3Offset
        {
            min = Vector3.one,
            max = Vector3.one
        };

        [SerializeField, HideInInspector]
        [FormerlySerializedAs("m_Instances")]
        private List<GameObject> m_DeprecatedInstances = new List<GameObject>();

        [SerializeField]
        private bool m_AutoRefresh = true;

        [SerializeField]
        private int m_Seed;

        [NonSerialized]
        private GameObject m_InstancesRoot;

        [NonSerialized]
        private bool m_SplineDirty;

        public SplineContainer Container
        {
            get => m_Container;
            set
            {
                m_Container = value;
                SetDirty();
            }
        }

        [Obsolete("Use Container instead.", false)]
        public SplineContainer container => Container;

        public InstantiableItem[] itemsToInstantiate
        {
            get => m_ItemsToInstantiate != null ? m_ItemsToInstantiate.ToArray() : Array.Empty<InstantiableItem>();
            set
            {
                m_ItemsToInstantiate = value != null ? new List<InstantiableItem>(value) : new List<InstantiableItem>();
                SetDirty();
            }
        }

        public Method InstantiateMethod
        {
            get => m_Method;
            set
            {
                m_Method = value;
                SetDirty();
            }
        }

        [Obsolete("Use InstantiateMethod instead.", false)]
        public Method method => InstantiateMethod;

        public Space CoordinateSpace
        {
            get => m_Space;
            set
            {
                m_Space = value;
                SetDirty();
            }
        }

        [Obsolete("Use CoordinateSpace instead.", false)]
        public Space space => CoordinateSpace;

        public float MinSpacing
        {
            get => m_Spacing.x;
            set
            {
                m_Spacing.x = value;
                SetDirty();
            }
        }

        public float MaxSpacing
        {
            get => m_Spacing.y;
            set
            {
                m_Spacing.y = value;
                SetDirty();
            }
        }

        public AlignAxis UpAxis
        {
            get => m_Up;
            set
            {
                m_Up = value;
                SetDirty();
            }
        }

        [Obsolete("Use UpAxis instead.", false)]
        public AlignAxis upAxis => UpAxis;

        public AlignAxis ForwardAxis
        {
            get => m_Forward;
            set
            {
                m_Forward = value;
                SetDirty();
            }
        }

        [Obsolete("Use ForwardAxis instead.", false)]
        public AlignAxis forwardAxis => ForwardAxis;

        public Vector3 MinPositionOffset
        {
            get => m_PositionOffset.min;
            set
            {
                m_PositionOffset.min = value;
                m_PositionOffset.setup |= Vector3Offset.Setup.HasOffset;
                SetDirty();
            }
        }

        [Obsolete("Use MinPositionOffset instead.", false)]
        public Vector3 minPositionOffset => MinPositionOffset;

        public Vector3 MaxPositionOffset
        {
            get => m_PositionOffset.max;
            set
            {
                m_PositionOffset.max = value;
                m_PositionOffset.setup |= Vector3Offset.Setup.HasOffset;
                SetDirty();
            }
        }

        [Obsolete("Use MaxPositionOffset instead.", false)]
        public Vector3 maxPositionOffset => MaxPositionOffset;

        public OffsetSpace PositionSpace
        {
            get => m_PositionOffset.space;
            set
            {
                m_PositionOffset.space = value;
                m_PositionOffset.setup |= Vector3Offset.Setup.HasCustomSpace;
                SetDirty();
            }
        }

        [Obsolete("Use PositionSpace instead.", false)]
        public OffsetSpace positionSpace => PositionSpace;

        public Vector3 MinRotationOffset
        {
            get => m_RotationOffset.min;
            set
            {
                m_RotationOffset.min = value;
                m_RotationOffset.setup |= Vector3Offset.Setup.HasOffset;
                SetDirty();
            }
        }

        [Obsolete("Use MinRotationOffset instead.", false)]
        public Vector3 minRotationOffset => MinRotationOffset;

        public Vector3 MaxRotationOffset
        {
            get => m_RotationOffset.max;
            set
            {
                m_RotationOffset.max = value;
                m_RotationOffset.setup |= Vector3Offset.Setup.HasOffset;
                SetDirty();
            }
        }

        [Obsolete("Use MaxRotationOffset instead.", false)]
        public Vector3 maxRotationOffset => MaxRotationOffset;

        public OffsetSpace RotationSpace
        {
            get => m_RotationOffset.space;
            set
            {
                m_RotationOffset.space = value;
                m_RotationOffset.setup |= Vector3Offset.Setup.HasCustomSpace;
                SetDirty();
            }
        }

        [Obsolete("Use RotationSpace instead.", false)]
        public OffsetSpace rotationSpace => RotationSpace;

        public Vector3 MinScaleOffset
        {
            get => m_ScaleOffset.min;
            set
            {
                m_ScaleOffset.min = value;
                m_ScaleOffset.setup |= Vector3Offset.Setup.HasOffset;
                SetDirty();
            }
        }

        [Obsolete("Use MinScaleOffset instead.", false)]
        public Vector3 minScaleOffset => MinScaleOffset;

        public Vector3 MaxScaleOffset
        {
            get => m_ScaleOffset.max;
            set
            {
                m_ScaleOffset.max = value;
                m_ScaleOffset.setup |= Vector3Offset.Setup.HasOffset;
                SetDirty();
            }
        }

        [Obsolete("Use MaxScaleOffset instead.", false)]
        public Vector3 maxScaleOffset => MaxScaleOffset;

        public OffsetSpace ScaleSpace
        {
            get => m_ScaleOffset.space;
            set
            {
                m_ScaleOffset.space = value;
                m_ScaleOffset.setup |= Vector3Offset.Setup.HasCustomSpace;
                SetDirty();
            }
        }

        [Obsolete("Use ScaleSpace instead.", false)]
        public OffsetSpace scaleSpace => ScaleSpace;

        public int Seed
        {
            get => m_Seed;
            set
            {
                m_Seed = value;
                SetDirty();
            }
        }

        private string RootName => "root-" + GetInstanceID();

        private void OnEnable()
        {
            Spline.Changed += OnSplineModified;
            if (m_AutoRefresh && m_Container != null && m_ItemsToInstantiate != null && m_ItemsToInstantiate.Count > 0)
                UpdateInstances();
        }

        private void OnDisable()
        {
            Spline.Changed -= OnSplineModified;
        }

        private void OnSplineModified(Spline spline, int knotIndex, SplineModification mod)
        {
            if (!m_AutoRefresh || m_Container == null || m_Container.Splines == null)
                return;
            for (int i = 0; i < m_Container.Splines.Count; i++)
            {
                if (ReferenceEquals(m_Container.Splines[i], spline))
                {
                    m_SplineDirty = true;
                    break;
                }
            }
        }

        private void Update()
        {
            if (m_SplineDirty && m_AutoRefresh)
            {
                m_SplineDirty = false;
                UpdateInstances();
            }
        }

        public void SetDirty()
        {
            m_SplineDirty = true;
        }

        public void Randomize()
        {
            m_Seed = UnityEngine.Random.Range(int.MinValue, int.MaxValue);
            UpdateInstances();
        }

        private GameObject FindOrCreateRoot()
        {
            if (m_InstancesRoot != null)
                return m_InstancesRoot;

            string expectedName = RootName;
            for (int i = 0; i < transform.childCount; i++)
            {
                var child = transform.GetChild(i);
                if (child.name == expectedName)
                {
                    m_InstancesRoot = child.gameObject;
                    return m_InstancesRoot;
                }
            }

            m_InstancesRoot = new GameObject(expectedName);
            m_InstancesRoot.transform.SetParent(transform, false);
            return m_InstancesRoot;
        }

        private static void DestroyObjectImmediateSafe(Object obj)
        {
            if (obj == null)
                return;
            if (obj is GameObject go)
                go.transform.SetParent(null, false);
            if (Application.isPlaying)
                Destroy(obj);
            else
                DestroyImmediate(obj);
        }

        public void Clear()
        {
            if (m_DeprecatedInstances != null && m_DeprecatedInstances.Count > 0)
            {
                for (int i = m_DeprecatedInstances.Count - 1; i >= 0; i--)
                    DestroyObjectImmediateSafe(m_DeprecatedInstances[i]);
                m_DeprecatedInstances.Clear();
            }

            if (m_InstancesRoot == null)
            {
                string expectedName = RootName;
                for (int i = 0; i < transform.childCount; i++)
                {
                    var child = transform.GetChild(i);
                    if (child.name == expectedName)
                    {
                        m_InstancesRoot = child.gameObject;
                        break;
                    }
                }
            }

            if (m_InstancesRoot != null)
            {
                var toDestroy = m_InstancesRoot;
                m_InstancesRoot = null;
                DestroyObjectImmediateSafe(toDestroy);
            }
        }

        private GameObject PickPrefab(System.Random rng, float totalProb)
        {
            if (m_ItemsToInstantiate == null || m_ItemsToInstantiate.Count == 0)
                return null;

            if (totalProb <= 0f)
            {
                int idx = rng.Next(0, m_ItemsToInstantiate.Count);
                return GetItemPrefab(m_ItemsToInstantiate[idx]);
            }

            float sample = (float)rng.NextDouble() * totalProb;
            float acc = 0f;
            for (int i = 0; i < m_ItemsToInstantiate.Count; i++)
            {
                var item = m_ItemsToInstantiate[i];
                float prob = GetItemProbability(item);
                acc += math.max(0f, prob);
                if (sample <= acc)
                    return GetItemPrefab(item);
            }
            return GetItemPrefab(m_ItemsToInstantiate[m_ItemsToInstantiate.Count - 1]);
        }

        private static GameObject GetItemPrefab(InstantiableItem item)
        {
#pragma warning disable CS0618
            return item.Prefab != null ? item.Prefab : item.prefab;
#pragma warning restore CS0618
        }

        private static float GetItemProbability(InstantiableItem item)
        {
#pragma warning disable CS0618
            return item.Probability > 0f ? item.Probability : item.probability;
#pragma warning restore CS0618
        }

        public void UpdateInstances()
        {
            Clear();
            m_SplineDirty = false;

            if (m_Container == null || m_Container.Splines == null || m_Container.Splines.Count == 0)
                return;
            if (m_ItemsToInstantiate == null || m_ItemsToInstantiate.Count == 0)
                return;

            float totalProb = 0f;
            bool anyValidPrefab = false;
            for (int i = 0; i < m_ItemsToInstantiate.Count; i++)
            {
                if (GetItemPrefab(m_ItemsToInstantiate[i]) != null)
                    anyValidPrefab = true;
                totalProb += math.max(0f, GetItemProbability(m_ItemsToInstantiate[i]));
            }
            if (!anyValidPrefab)
                return;

            var root = FindOrCreateRoot();
            var rng = new System.Random(m_Seed);

            float3 remappedForward = GetAxis(m_Forward);
            float3 remappedUp = GetAxis(m_Up);
            quaternion invAxisRemap = math.inverse(quaternion.LookRotationSafe(remappedForward, remappedUp));

            for (int s = 0; s < m_Container.Splines.Count; s++)
            {
                var spline = m_Container.Splines[s];
                if (spline == null || spline.Count < 2)
                    continue;

                float splineLen = m_Container.CalculateLength(s);
                if (splineLen <= 1e-6f)
                    continue;

                if (m_Method == Method.InstanceCount)
                {
                    int minCount = math.max(0, (int)math.round(m_Spacing.x));
                    int maxCount = math.max(minCount, (int)math.round(m_Spacing.y));
                    int count = minCount == maxCount ? minCount : rng.Next(minCount, maxCount + 1);
                    for (int i = 0; i < count; i++)
                    {
                        float t = count <= 1 ? 0f : (spline.Closed ? i / (float)count : i / (float)(count - 1));
                        SpawnAt(s, t, root.transform, rng, totalProb, invAxisRemap);
                    }
                }
                else if (m_Method == Method.SpacingDistance)
                {
                    float minStep = math.max(1e-3f, m_Spacing.x);
                    float maxStep = math.max(minStep, m_Spacing.y);
                    float dist = 0f;
                    int safety = 0;
                    while (dist <= splineLen + 1e-4f && safety < 10000)
                    {
                        float t = math.clamp(dist / splineLen, 0f, 1f);
                        SpawnAt(s, t, root.transform, rng, totalProb, invAxisRemap);
                        float step = minStep == maxStep ? minStep : math.lerp(minStep, maxStep, (float)rng.NextDouble());
                        dist += math.max(1e-3f, step);
                        safety++;
                    }
                }
                else // LinearDistance
                {
                    float minStep = math.max(1e-3f, m_Spacing.x);
                    float maxStep = math.max(minStep, m_Spacing.y);
                    float t = 0f;
                    int safety = 0;
                    while (safety < 10000)
                    {
                        SpawnAt(s, t, root.transform, rng, totalProb, invAxisRemap);
                        float step = minStep == maxStep ? minStep : math.lerp(minStep, maxStep, (float)rng.NextDouble());
                        spline.GetPointAtLinearDistance(t, step, out float nextT);
                        if (nextT <= t + 1e-5f || nextT >= 1f)
                            break;
                        t = nextT;
                        safety++;
                    }
                }
            }
        }

        private void SpawnAt(
            int splineIndex,
            float t,
            Transform parent,
            System.Random rng,
            float totalProb,
            quaternion invAxisRemap)
        {
            var prefab = PickPrefab(rng, totalProb);
            if (prefab == null)
                return;

            m_Container.Evaluate(splineIndex, t, out float3 pos, out float3 tangent, out float3 up);
            float3 fwd = MathUtility.SafeNormalize(tangent, new float3(0f, 0f, 1f));
            float3 upDir = MathUtility.SafeNormalize(up, new float3(0f, 1f, 0f));

            Quaternion baseRot;
            switch (m_Space)
            {
                case Space.World:
                    baseRot = Quaternion.identity;
                    break;
                case Space.Local:
                    baseRot = m_Container.transform.rotation;
                    break;
                case Space.Spline:
                default:
                    baseRot = math.mul(quaternion.LookRotationSafe(fwd, upDir), invAxisRemap);
                    break;
            }

            Vector3 worldPos = new Vector3(pos.x, pos.y, pos.z);
            if (m_PositionOffset.hasOffset || m_PositionOffset.min != Vector3.zero || m_PositionOffset.max != Vector3.zero)
            {
                Vector3 offset = m_PositionOffset.Evaluate(rng);
                switch (m_PositionOffset.space)
                {
                    case OffsetSpace.World:
                        worldPos += offset;
                        break;
                    case OffsetSpace.Local:
                        worldPos += m_Container.transform.TransformVector(offset);
                        break;
                    case OffsetSpace.Spline:
                    case OffsetSpace.Object:
                    default:
                        worldPos += baseRot * offset;
                        break;
                }
            }

            Quaternion finalRot = baseRot;
            if (m_RotationOffset.hasOffset || m_RotationOffset.min != Vector3.zero || m_RotationOffset.max != Vector3.zero)
            {
                Vector3 rotEuler = m_RotationOffset.Evaluate(rng);
                Quaternion deltaRot = Quaternion.Euler(rotEuler);
                finalRot = m_RotationOffset.space == OffsetSpace.World ? deltaRot * baseRot : baseRot * deltaRot;
            }

            var instance = Instantiate(prefab, worldPos, finalRot, parent);

            if (m_ScaleOffset.hasOffset || m_ScaleOffset.min != Vector3.one || m_ScaleOffset.max != Vector3.one)
            {
                Vector3 scaleMul = m_ScaleOffset.Evaluate(rng);
                Vector3 baseScale = instance.transform.localScale;
                instance.transform.localScale = new Vector3(
                    baseScale.x * scaleMul.x,
                    baseScale.y * scaleMul.y,
                    baseScale.z * scaleMul.z);
            }
        }
    }
}
