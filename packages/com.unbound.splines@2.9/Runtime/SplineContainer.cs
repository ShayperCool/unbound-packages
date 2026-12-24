using System;
using System.Collections.Generic;
using Unity.Mathematics;

namespace UnityEngine.Splines
{
    [AddComponentMenu("Splines/Spline Container")]
    [ExecuteAlways]
    [HelpURL("https://docs.unity3d.com/Packages/com.unity.splines@latest/index.html?subfolder=/manual/spline-component.html")]
    [Icon("Packages/com.unity.splines/Editor/Editor Resources/Icons/SplineComponent.png")]
    public sealed class SplineContainer : MonoBehaviour, ISplineContainer, ISerializationCallbackReceiver
    {
        [SerializeField, HideInInspector]
        private Spline m_Spline;

        [SerializeField]
        private Spline[] m_Splines = new Spline[] { new Spline() };

        [SerializeField]
        private KnotLinkCollection m_Knots = new KnotLinkCollection();

        [NonSerialized]
        private float4x4 m_CachedLocalToWorld;

        [NonSerialized]
        private bool m_HasCachedTransform;

        [NonSerialized]
        private bool m_IsUniformScale;

        [NonSerialized]
        private Spline[] m_WorldSplinesCache;

        [NonSerialized]
        private int[] m_WorldSplinesVersion;

        public static event Action<SplineContainer, int> SplineAdded;
        public static event Action<SplineContainer, int> SplineRemoved;
        public static event Action<SplineContainer, int, int> SplineReordered;

        public IReadOnlyList<Spline> Splines
        {
            get
            {
                if (m_Splines == null)
                    m_Splines = Array.Empty<Spline>();
                return m_Splines;
            }
            set
            {
                var prev = m_Splines ?? Array.Empty<Spline>();
                if (value == null)
                {
                    m_Splines = Array.Empty<Spline>();
                }
                else
                {
                    var next = new Spline[value.Count];
                    for (int i = 0; i < value.Count; i++)
                        next[i] = value[i] ?? new Spline();
                    m_Splines = next;
                }

                InvalidateWorldCache();

                if (m_Splines.Length > prev.Length)
                {
                    for (int i = prev.Length; i < m_Splines.Length; i++)
                        SplineAdded?.Invoke(this, i);
                }
                else if (m_Splines.Length < prev.Length)
                {
                    for (int i = prev.Length - 1; i >= m_Splines.Length; i--)
                        SplineRemoved?.Invoke(this, i);
                }
            }
        }

        public Spline this[int index] => m_Splines[index];

        public Spline Spline
        {
            get
            {
                if (m_Splines == null || m_Splines.Length == 0)
                    m_Splines = new Spline[] { new Spline() };
                if (m_Splines[0] == null)
                    m_Splines[0] = new Spline();
                return m_Splines[0];
            }
            set
            {
                if (m_Splines == null || m_Splines.Length == 0)
                    m_Splines = new Spline[] { value ?? new Spline() };
                else
                    m_Splines[0] = value ?? new Spline();
                InvalidateWorldCache();
            }
        }

        public KnotLinkCollection KnotLinkCollection
        {
            get
            {
                if (m_Knots == null)
                    m_Knots = new KnotLinkCollection();
                return m_Knots;
            }
        }

        internal void SetSplinesSilent(IReadOnlyList<Spline> value)
        {
            if (value == null)
            {
                m_Splines = Array.Empty<Spline>();
            }
            else
            {
                var next = new Spline[value.Count];
                for (int i = 0; i < value.Count; i++)
                    next[i] = value[i] ?? new Spline();
                m_Splines = next;
            }
            InvalidateWorldCache();
        }

        internal static void RaiseSplineAdded(SplineContainer container, int index)
        {
            SplineAdded?.Invoke(container, index);
        }

        internal static void RaiseSplineRemoved(SplineContainer container, int index)
        {
            SplineRemoved?.Invoke(container, index);
        }

        internal static void RaiseSplineReordered(SplineContainer container, int prevIndex, int newIndex)
        {
            SplineReordered?.Invoke(container, prevIndex, newIndex);
        }

