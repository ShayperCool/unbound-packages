// Clean-room Unbound UGUI EventSystem (MIT License)
using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Serialization;

namespace UnityEngine.EventSystems
{
    public partial class EventSystem : UIBehaviour
    {
        private readonly List<BaseInputModule> m_SystemInputModules = new List<BaseInputModule>();
        private BaseInputModule m_CurrentInputModule;
        private static readonly List<EventSystem> m_EventSystems = new List<EventSystem>();

        [SerializeField]
        [FormerlySerializedAs("m_Selected")]
        private GameObject m_FirstSelected;

        [SerializeField]
        private bool m_sendNavigationEvents = true;

        [SerializeField]
        private int m_DragThreshold = 10;

        private GameObject m_CurrentSelected;
        private bool m_HasFocus = true;
        private bool m_SelectionGuard;
        private BaseEventData m_DummyData;

        private static readonly Comparison<RaycastResult> s_RaycastComparer = RaycastComparer;

        private static EventSystem s_UITookitEventSystemOverride;
        private static bool s_SendUIToolkitEvents = true;
        private static bool s_CreatePanelGameObjectsOnStart = true;

        public static EventSystem current
        {
            get => m_EventSystems.Count > 0 ? m_EventSystems[0] : null;
            set
            {
                int index = m_EventSystems.IndexOf(value);
                if (index > 0)
                {
                    m_EventSystems.RemoveAt(index);
                    m_EventSystems.Insert(0, value);
                }
                else if (index < 0 && value != null)
                {
                    m_EventSystems.Insert(0, value);
                }
            }
        }

        public bool sendNavigationEvents
        {
            get => m_sendNavigationEvents;
            set => m_sendNavigationEvents = value;
        }

        public int pixelDragThreshold
        {
            get => m_DragThreshold;
            set => m_DragThreshold = value;
        }

        public BaseInputModule currentInputModule => m_CurrentInputModule;

        public GameObject firstSelectedGameObject
        {
            get => m_FirstSelected;
            set => m_FirstSelected = value;
        }

        public GameObject currentSelectedGameObject => m_CurrentSelected;

        [Obsolete("lastSelectedGameObject is no longer supported")]
        public GameObject lastSelectedGameObject => null;

        public bool isFocused => m_HasFocus;
        public bool alreadySelecting => m_SelectionGuard;

        private BaseEventData baseEventDataCache
        {
            get
            {
                if (m_DummyData == null)
                    m_DummyData = new BaseEventData(this);
                return m_DummyData;
            }
        }

        protected EventSystem() { }

        public void UpdateModules()
        {
            GetComponents(m_SystemInputModules);
            for (int i = m_SystemInputModules.Count - 1; i >= 0; i--)
            {
                if (m_SystemInputModules[i] && m_SystemInputModules[i].IsActive())
                    continue;
                m_SystemInputModules.RemoveAt(i);
            }
        }

        public void SetSelectedGameObject(GameObject selected, BaseEventData pointer)
        {
            if (m_SelectionGuard)
            {
                Debug.LogError("Attempting to select " + selected + " while already selecting an object.");
                return;
            }

            m_SelectionGuard = true;
            if (selected == m_CurrentSelected)
            {
                m_SelectionGuard = false;
                return;
            }

            ExecuteEvents.Execute(m_CurrentSelected, pointer, ExecuteEvents.deselectHandler);
            m_CurrentSelected = selected;
            ExecuteEvents.Execute(m_CurrentSelected, pointer, ExecuteEvents.selectHandler);
            m_SelectionGuard = false;
        }

        public void SetSelectedGameObject(GameObject selected)
        {
            SetSelectedGameObject(selected, baseEventDataCache);
        }

        private static int RaycastComparer(RaycastResult lhs, RaycastResult rhs)
        {
            if (lhs.module != rhs.module)
            {
                var lhsEventCamera = lhs.module != null ? lhs.module.eventCamera : null;
                var rhsEventCamera = rhs.module != null ? rhs.module.eventCamera : null;
                if (lhsEventCamera != null && rhsEventCamera != null && lhsEventCamera.depth != rhsEventCamera.depth)
                {
                    if (lhsEventCamera.depth < rhsEventCamera.depth)
                        return 1;
                    if (lhsEventCamera.depth == rhsEventCamera.depth)
                        return 0;
                    return -1;
                }

                if (lhs.module != null && rhs.module != null)
                {
                    if (lhs.module.sortOrderPriority != rhs.module.sortOrderPriority)
                        return rhs.module.sortOrderPriority.CompareTo(lhs.module.sortOrderPriority);
                    if (lhs.module.renderOrderPriority != rhs.module.renderOrderPriority)
                        return rhs.module.renderOrderPriority.CompareTo(lhs.module.renderOrderPriority);
                }
            }

            if (lhs.sortingLayer != rhs.sortingLayer)
            {
                var rid = SortingLayer.GetLayerValueFromID(rhs.sortingLayer);
                var lid = SortingLayer.GetLayerValueFromID(lhs.sortingLayer);
                return rid.CompareTo(lid);
            }

            if (lhs.sortingOrder != rhs.sortingOrder)
                return rhs.sortingOrder.CompareTo(lhs.sortingOrder);

            if (lhs.depth != rhs.depth && lhs.module != null && rhs.module != null && lhs.module.rootRaycaster == rhs.module.rootRaycaster)
                return rhs.depth.CompareTo(lhs.depth);

            if (lhs.distance != rhs.distance)
                return lhs.distance.CompareTo(rhs.distance);

            if (lhs.sortingGroupID != SortingGroup.invalidSortingGroupID && rhs.sortingGroupID != SortingGroup.invalidSortingGroupID)
            {
                if (lhs.sortingGroupID != rhs.sortingGroupID)
                    return lhs.sortingGroupID.CompareTo(rhs.sortingGroupID);
                if (lhs.sortingGroupOrder != rhs.sortingGroupOrder)
                    return rhs.sortingGroupOrder.CompareTo(lhs.sortingGroupOrder);
            }

            return lhs.index.CompareTo(rhs.index);
        }

