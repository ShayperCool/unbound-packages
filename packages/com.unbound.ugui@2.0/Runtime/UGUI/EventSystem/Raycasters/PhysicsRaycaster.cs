// Clean-room Unbound UGUI PhysicsRaycaster (MIT License)
using System;
using System.Collections.Generic;
using UnityEngine;

namespace UnityEngine.EventSystems
{
    [RequireComponent(typeof(Camera))]
    public partial class PhysicsRaycaster : BaseRaycaster
    {
        protected const int kNoEventMaskSet = -1;
        protected Camera m_EventCamera;

        [SerializeField]
        protected LayerMask m_EventMask = kNoEventMaskSet;

        [SerializeField]
        protected int m_MaxRayIntersections = 0;

        protected int m_LastMaxRayIntersections = 0;
#if PACKAGE_PHYSICS
        private RaycastHit[] m_Hits;
#endif

        protected PhysicsRaycaster() { }

        public override Camera eventCamera
        {
            get
            {
                if (m_EventCamera == null)
                    m_EventCamera = GetComponent<Camera>();
                return m_EventCamera ?? Camera.main;
            }
        }

        public virtual int depth => eventCamera != null ? (int)eventCamera.depth : 0xFFFFFF;

        public int finalEventMask => eventCamera != null ? eventCamera.cullingMask & m_EventMask : kNoEventMaskSet;

        public LayerMask eventMask
        {
            get => m_EventMask;
            set => m_EventMask = value;
        }

        public int maxRayIntersections
        {
            get => m_MaxRayIntersections;
            set => m_MaxRayIntersections = value;
        }

        protected bool ComputeRayAndDistance(PointerEventData eventData, ref Ray ray, ref int eventDisplayIndex, ref float distanceToClipPlane)
        {
            var cam = eventCamera;
            if (cam == null)
                return false;

            Vector2 pos = eventData.position;
            eventDisplayIndex = eventData.displayIndex;
            Vector3 vp = cam.ScreenToViewportPoint(pos);
            if (vp.x < 0f || vp.x > 1f || vp.y < 0f || vp.y > 1f)
                return false;

            ray = cam.ScreenPointToRay(pos);
            float projectionDirection = ray.direction.z;
            distanceToClipPlane = Mathf.Approximately(0.0f, projectionDirection)
                ? Mathf.Infinity
                : Mathf.Abs((cam.farClipPlane - cam.nearClipPlane) / projectionDirection);
            return true;
        }

        public override void Raycast(PointerEventData eventData, List<RaycastResult> resultAppendList)
        {
#if PACKAGE_PHYSICS
            Ray ray = new Ray();
            int displayIndex = 0;
            float distanceToClipPlane = 0f;
            if (!ComputeRayAndDistance(eventData, ref ray, ref displayIndex, ref distanceToClipPlane))
                return;

            int hitCount;
            if (m_MaxRayIntersections == 0)
            {
                m_Hits = Physics.RaycastAll(ray, distanceToClipPlane, finalEventMask);
                hitCount = m_Hits.Length;
            }
            else
            {
                if (m_LastMaxRayIntersections != m_MaxRayIntersections || m_Hits == null)
                {
                    m_Hits = new RaycastHit[m_MaxRayIntersections];
                    m_LastMaxRayIntersections = m_MaxRayIntersections;
                }
                hitCount = Physics.RaycastNonAlloc(ray, m_Hits, distanceToClipPlane, finalEventMask);
            }

            if (hitCount > 1)
                Array.Sort(m_Hits, 0, hitCount, RaycastHitComparer.instance);

            for (int b = 0; b < hitCount; ++b)
            {
                var result = new RaycastResult
                {
                    gameObject = m_Hits[b].collider.gameObject,
                    module = this,
                    distance = m_Hits[b].distance,
                    worldPosition = m_Hits[b].point,
                    worldNormal = m_Hits[b].normal,
                    screenPosition = eventData.position,
                    displayIndex = displayIndex,
                    index = resultAppendList.Count,
                    sortingLayer = 0,
                    sortingOrder = 0
                };
                resultAppendList.Add(result);
            }
#endif
        }

#if PACKAGE_PHYSICS
        private sealed class RaycastHitComparer : IComparer<RaycastHit>
        {
            public static readonly RaycastHitComparer instance = new RaycastHitComparer();
            public int Compare(RaycastHit x, RaycastHit y) => x.distance.CompareTo(y.distance);
        }
#endif
    }
}