        private void OnDestroy()
        {
            InvalidateWorldCache();
            m_WorldSplinesCache = null;
            m_WorldSplinesVersion = null;
        }

        private void InvalidateWorldCache()
        {
            m_HasCachedTransform = false;
            if (m_WorldSplinesVersion != null)
            {
                for (int i = 0; i < m_WorldSplinesVersion.Length; i++)
                    m_WorldSplinesVersion[i] = -1;
            }
        }

        private float4x4 RefreshTransformState()
        {
            float4x4 l2w = (float4x4)transform.localToWorldMatrix;
            if (!m_HasCachedTransform || !MathUtility.All(l2w, m_CachedLocalToWorld))
            {
                m_CachedLocalToWorld = l2w;
                m_HasCachedTransform = true;

                float3 c0 = l2w.c0.xyz;
                float3 c1 = l2w.c1.xyz;
                float3 c2 = l2w.c2.xyz;
                float sx = math.lengthsq(c0);
                float sy = math.lengthsq(c1);
                float sz = math.lengthsq(c2);
                float maxS = math.max(sx, math.max(sy, sz));
                float tol = math.max(1e-5f, maxS * 1e-4f);
                m_IsUniformScale = math.abs(sx - sy) <= tol
                    && math.abs(sy - sz) <= tol
                    && math.abs(math.dot(c0, c1)) <= tol
                    && math.abs(math.dot(c1, c2)) <= tol
                    && math.abs(math.dot(c0, c2)) <= tol;

                if (m_WorldSplinesVersion != null)
                {
                    for (int i = 0; i < m_WorldSplinesVersion.Length; i++)
                        m_WorldSplinesVersion[i] = -1;
                }
            }
            return l2w;
        }

        private Spline GetWorldSpaceSplineCached(int splineIndex, Spline localSpline, float4x4 l2w)
        {
            int count = m_Splines != null ? m_Splines.Length : 0;
            if (m_WorldSplinesCache == null || m_WorldSplinesCache.Length != count)
            {
                m_WorldSplinesCache = new Spline[count];
                m_WorldSplinesVersion = new int[count];
                for (int i = 0; i < count; i++)
                    m_WorldSplinesVersion[i] = -1;
            }

            if (m_WorldSplinesCache[splineIndex] != null && m_WorldSplinesVersion[splineIndex] == localSpline.m_Version)
                return m_WorldSplinesCache[splineIndex];

            var worldSpline = m_WorldSplinesCache[splineIndex];
            if (worldSpline == null)
            {
                worldSpline = new Spline(localSpline.Count, localSpline.Closed);
                m_WorldSplinesCache[splineIndex] = worldSpline;
            }

            worldSpline.CopyTransformedNoNotify(localSpline, l2w);
            m_WorldSplinesVersion[splineIndex] = localSpline.m_Version;
            return worldSpline;
        }

        private Spline GetValidSpline(int splineIndex)
        {
            if (m_Splines == null || splineIndex < 0 || splineIndex >= m_Splines.Length)
                return null;
            return m_Splines[splineIndex];
        }

        public void Warmup()
        {
            if (m_Splines == null)
                return;
            float4x4 l2w = RefreshTransformState();
            for (int i = 0; i < m_Splines.Length; i++)
            {
                if (m_Splines[i] != null)
                {
                    m_Splines[i].Warmup();
                    if (!m_IsUniformScale)
                        GetWorldSpaceSplineCached(i, m_Splines[i], l2w);
                }
            }
        }

        public bool Evaluate(float t, out float3 position, out float3 tangent, out float3 upVector)
        {
            return Evaluate(0, t, out position, out tangent, out upVector);
        }

        public bool Evaluate(int splineIndex, float t, out float3 position, out float3 tangent, out float3 upVector)
        {
            var spline = GetValidSpline(splineIndex);
            if (spline == null || spline.Count < 1)
            {
                position = float3.zero;
                tangent = float3.zero;
                upVector = new float3(0f, 1f, 0f);
                return false;
            }

            float4x4 l2w = RefreshTransformState();
            if (!m_IsUniformScale)
                return GetWorldSpaceSplineCached(splineIndex, spline, l2w).Evaluate(t, out position, out tangent, out upVector);

            if (!spline.Evaluate(t, out float3 lp, out float3 lt, out float3 lu))
            {
                position = float3.zero;
                tangent = float3.zero;
                upVector = new float3(0f, 1f, 0f);
                return false;
            }

            position = math.transform(l2w, lp);
            tangent = math.rotate(l2w, lt);
            upVector = MathUtility.SafeNormalize(math.rotate(l2w, lu), new float3(0f, 1f, 0f));
            return true;
        }

