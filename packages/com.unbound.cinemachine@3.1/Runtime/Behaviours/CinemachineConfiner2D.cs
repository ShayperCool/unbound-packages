#if CINEMACHINE_PHYSICS_2D
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Serialization;

namespace Unity.Cinemachine
{
    [DisallowMultipleComponent]
    [ExecuteAlways]
    public partial class CinemachineConfiner2D : CinemachineExtension
    {
        [FormerlySerializedAs("m_BoundingShape2D")]
        public Collider2D BoundingShape2D;

        [FormerlySerializedAs("m_Damping")]
        public float Damping = 0f;

        public float SlowingDistance = 0f;

        public OversizeWindowSettings OversizeWindow = new OversizeWindowSettings
        {
            Enabled = false,
            MaxWindowSize = 0f,
            Padding = 0f,
        };

        [SerializeField]
        [HideInInspector]
        [FormerlySerializedAs("m_MaxWindowSize")]
        private float m_LegacyMaxWindowSize = -2f;

        [Serializable]
        public partial struct OversizeWindowSettings
        {
            public bool Enabled;
            public float MaxWindowSize;
            public float Padding;
        }

        private class VcamExtraState : VcamExtraStateBase
        {
            public Vector3 PreviousDisplacement;
            public Vector3 DampedDisplacement;
            public float CachedHalfHeight = -1f;
            public float CachedAspect = -1f;
            public Vector2 CachedScale = new Vector2(-1f, -1f);
            public readonly List<Vector2[]> ConfinedPaths = new List<Vector2[]>(4);
            public readonly List<int> ConfinedCounts = new List<int>(4);
            public bool ConfinedIsAabb;
            public Vector2 AabbMin;
            public Vector2 AabbMax;
        }

        private bool m_Baked;
        private Collider2D m_BakedCollider;
        private readonly List<Vector2[]> m_RawPaths = new List<Vector2[]>(4);
        private Vector2 m_RawMin;
        private Vector2 m_RawMax;
        private bool m_RawIsRect;
        private readonly List<VcamExtraState> m_ScratchExtras = new List<VcamExtraState>(4);

        public CinemachineConfiner2D() { }

        public bool BoundingShapeIsBaked => m_Baked && m_BakedCollider == BoundingShape2D && m_RawPaths.Count > 0;

        public override float GetMaxDampTime() => Damping;

        public void InvalidateBoundingShapeCache()
        {
            m_Baked = false;
            m_BakedCollider = null;
            m_RawPaths.Clear();
            InvalidateLensCache();
        }

        public void InvalidateCache() => InvalidateBoundingShapeCache();

        public void InvalidateLensCache()
        {
            GetAllExtraStates(m_ScratchExtras);
            for (int i = 0; i < m_ScratchExtras.Count; i++)
            {
                m_ScratchExtras[i].CachedHalfHeight = -1f;
                m_ScratchExtras[i].CachedAspect = -1f;
            }
            m_ScratchExtras.Clear();
        }

        public bool CameraWasDisplaced(CinemachineVirtualCameraBase vcam)
        {
            return GetCameraDisplacementDistance(vcam) > 0f;
        }

        public float GetCameraDisplacementDistance(CinemachineVirtualCameraBase vcam)
        {
            return GetExtraState<VcamExtraState>(vcam).PreviousDisplacement.magnitude;
        }

        public static float CalculateHalfFrustumHeight(in LensSettings lens, in float cameraPosLocalZ)
        {
            if (lens.Orthographic)
                return Mathf.Abs(lens.OrthographicSize);
            float dist = Mathf.Abs(cameraPosLocalZ);
            return dist * Mathf.Tan(lens.FieldOfView * 0.5f * Mathf.Deg2Rad);
        }

