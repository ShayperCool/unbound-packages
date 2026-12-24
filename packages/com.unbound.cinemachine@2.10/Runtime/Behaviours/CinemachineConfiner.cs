// MIT License - Copyright (c) 2026 Unbound Contributors
using System.Collections.Generic;
using Cinemachine.Utility;
using UnityEngine;

namespace Cinemachine
{
    [DocumentationSorting(DocumentationSortingAttribute.Level.UserRef)]
    [AddComponentMenu("")]
    [SaveDuringPlay]
    [ExecuteAlways]
    [DisallowMultipleComponent]
    [HelpURL("https://docs.unity3d.com/Packages/com.unity.cinemachine@2.10/manual/CinemachineConfiner.html")]
    public class CinemachineConfiner : CinemachineExtension
    {
        public enum Mode
        {
            Confine2D = 0,
            Confine3D = 1
        }

        [Tooltip("The confiner can operate using a 2D bounding shape or a 3D bounding volume")]
        public Mode m_ConfineMode = Mode.Confine2D;

#if CINEMACHINE_PHYSICS
        [Tooltip("The volume within which the camera is to be contained")]
        public Collider m_BoundingVolume;
#endif

#if CINEMACHINE_PHYSICS_2D
        [Tooltip("The 2D shape within which the camera is to be contained")]
        public Collider2D m_BoundingShape2D;
#endif

        [Tooltip("If camera is orthographic, screen edges will be confined to the volume. If not checked, then only the camera center will be confined")]
        public bool m_ConfineScreenEdges = true;

        [Tooltip("How gradually to return the camera to the bounding volume if it goes beyond the borders. Higher numbers are more gradual.")]
        [Range(0f, 10f)]
        public float m_Damping = 0f;

        private class VcamExtraState
        {
            public Vector3 m_previousDisplacement;
            public float confinerDisplacement;
        }

#if CINEMACHINE_PHYSICS_2D
        private List<List<Vector2>> m_pathCache;
        private int m_pathTotalPointCount;
        private Collider2D m_BoundingShape2DCache;
#endif

        public bool IsValid
        {
            get
            {
#if CINEMACHINE_PHYSICS
                if (m_ConfineMode == Mode.Confine3D && m_BoundingVolume != null && m_BoundingVolume.enabled && m_BoundingVolume.gameObject.activeInHierarchy)
                    return true;
#endif
#if CINEMACHINE_PHYSICS_2D
                if (m_ConfineMode == Mode.Confine2D && m_BoundingShape2D != null && m_BoundingShape2D.enabled && m_BoundingShape2D.gameObject.activeInHierarchy)
                    return true;
#endif
                return false;
            }
        }

        public bool CameraWasDisplaced(CinemachineVirtualCameraBase vcam)
        {
            return GetCameraDisplacementDistance(vcam) > 0f;
        }

        public float GetCameraDisplacementDistance(CinemachineVirtualCameraBase vcam)
        {
            return GetExtraState<VcamExtraState>(vcam).confinerDisplacement;
        }

        private void OnValidate()
        {
            m_Damping = Mathf.Max(0f, m_Damping);
        }

        protected override void ConnectToVcam(bool connect)
        {
            base.ConnectToVcam(connect);
        }

        public override float GetMaxDampTime() => m_Damping;

        protected override void PostPipelineStageCallback(
            CinemachineVirtualCameraBase vcam,
            CinemachineCore.Stage stage, ref CameraState state, float deltaTime)
        {
            if (!IsValid)
                return;

            if (stage == CinemachineCore.Stage.Body)
            {
                Vector3 displacement;
                if (m_ConfineScreenEdges && state.Lens.Orthographic)
                    displacement = ConfineScreenEdges(vcam, ref state);
                else
                    displacement = ConfinePoint(state.CorrectedPosition);

                VcamExtraState extra = GetExtraState<VcamExtraState>(vcam);
                if (m_Damping > 0f && deltaTime >= 0f && VirtualCamera.PreviousStateIsValid)
                {
                    Vector3 delta = displacement - extra.m_previousDisplacement;
                    delta = Damper.Damp(delta, m_Damping, deltaTime);
                    displacement = extra.m_previousDisplacement + delta;
                }
                extra.m_previousDisplacement = displacement;
                state.PositionCorrection += displacement;
                extra.confinerDisplacement = displacement.magnitude;
            }
        }

