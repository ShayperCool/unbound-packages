// Clean-room Unbound UGUI Physics2DRaycaster (MIT License)
using System.Collections.Generic;
using UnityEngine;

namespace UnityEngine.EventSystems
{
    [RequireComponent(typeof(Camera))]
    public partial class Physics2DRaycaster : PhysicsRaycaster
    {
#if PACKAGE_PHYSICS2D
        private RaycastHit2D[] m_Hits2D;
#endif

        protected Physics2DRaycaster() { }

        public override void Raycast(PointerEventData eventData, List<RaycastResult> resultAppendList)
        {
#if PACKAGE_PHYSICS2D
            Ray ray = new Ray();
            int displayIndex = 0;
            float distanceToClipPlane = 0f;
            if (!ComputeRayAndDistance(eventData, ref ray, ref displayIndex, ref distanceToClipPlane))
                return;

            int hitCount;
            if (m_MaxRayIntersections == 0)
            {
                m_Hits2D = Physics2D.GetRayIntersectionAll(ray, distanceToClipPlane, finalEventMask);
                hitCount = m_Hits2D.Length;
            }
            else
            {
                if (m_LastMaxRayIntersections != m_MaxRayIntersections || m_Hits2D == null)
                {
                    m_Hits2D = new RaycastHit2D[m_MaxRayIntersections];
                    m_LastMaxRayIntersections = m_MaxRayIntersections;
                }
                hitCount = Physics2D.GetRayIntersectionNonAlloc(ray, m_Hits2D, distanceToClipPlane, finalEventMask);
            }

            for (int b = 0; b < hitCount; ++b)
            {
                var col = m_Hits2D[b].collider;
                if (col == null) continue;
                var sr = col.gameObject.GetComponent<Renderer>();
                var result = new RaycastResult
                {
                    gameObject = col.gameObject,
                    module = this,
                    distance = Vector3.Distance(eventCamera.transform.position, m_Hits2D[b].point),
                    worldPosition = m_Hits2D[b].point,
                    worldNormal = m_Hits2D[b].normal,
                    screenPosition = eventData.position,
                    displayIndex = displayIndex,
                    index = resultAppendList.Count,
                    sortingLayer = sr != null ? sr.sortingLayerID : 0,
                    sortingOrder = sr != null ? sr.sortingOrder : 0
                };
                resultAppendList.Add(result);
            }
#endif
        }
    }
}