        public bool BakeBoundingShape(CinemachineVirtualCameraBase vcam, float maxTimeInSeconds)
        {
            m_RawPaths.Clear();
            m_Baked = false;
            m_BakedCollider = BoundingShape2D;
            if (BoundingShape2D == null)
                return false;

            if (BoundingShape2D is PolygonCollider2D poly)
            {
                int pc = poly.pathCount;
                for (int i = 0; i < pc; i++)
                {
                    Vector2[] pts = poly.GetPath(i);
                    if (pts != null && pts.Length >= 3)
                        m_RawPaths.Add(pts);
                }
            }
            else if (BoundingShape2D is CompositeCollider2D comp)
            {
                int pc = comp.pathCount;
                for (int i = 0; i < pc; i++)
                {
                    int n = comp.GetPathPointCount(i);
                    if (n >= 3)
                    {
                        var pts = new Vector2[n];
                        comp.GetPath(i, pts);
                        m_RawPaths.Add(pts);
                    }
                }
            }

            if (m_RawPaths.Count == 0)
                return false;

            m_RawMin = new Vector2(float.MaxValue, float.MaxValue);
            m_RawMax = new Vector2(float.MinValue, float.MinValue);
            for (int p = 0; p < m_RawPaths.Count; p++)
            {
                var pts = m_RawPaths[p];
                for (int i = 0; i < pts.Length; i++)
                {
                    if (pts[i].x < m_RawMin.x) m_RawMin.x = pts[i].x;
                    if (pts[i].y < m_RawMin.y) m_RawMin.y = pts[i].y;
                    if (pts[i].x > m_RawMax.x) m_RawMax.x = pts[i].x;
                    if (pts[i].y > m_RawMax.y) m_RawMax.y = pts[i].y;
                }
            }

            m_RawIsRect = false;
            if (m_RawPaths.Count == 1 && m_RawPaths[0].Length == 4)
            {
                var pts = m_RawPaths[0];
                bool allOnCorners = true;
                for (int i = 0; i < 4; i++)
                {
                    bool xMatch = Mathf.Abs(pts[i].x - m_RawMin.x) < 1e-4f || Mathf.Abs(pts[i].x - m_RawMax.x) < 1e-4f;
                    bool yMatch = Mathf.Abs(pts[i].y - m_RawMin.y) < 1e-4f || Mathf.Abs(pts[i].y - m_RawMax.y) < 1e-4f;
                    if (!xMatch || !yMatch) { allOnCorners = false; break; }
                }
                m_RawIsRect = allOnCorners;
            }

            m_Baked = true;
            if (vcam != null)
            {
                var extra = GetExtraState<VcamExtraState>(vcam);
                extra.CachedHalfHeight = -1f;
                extra.CachedAspect = -1f;
            }
            return true;
        }

        private static float SignedArea(Vector2[] pts)
        {
            float area = 0f;
            int n = pts.Length;
            for (int i = 0; i < n; i++)
            {
                Vector2 a = pts[i];
                Vector2 b = pts[(i + 1) % n];
                area += (a.x * b.y - b.x * a.y);
            }
            return area * 0.5f;
        }

        private static void ShrinkPolygonInward(Vector2[] src, float shrinkX, float shrinkY, Vector2[] dst)
        {
            int n = src.Length;
            bool ccw = SignedArea(src) >= 0f;

            // Compute inward edge offset lines and intersect adjacent offset edges
            Vector2 boundsMin = new Vector2(float.MaxValue, float.MaxValue);
            Vector2 boundsMax = new Vector2(float.MinValue, float.MinValue);
            for (int i = 0; i < n; i++)
            {
                if (src[i].x < boundsMin.x) boundsMin.x = src[i].x;
                if (src[i].y < boundsMin.y) boundsMin.y = src[i].y;
                if (src[i].x > boundsMax.x) boundsMax.x = src[i].x;
                if (src[i].y > boundsMax.y) boundsMax.y = src[i].y;
            }
            Vector2 center = (boundsMin + boundsMax) * 0.5f;
            float maxOffset = Mathf.Max(shrinkX, shrinkY) * 2f;

            for (int i = 0; i < n; i++)
            {
                Vector2 prev = src[(i - 1 + n) % n];
                Vector2 cur = src[i];
                Vector2 next = src[(i + 1) % n];

                Vector2 e0 = cur - prev;
                Vector2 e1 = next - cur;
                float l0 = e0.magnitude;
                float l1 = e1.magnitude;
                if (l0 < 1e-5f || l1 < 1e-5f)
                {
                    dst[i] = cur;
                    continue;
                }
                e0 /= l0;
                e1 /= l1;

                // Inward normals (CCW: left normal (-ey, ex); CW: right normal (ey, -ex))
                Vector2 n0 = ccw ? new Vector2(-e0.y, e0.x) : new Vector2(e0.y, -e0.x);
                Vector2 n1 = ccw ? new Vector2(-e1.y, e1.x) : new Vector2(e1.y, -e1.x);

                // Support distance of axis-aligned box (shrinkX, shrinkY) along inward normal
                float d0 = Mathf.Abs(n0.x) * shrinkX + Mathf.Abs(n0.y) * shrinkY;
                float d1 = Mathf.Abs(n1.x) * shrinkX + Mathf.Abs(n1.y) * shrinkY;

                Vector2 p0 = prev + n0 * d0;
                Vector2 p1 = cur + n1 * d1;

                // Intersect line (p0, e0) with line (p1, e1)
                float denom = e0.x * e1.y - e0.y * e1.x;
                Vector2 vertex;
                if (Mathf.Abs(denom) > 1e-4f)
                {
                    Vector2 dp = p1 - p0;
                    float t = (dp.x * e1.y - dp.y * e1.x) / denom;
                    vertex = p0 + e0 * t;
                    // Clamp extreme miter spikes
                    Vector2 disp = vertex - cur;
                    if (maxOffset > 0f && disp.sqrMagnitude > maxOffset * maxOffset)
                        vertex = cur + disp.normalized * maxOffset;
                }
                else
                {
                    vertex = cur + (n0 + n1).normalized * ((d0 + d1) * 0.5f);
                }

                // Clamp within shrunken AABB so degenerate oversize polygons collapse cleanly to center
                float minX = boundsMin.x + shrinkX;
                float maxX = boundsMax.x - shrinkX;
                float minY = boundsMin.y + shrinkY;
                float maxY = boundsMax.y - shrinkY;
                if (minX > maxX) minX = maxX = center.x;
                if (minY > maxY) minY = maxY = center.y;
                dst[i] = new Vector2(Mathf.Clamp(vertex.x, minX, maxX), Mathf.Clamp(vertex.y, minY, maxY));
            }
        }