        public void InvalidatePathCache()
        {
#if CINEMACHINE_PHYSICS_2D
            m_pathCache = null;
            m_BoundingShape2DCache = null;
#endif
        }

#if CINEMACHINE_PHYSICS_2D
        private bool ValidatePathCache()
        {
            if (m_BoundingShape2DCache != m_BoundingShape2D)
            {
                InvalidatePathCache();
                m_BoundingShape2DCache = m_BoundingShape2D;
            }

            if (m_BoundingShape2D == null)
                return false;

            if (m_pathCache != null && m_pathCache.Count > 0)
                return true;

            m_pathCache = new List<List<Vector2>>();
            m_pathTotalPointCount = 0;

            if (m_BoundingShape2D is PolygonCollider2D poly)
            {
                for (int i = 0; i < poly.pathCount; ++i)
                {
                    Vector2[] pts = poly.GetPath(i);
                    var list = new List<Vector2>(pts.Length);
                    for (int j = 0; j < pts.Length; ++j)
                        list.Add(pts[j]);
                    m_pathCache.Add(list);
                    m_pathTotalPointCount += pts.Length;
                }
                return m_pathCache.Count > 0;
            }
            if (m_BoundingShape2D is CompositeCollider2D comp)
            {
                Vector2[] pts = new Vector2[comp.pointCount];
                for (int i = 0; i < comp.pathCount; ++i)
                {
                    int n = comp.GetPath(i, pts);
                    var list = new List<Vector2>(n);
                    for (int j = 0; j < n; ++j)
                        list.Add(pts[j]);
                    m_pathCache.Add(list);
                    m_pathTotalPointCount += n;
                }
                return m_pathCache.Count > 0;
            }
            return false;
        }
#endif

        private Vector3 ConfinePoint(Vector3 camPos)
        {
#if CINEMACHINE_PHYSICS
            if (m_ConfineMode == Mode.Confine3D && m_BoundingVolume != null)
            {
                return m_BoundingVolume.ClosestPoint(camPos) - camPos;
            }
#endif
#if CINEMACHINE_PHYSICS_2D
            if (m_ConfineMode == Mode.Confine2D && m_BoundingShape2D != null)
            {
                Vector2 p = camPos;
                if (m_BoundingShape2D.OverlapPoint(p))
                    return Vector3.zero;
                if (!ValidatePathCache())
                    return Vector3.zero;

                Vector2 localP = m_BoundingShape2D.transform.InverseTransformPoint(camPos);
                Vector2 closest = localP;
                float bestDist = float.MaxValue;
                for (int i = 0; i < m_pathCache.Count; ++i)
                {
                    var path = m_pathCache[i];
                    int count = path.Count;
                    for (int j = 0; j < count; ++j)
                    {
                        Vector2 v0 = path[j];
                        Vector2 v1 = path[(j + 1) % count];
                        Vector2 c = ConfinerOven.ClosestPointOnSegment2D(localP, v0, v1);
                        float d = (localP - c).sqrMagnitude;
                        if (d < bestDist)
                        {
                            bestDist = d;
                            closest = c;
                        }
                    }
                }
                Vector3 worldClosest = m_BoundingShape2D.transform.TransformPoint(closest);
                return new Vector3(worldClosest.x - camPos.x, worldClosest.y - camPos.y, 0f);
            }
#endif
            return Vector3.zero;
        }

        private Vector3 ConfineScreenEdges(CinemachineVirtualCameraBase vcam, ref CameraState state)
        {
            Quaternion rot = state.CorrectedOrientation;
            float dy = state.Lens.OrthographicSize;
            float dx = dy * state.Lens.Aspect;
            Vector3 vx = (rot * Vector3.right) * dx;
            Vector3 vy = (rot * Vector3.up) * dy;

            Vector3 displacement = Vector3.zero;
            Vector3 camPos = state.CorrectedPosition;
            Vector3 lastD = Vector3.zero;
            const int kMaxIter = 12;
            for (int i = 0; i < kMaxIter; ++i)
            {
                Vector3 d = ConfinePoint((camPos - vy) - vx);
                if (d.AlmostZero())
                    d = ConfinePoint((camPos + vy) + vx);
                if (d.AlmostZero())
                    d = ConfinePoint((camPos - vy) + vx);
                if (d.AlmostZero())
                    d = ConfinePoint((camPos + vy) - vx);
                if (d.AlmostZero())
                    break;
                if ((d + lastD).AlmostZero())
                {
                    displacement += d * 0.5f;
                    break;
                }
                displacement += d;
                camPos += d;
                lastD = d;
            }
            return displacement;
        }
    }
}