        private int FindOwnedSplineIndex<T>(T spline) where T : ISpline
        {
            if (spline is Spline managedSpline && m_Splines != null)
            {
                for (int i = 0; i < m_Splines.Length; i++)
                {
                    if (ReferenceEquals(m_Splines[i], managedSpline))
                        return i;
                }
            }
            return -1;
        }

        public bool Evaluate<T>(T spline, float t, out float3 position, out float3 tangent, out float3 upVector)
            where T : ISpline
        {
            if (spline == null || spline.Count < 1)
            {
                position = float3.zero;
                tangent = float3.zero;
                upVector = new float3(0f, 1f, 0f);
                return false;
            }

            int ownedIdx = FindOwnedSplineIndex(spline);
            if (ownedIdx >= 0)
                return Evaluate(ownedIdx, t, out position, out tangent, out upVector);

            float4x4 l2w = RefreshTransformState();
            if (!m_IsUniformScale)
            {
                using (var worldNative = new NativeSpline(spline, l2w, cacheUpVectors: false, allocator: Unity.Collections.Allocator.Temp))
                    return worldNative.Evaluate(t, out position, out tangent, out upVector);
            }

            if (!spline.Evaluate(t, out float3 lp, out float3 lt, out float3 lu))
            {
                position = float3.zero;
                tangent = float3.zero;
                upVector = new float3(0f, 1f, 0f);
                return false;
            }

            position = math.transform(l2w, lp);
            tangent = math.rotate(l2w, lt);
            upVector = MathUtility.SafeNormalize(math.rotate(l2w, lu), new float3(0f, 1f, 0f));
            return true;
        }

        public float3 EvaluatePosition(float t) => EvaluatePosition(0, t);

        public float3 EvaluatePosition(int splineIndex, float t)
        {
            var spline = GetValidSpline(splineIndex);
            if (spline == null || spline.Count < 1)
                return float3.zero;

            float4x4 l2w = RefreshTransformState();
            if (!m_IsUniformScale)
                return GetWorldSpaceSplineCached(splineIndex, spline, l2w).EvaluatePosition(t);

            return math.transform(l2w, spline.EvaluatePosition(t));
        }

        public float3 EvaluatePosition<T>(T spline, float t) where T : ISpline
        {
            if (spline == null || spline.Count < 1)
                return float3.zero;
            int ownedIdx = FindOwnedSplineIndex(spline);
            if (ownedIdx >= 0)
                return EvaluatePosition(ownedIdx, t);

            float4x4 l2w = RefreshTransformState();
            if (!m_IsUniformScale)
            {
                using (var worldNative = new NativeSpline(spline, l2w, cacheUpVectors: false, allocator: Unity.Collections.Allocator.Temp))
                    return worldNative.EvaluatePosition(t);
            }
            return math.transform(l2w, spline.EvaluatePosition(t));
        }

        public float3 EvaluateTangent(float t) => EvaluateTangent(0, t);

        public float3 EvaluateTangent(int splineIndex, float t)
        {
            var spline = GetValidSpline(splineIndex);
            if (spline == null || spline.Count < 2)
                return float3.zero;

            float4x4 l2w = RefreshTransformState();
            if (!m_IsUniformScale)
                return GetWorldSpaceSplineCached(splineIndex, spline, l2w).EvaluateTangent(t);

            return math.rotate(l2w, spline.EvaluateTangent(t));
        }