        private void EnsureConfinedShape(VcamExtraState extra, float halfH, float aspect, Vector2 lossyScale)
        {
            float sx = Mathf.Max(0.0001f, Mathf.Abs(lossyScale.x));
            float sy = Mathf.Max(0.0001f, Mathf.Abs(lossyScale.y));
            if (Mathf.Abs(extra.CachedHalfHeight - halfH) < 1e-4f
                && Mathf.Abs(extra.CachedAspect - aspect) < 1e-4f
                && Mathf.Abs(extra.CachedScale.x - sx) < 1e-4f
                && Mathf.Abs(extra.CachedScale.y - sy) < 1e-4f)
                return;

            extra.CachedHalfHeight = halfH;
            extra.CachedAspect = aspect;
            extra.CachedScale = new Vector2(sx, sy);

            float effHalfH = halfH;
            if (OversizeWindow.Enabled && OversizeWindow.MaxWindowSize > 0f)
                effHalfH = Mathf.Min(effHalfH, OversizeWindow.MaxWindowSize * 0.5f);

            // Convert world-space frustum half-extents into collider local-space units
            float pad = OversizeWindow.Enabled ? Mathf.Max(0f, OversizeWindow.Padding) : 0f;
            float shrinkY = Mathf.Max(0f, (effHalfH + pad) / sy);
            float shrinkX = Mathf.Max(0f, (effHalfH * aspect + pad) / sx);

            if (m_RawIsRect)
            {
                extra.ConfinedIsAabb = true;
                float cx = (m_RawMin.x + m_RawMax.x) * 0.5f;
                float cy = (m_RawMin.y + m_RawMax.y) * 0.5f;
                float minX = m_RawMin.x + shrinkX;
                float maxX = m_RawMax.x - shrinkX;
                float minY = m_RawMin.y + shrinkY;
                float maxY = m_RawMax.y - shrinkY;
                if (minX > maxX) { minX = maxX = cx; }
                if (minY > maxY) { minY = maxY = cy; }
                extra.AabbMin = new Vector2(minX, minY);
                extra.AabbMax = new Vector2(maxX, maxY);
                return;
            }

            extra.ConfinedIsAabb = false;
            int pathCount = m_RawPaths.Count;
            while (extra.ConfinedPaths.Count < pathCount)
            {
                extra.ConfinedPaths.Add(null);
                extra.ConfinedCounts.Add(0);
            }
            while (extra.ConfinedPaths.Count > pathCount)
            {
                extra.ConfinedPaths.RemoveAt(extra.ConfinedPaths.Count - 1);
                extra.ConfinedCounts.RemoveAt(extra.ConfinedCounts.Count - 1);
            }

            for (int p = 0; p < pathCount; p++)
            {
                var src = m_RawPaths[p];
                int n = src.Length;
                if (extra.ConfinedPaths[p] == null || extra.ConfinedPaths[p].Length < n)
                    extra.ConfinedPaths[p] = new Vector2[n];
                extra.ConfinedCounts[p] = n;
                ShrinkPolygonInward(src, shrinkX, shrinkY, extra.ConfinedPaths[p]);
            }
        }