        public void RaycastAll(PointerEventData eventData, List<RaycastResult> raycastResults)
        {
            raycastResults.Clear();
            var modules = RaycasterManager.GetRaycasters();
            int count = modules.Count;
            for (int i = 0; i < count; i++)
            {
                var module = modules[i];
                if (module == null || !module.IsActive())
                    continue;
                module.Raycast(eventData, raycastResults);
            }
            raycastResults.Sort(s_RaycastComparer);
        }

        public bool IsPointerOverGameObject()
        {
            return IsPointerOverGameObject(PointerInputModule.kMouseLeftId);
        }

        public bool IsPointerOverGameObject(int pointerId)
        {
            return m_CurrentInputModule != null && m_CurrentInputModule.IsPointerOverGameObject(pointerId);
        }

        public static void SetUITookitEventSystemOverride(EventSystem activeEventSystem, bool sendEvents = true, bool createPanelGameObjectsOnStart = true)
        {
            s_UITookitEventSystemOverride = activeEventSystem;
            s_SendUIToolkitEvents = sendEvents;
            s_CreatePanelGameObjectsOnStart = createPanelGameObjectsOnStart;
        }

        protected override void Start()
        {
            base.Start();
            if (m_CurrentSelected == null && m_FirstSelected != null)
                SetSelectedGameObject(m_FirstSelected, baseEventDataCache);
        }

        protected override void OnEnable()
        {
            base.OnEnable();
            if (!m_EventSystems.Contains(this))
                m_EventSystems.Add(this);
        }

        protected override void OnDisable()
        {
            if (m_CurrentInputModule != null)
            {
                m_CurrentInputModule.DeactivateModule();
                m_CurrentInputModule = null;
            }
            m_EventSystems.Remove(this);
            base.OnDisable();
        }

        protected virtual void OnApplicationFocus(bool hasFocus)
        {
            m_HasFocus = hasFocus;
        }

        private void ChangeEventModule(BaseInputModule module)
        {
            if (m_CurrentInputModule == module)
                return;
            if (m_CurrentInputModule != null)
                m_CurrentInputModule.DeactivateModule();
            if (module != null)
                module.ActivateModule();
            m_CurrentInputModule = module;
        }

        protected virtual void Update()
        {
            if (current != this)
                return;

            TickModules();

            bool changedModule = false;
            int count = m_SystemInputModules.Count;
            for (int i = 0; i < count; i++)
            {
                var module = m_SystemInputModules[i];
                if (module != null && module.IsModuleSupported() && module.ShouldActivateModule())
                {
                    if (m_CurrentInputModule != module)
                    {
                        ChangeEventModule(module);
                        changedModule = true;
                    }
                    break;
                }
            }

            if (m_CurrentInputModule == null)
            {
                for (int i = 0; i < count; i++)
                {
                    var module = m_SystemInputModules[i];
                    if (module != null && module.IsModuleSupported())
                    {
                        ChangeEventModule(module);
                        changedModule = true;
                        break;
                    }
                }
            }

            if (!changedModule && m_CurrentInputModule != null)
                m_CurrentInputModule.Process();
        }

        private void TickModules()
        {
            int count = m_SystemInputModules.Count;
            for (int i = 0; i < count; i++)
            {
                if (m_SystemInputModules[i] != null)
                    m_SystemInputModules[i].UpdateModule();
            }
        }

        public override string ToString()
        {
            var sb = new StringBuilder();
            sb.AppendLine("<b>Selected:</b> " + currentSelectedGameObject);
            sb.AppendLine();
            sb.AppendLine(m_CurrentInputModule != null ? m_CurrentInputModule.ToString() : "No module");
            return sb.ToString();
        }

        internal static void ResetStaticsForDomainReload()
        {
            m_EventSystems.Clear();
            s_UITookitEventSystemOverride = null;
            s_SendUIToolkitEvents = true;
            s_CreatePanelGameObjectsOnStart = true;
        }
    }
}