        public float3 EvaluateTangent<T>(T spline, float t) where T : ISpline
        {
            if (spline == null || spline.Count < 2)
                return float3.zero;
            int ownedIdx = FindOwnedSplineIndex(spline);
            if (ownedIdx >= 0)
                return EvaluateTangent(ownedIdx, t);

            float4x4 l2w = RefreshTransformState();
            if (!m_IsUniformScale)
            {
                using (var worldNative = new NativeSpline(spline, l2w, cacheUpVectors: false, allocator: Unity.Collections.Allocator.Temp))
                    return worldNative.EvaluateTangent(t);
            }
            return math.rotate(l2w, spline.EvaluateTangent(t));
        }

        public float3 EvaluateUpVector(float t) => EvaluateUpVector(0, t);

        public float3 EvaluateUpVector(int splineIndex, float t)
        {
            var spline = GetValidSpline(splineIndex);
            if (spline == null || spline.Count < 1)
                return new float3(0f, 1f, 0f);

            float4x4 l2w = RefreshTransformState();
            if (!m_IsUniformScale)
                return GetWorldSpaceSplineCached(splineIndex, spline, l2w).EvaluateUpVector(t);

            return MathUtility.SafeNormalize(math.rotate(l2w, spline.EvaluateUpVector(t)), new float3(0f, 1f, 0f));
        }

        public float3 EvaluateUpVector<T>(T spline, float t) where T : ISpline
        {
            if (spline == null || spline.Count < 1)
                return new float3(0f, 1f, 0f);
            int ownedIdx = FindOwnedSplineIndex(spline);
            if (ownedIdx >= 0)
                return EvaluateUpVector(ownedIdx, t);

            float4x4 l2w = RefreshTransformState();
            if (!m_IsUniformScale)
            {
                using (var worldNative = new NativeSpline(spline, l2w, cacheUpVectors: false, allocator: Unity.Collections.Allocator.Temp))
                    return worldNative.EvaluateUpVector(t);
            }
            return MathUtility.SafeNormalize(math.rotate(l2w, spline.EvaluateUpVector(t)), new float3(0f, 1f, 0f));
        }

        public float3 EvaluateAcceleration(float t) => EvaluateAcceleration(0, t);

        public float3 EvaluateAcceleration(int splineIndex, float t)
        {
            var spline = GetValidSpline(splineIndex);
            if (spline == null || spline.Count < 2)
                return float3.zero;

            float4x4 l2w = RefreshTransformState();
            if (!m_IsUniformScale)
                return GetWorldSpaceSplineCached(splineIndex, spline, l2w).EvaluateAcceleration(t);

            return math.rotate(l2w, spline.EvaluateAcceleration(t));
        }

        public float3 EvaluateAcceleration<T>(T spline, float t) where T : ISpline
        {
            if (spline == null || spline.Count < 2)
                return float3.zero;
            int ownedIdx = FindOwnedSplineIndex(spline);
            if (ownedIdx >= 0)
                return EvaluateAcceleration(ownedIdx, t);

            float4x4 l2w = RefreshTransformState();
            if (!m_IsUniformScale)
            {
                using (var worldNative = new NativeSpline(spline, l2w, cacheUpVectors: false, allocator: Unity.Collections.Allocator.Temp))
                    return worldNative.EvaluateAcceleration(t);
            }
            return math.rotate(l2w, spline.EvaluateAcceleration(t));
        }

        public float CalculateLength() => CalculateLength(0);

        public float CalculateLength(int splineIndex)
        {
            var spline = GetValidSpline(splineIndex);
            if (spline == null || spline.Count < 2)
                return 0f;

            float4x4 l2w = RefreshTransformState();
            if (!m_IsUniformScale)
                return GetWorldSpaceSplineCached(splineIndex, spline, l2w).GetLength();

            return SplineUtility.CalculateLength(spline, l2w);
        }

        public void OnBeforeSerialize()
        {
        }

        public void OnAfterDeserialize()
        {
            if ((m_Splines == null || m_Splines.Length == 0) && m_Spline != null && m_Spline.Count > 0)
            {
                m_Splines = new Spline[] { m_Spline };
                m_Spline = new Spline();
            }
            if (m_Splines == null)
                m_Splines = Array.Empty<Spline>();
            if (m_Knots == null)
                m_Knots = new KnotLinkCollection();
            InvalidateWorldCache();
        }
    }
}