        private static bool PointInPolygon(Vector2 p, Vector2[] poly, int count)
        {
            bool inside = false;
            for (int i = 0, j = count - 1; i < count; j = i++)
            {
                Vector2 a = poly[i];
                Vector2 b = poly[j];
                if (((a.y > p.y) != (b.y > p.y)) &&
                    (p.x < (b.x - a.x) * (p.y - a.y) / (b.y - a.y + 1e-12f) + a.x))
                {
                    inside = !inside;
                }
            }
            return inside;
        }

        private static Vector2 ClosestPointOnAllPolygons(Vector2 p, List<Vector2[]> paths, List<int> counts)
        {
            int pc = paths.Count;
            for (int k = 0; k < pc; k++)
            {
                if (counts[k] >= 3 && PointInPolygon(p, paths[k], counts[k]))
                    return p;
            }

            Vector2 best = p;
            float bestDistSq = float.MaxValue;
            for (int k = 0; k < pc; k++)
            {
                var poly = paths[k];
                int count = counts[k];
                for (int i = 0; i < count; i++)
                {
                    Vector2 a = poly[i];
                    Vector2 b = poly[(i + 1) % count];
                    float t = p.ClosestPointOnSegment(a, b);
                    Vector2 proj = a + (b - a) * t;
                    float d2 = (proj - p).sqrMagnitude;
                    if (d2 < bestDistSq)
                    {
                        bestDistSq = d2;
                        best = proj;
                    }
                }
            }
            return best;
        }

        public override void OnTargetObjectWarped(CinemachineVirtualCameraBase vcam, Transform target, Vector3 positionDelta)
        {
            var extra = GetExtraState<VcamExtraState>(vcam);
            extra.PreviousDisplacement = Vector3.zero;
            extra.DampedDisplacement = Vector3.zero;
        }

        protected override void PostPipelineStageCallback(
            CinemachineVirtualCameraBase vcam, CinemachineCore.Stage stage, ref CameraState state, float deltaTime)
        {
            if (stage != CinemachineCore.Stage.Body || BoundingShape2D == null)
                return;

            if (!BoundingShapeIsBaked)
            {
                if (!BakeBoundingShape(vcam, 0.1f))
                    return;
            }

            var extra = GetExtraState<VcamExtraState>(vcam);
            Transform shapeTf = BoundingShape2D.transform;
            Vector3 worldPos = state.GetCorrectedPosition();
            Vector3 localPos = shapeTf.InverseTransformPoint(worldPos);
            Vector3 lossy = shapeTf.lossyScale;

            float halfH = CalculateHalfFrustumHeight(in state.Lens, localPos.z * Mathf.Abs(lossy.z));
            float aspect = state.Lens.Aspect;
            EnsureConfinedShape(extra, halfH, aspect, new Vector2(lossy.x, lossy.y));

            Vector2 p2 = new Vector2(localPos.x, localPos.y);
            Vector2 clamped2;
            if (extra.ConfinedIsAabb)
            {
                clamped2 = new Vector2(
                    Mathf.Clamp(p2.x, extra.AabbMin.x, extra.AabbMax.x),
                    Mathf.Clamp(p2.y, extra.AabbMin.y, extra.AabbMax.y));
            }
            else
            {
                clamped2 = ClosestPointOnAllPolygons(p2, extra.ConfinedPaths, extra.ConfinedCounts);
            }

            Vector3 clampedWorld = shapeTf.TransformPoint(new Vector3(clamped2.x, clamped2.y, localPos.z));
            Vector3 displacement = clampedWorld - worldPos;
            displacement.z = 0f;

            if (Damping > 0.0001f && deltaTime >= 0f && vcam.PreviousStateIsValid)
            {
                Vector3 delta = displacement - extra.DampedDisplacement;
                extra.DampedDisplacement += Damper.Damp(delta, Damping, deltaTime);
            }
            else
            {
                extra.DampedDisplacement = displacement;
            }

            extra.PreviousDisplacement = extra.DampedDisplacement;
            state.PositionCorrection += extra.DampedDisplacement;
        }
    }
}
#endif
