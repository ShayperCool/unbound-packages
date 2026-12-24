// Clean-room Unbound Input System implementation.
#pragma warning disable CS0108, CS0114, CS0169, CS0414, CS0618, CS0649, CS0660, CS0661, CS1591
using System;
using System.Collections.Generic;
#if UNITY_INPUT_SYSTEM_ENABLE_UI
using UnityEngine.EventSystems;
using UnityEngine.UI;
#endif

namespace UnityEngine.InputSystem.UI
{
#if UNITY_INPUT_SYSTEM_ENABLE_UI
    public unsafe partial class TrackedDeviceRaycaster : global::UnityEngine.EventSystems.BaseRaycaster
    {
        [global::UnityEngine.Serialization.FormerlySerializedAs("ignoreReversedGraphics")]
        [global::UnityEngine.SerializeField]
        internal bool m_IgnoreReversedGraphics;
        [global::UnityEngine.Serialization.FormerlySerializedAs("checkFor2DOcclusion")]
        [global::UnityEngine.SerializeField]
        internal bool m_CheckFor2DOcclusion;
        [global::UnityEngine.Serialization.FormerlySerializedAs("checkFor3DOcclusion")]
        [global::UnityEngine.SerializeField]
        internal bool m_CheckFor3DOcclusion;
        [global::UnityEngine.SerializeField]
        internal float m_MaxDistance = 1000f;
        [global::UnityEngine.SerializeField]
        internal global::UnityEngine.LayerMask m_BlockingMask;

        [NonSerialized] private Canvas m_Canvas;
        [NonSerialized] private readonly List<GraphicHit> m_RaycastHitCache = new List<GraphicHit>(16);

        private struct GraphicHit
        {
            public Graphic graphic;
            public Vector3 worldHitPosition;
            public Vector2 screenPosition;
            public float distance;
        }

        private Canvas canvas
        {
            get
            {
                if (m_Canvas == null)
                    m_Canvas = GetComponent<Canvas>();
                return m_Canvas;
            }
        }

        public global::UnityEngine.LayerMask blockingMask { get => m_BlockingMask; set => m_BlockingMask = value; }
        public bool checkFor2DOcclusion { get => m_CheckFor2DOcclusion; set => m_CheckFor2DOcclusion = value; }
        public bool checkFor3DOcclusion { get => m_CheckFor3DOcclusion; set => m_CheckFor3DOcclusion = value; }
        public override global::UnityEngine.Camera eventCamera
        {
            get
            {
                var c = canvas;
                if (c != null && c.worldCamera != null)
                    return c.worldCamera;
                return Camera.main;
            }
        }
        public bool ignoreReversedGraphics { get => m_IgnoreReversedGraphics; set => m_IgnoreReversedGraphics = value; }
        public float maxDistance { get => m_MaxDistance; set => m_MaxDistance = value; }

        public TrackedDeviceRaycaster() { }

        protected override void OnEnable()
        {
            base.OnEnable();
        }

        protected override void OnDisable()
        {
            base.OnDisable();
        }

        public override void Raycast(global::UnityEngine.EventSystems.PointerEventData eventData, global::System.Collections.Generic.List<global::UnityEngine.EventSystems.RaycastResult> resultAppendList)
        {
            if (resultAppendList == null || !(eventData is ExtendedPointerEventData trackedData) || trackedData.pointerType != UIPointerType.Tracked)
                return;

            var c = canvas;
            if (c == null)
                return;

            var ray = new Ray(trackedData.trackedDevicePosition, trackedData.trackedDeviceOrientation * Vector3.forward);
            float hitDistance = m_MaxDistance;

#if UNITY_INPUT_SYSTEM_ENABLE_PHYSICS
            if (m_CheckFor3DOcclusion && Physics.Raycast(ray, out var hit3D, hitDistance, m_BlockingMask))
                hitDistance = hit3D.distance;
#endif
#if UNITY_INPUT_SYSTEM_ENABLE_PHYSICS2D
            if (m_CheckFor2DOcclusion)
            {
                var hit2D = Physics2D.GetRayIntersection(ray, hitDistance, m_BlockingMask);
                if (hit2D.collider != null && hit2D.distance < hitDistance)
                    hitDistance = hit2D.distance;
            }
#endif

            m_RaycastHitCache.Clear();
            var graphics = GraphicRegistry.GetGraphicsForCanvas(c);
            if (graphics == null || graphics.Count == 0)
                return;

            var cam = eventCamera;
            for (int i = 0; i < graphics.Count; i++)
            {
                var g = graphics[i];
                if (g == null || !g.raycastTarget || g.depth == -1 || g.canvasRenderer.cull)
                    continue;

                var rt = g.rectTransform;
                if (rt == null)
                    continue;

                Vector3 forward = rt.forward;
                float denom = Vector3.Dot(forward, ray.direction);
                if (Mathf.Abs(denom) < 1e-6f)
                    continue;
                if (m_IgnoreReversedGraphics && denom < 0f)
                    continue;

                float dist = Vector3.Dot(rt.position - ray.origin, forward) / denom;
                if (dist < 0f || dist >= hitDistance)
                    continue;

                Vector3 worldPos = ray.origin + ray.direction * dist;
                Vector3 localPos = rt.InverseTransformPoint(worldPos);
                if (!rt.rect.Contains(new Vector2(localPos.x, localPos.y)))
                    continue;

                Vector2 screenPos = cam != null ? (Vector2)cam.WorldToScreenPoint(worldPos) : new Vector2(worldPos.x, worldPos.y);
                m_RaycastHitCache.Add(new GraphicHit
                {
                    graphic = g,
                    worldHitPosition = worldPos,
                    screenPosition = screenPos,
                    distance = dist,
                });
            }

            // Sort descending by graphic depth (insertion sort: 0 B GC, no delegate alloc)
            for (int i = 1; i < m_RaycastHitCache.Count; i++)
            {
                var key = m_RaycastHitCache[i];
                int j = i - 1;
                while (j >= 0 && m_RaycastHitCache[j].graphic.depth < key.graphic.depth)
                {
                    m_RaycastHitCache[j + 1] = m_RaycastHitCache[j];
                    j--;
                }
                m_RaycastHitCache[j + 1] = key;
            }

            for (int i = 0; i < m_RaycastHitCache.Count; i++)
            {
                var hit = m_RaycastHitCache[i];
                var g = hit.graphic;
                resultAppendList.Add(new RaycastResult
                {
                    gameObject = g.gameObject,
                    module = this,
                    distance = hit.distance,
                    index = resultAppendList.Count,
                    depth = g.depth,
                    sortingLayer = c.sortingLayerID,
                    sortingOrder = c.sortingOrder,
                    worldPosition = hit.worldHitPosition,
                    worldNormal = -g.transform.forward,
                    screenPosition = hit.screenPosition,
                });
            }
        }
    }
#endif
}
