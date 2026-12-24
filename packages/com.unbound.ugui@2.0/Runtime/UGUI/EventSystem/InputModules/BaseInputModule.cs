// Clean-room Unbound UGUI BaseInputModule (MIT License)
using System;
using System.Collections.Generic;
using UnityEngine;

namespace UnityEngine.EventSystems
{
    [RequireComponent(typeof(EventSystem))]
    public abstract partial class BaseInputModule : UIBehaviour
    {
        [NonSerialized]
        protected List<RaycastResult> m_RaycastResultCache = new List<RaycastResult>();

        [SerializeField]
        private bool m_SendPointerHoverToParent = true;

        private AxisEventData m_AxisEventData;
        private EventSystem m_EventSystem;
        private BaseEventData m_BaseEventData;

        protected BaseInput m_InputOverride;
        private BaseInput m_DefaultInput;

        protected internal bool sendPointerHoverToParent
        {
            get => m_SendPointerHoverToParent;
            set => m_SendPointerHoverToParent = value;
        }

        public BaseInput input
        {
            get
            {
                if (m_InputOverride != null)
                    return m_InputOverride;

                if (m_DefaultInput == null)
                {
                    var inputs = GetComponents<BaseInput>();
                    for (int i = 0; i < inputs.Length; i++)
                    {
                        if (inputs[i] != null && inputs[i].GetType() == typeof(BaseInput))
                        {
                            m_DefaultInput = inputs[i];
                            break;
                        }
                    }
                    if (m_DefaultInput == null)
                        m_DefaultInput = gameObject.AddComponent<BaseInput>();
                }
                return m_DefaultInput;
            }
        }

        public BaseInput inputOverride
        {
            get => m_InputOverride;
            set => m_InputOverride = value;
        }

        protected EventSystem eventSystem => m_EventSystem;

        protected override void OnEnable()
        {
            base.OnEnable();
            m_EventSystem = GetComponent<EventSystem>();
            if (m_EventSystem != null)
                m_EventSystem.UpdateModules();
        }

        protected override void OnDisable()
        {
            if (m_EventSystem != null)
                m_EventSystem.UpdateModules();
            base.OnDisable();
        }

        public abstract void Process();

        protected static RaycastResult FindFirstRaycast(List<RaycastResult> candidates)
        {
            int count = candidates.Count;
            for (int i = 0; i < count; ++i)
            {
                if (candidates[i].gameObject == null)
                    continue;
                return candidates[i];
            }
            return new RaycastResult();
        }

        protected static MoveDirection DetermineMoveDirection(float x, float y)
        {
            return DetermineMoveDirection(x, y, 0.6f);
        }

        protected static MoveDirection DetermineMoveDirection(float x, float y, float deadZone)
        {
            if (new Vector2(x, y).sqrMagnitude < deadZone * deadZone)
                return MoveDirection.None;
            if (Mathf.Abs(x) > Mathf.Abs(y))
                return x > 0 ? MoveDirection.Right : MoveDirection.Left;
            return y > 0 ? MoveDirection.Up : MoveDirection.Down;
        }

        protected static GameObject FindCommonRoot(GameObject g1, GameObject g2)
        {
            if (g1 == null || g2 == null)
                return null;
            var t1 = g1.transform;
            while (t1 != null)
            {
                var t2 = g2.transform;
                while (t2 != null)
                {
                    if (t1 == t2)
                        return t1.gameObject;
                    t2 = t2.parent;
                }
                t1 = t1.parent;
            }
            return null;
        }

        protected void HandlePointerExitAndEnter(PointerEventData currentPointerData, GameObject newEnterTarget)
        {
            if (newEnterTarget == null || currentPointerData.pointerEnter == null)
            {
                int count = currentPointerData.hovered.Count;
                for (int i = 0; i < count; ++i)
                {
                    currentPointerData.fullyExited = true;
                    ExecuteEvents.Execute(currentPointerData.hovered[i], currentPointerData, ExecuteEvents.pointerMoveHandler);
                    ExecuteEvents.Execute(currentPointerData.hovered[i], currentPointerData, ExecuteEvents.pointerExitHandler);
                }
                currentPointerData.hovered.Clear();

                if (newEnterTarget == null)
                {
                    currentPointerData.pointerEnter = null;
                    return;
                }
            }

            if (currentPointerData.pointerEnter == newEnterTarget && newEnterTarget != null)
            {
                if (currentPointerData.IsPointerMoving())
                {
                    int count = currentPointerData.hovered.Count;
                    for (int i = 0; i < count; ++i)
                        ExecuteEvents.Execute(currentPointerData.hovered[i], currentPointerData, ExecuteEvents.pointerMoveHandler);
                }
                return;
            }

            GameObject commonRoot = FindCommonRoot(currentPointerData.pointerEnter, newEnterTarget);
            GameObject pointerParent = (currentPointerData.pointerEnter != null) ? currentPointerData.pointerEnter.gameObject : null;

            if (pointerParent != null)
            {
                Transform t = pointerParent.transform;
                while (t != null)
                {
                    if (commonRoot != null && commonRoot.transform == t)
                        break;
                    currentPointerData.fullyExited = t.gameObject != commonRoot && currentPointerData.pointerEnter != newEnterTarget;
                    ExecuteEvents.Execute(t.gameObject, currentPointerData, ExecuteEvents.pointerMoveHandler);
                    ExecuteEvents.Execute(t.gameObject, currentPointerData, ExecuteEvents.pointerExitHandler);
                    currentPointerData.hovered.Remove(t.gameObject);
                    if (m_SendPointerHoverToParent)
                        t = t.parent;
                    else
                        break;
                }
            }

            currentPointerData.pointerEnter = newEnterTarget;
            if (newEnterTarget != null)
            {
                Transform t = newEnterTarget.transform;
                while (t != null)
                {
                    if (commonRoot != null && commonRoot.transform == t)
                        break;
                    currentPointerData.reentered = currentPointerData.hovered.Contains(t.gameObject);
                    ExecuteEvents.Execute(t.gameObject, currentPointerData, ExecuteEvents.pointerEnterHandler);
                    ExecuteEvents.Execute(t.gameObject, currentPointerData, ExecuteEvents.pointerMoveHandler);
                    if (!currentPointerData.hovered.Contains(t.gameObject))
                        currentPointerData.hovered.Add(t.gameObject);
                    if (m_SendPointerHoverToParent)
                        t = t.parent;
                    else
                        break;
                }
            }
        }

        protected virtual AxisEventData GetAxisEventData(float x, float y, float moveDeadZone)
        {
            if (m_AxisEventData == null)
                m_AxisEventData = new AxisEventData(eventSystem);
            m_AxisEventData.Reset();
            m_AxisEventData.moveVector = new Vector2(x, y);
            m_AxisEventData.moveDir = DetermineMoveDirection(x, y, moveDeadZone);
            return m_AxisEventData;
        }

        protected virtual BaseEventData GetBaseEventData()
        {
            if (m_BaseEventData == null)
                m_BaseEventData = new BaseEventData(eventSystem);
            m_BaseEventData.Reset();
            return m_BaseEventData;
        }

        public virtual bool IsPointerOverGameObject(int pointerId) => false;
        public virtual bool ShouldActivateModule() => enabled && gameObject.activeInHierarchy;
        public virtual void DeactivateModule() { }
        public virtual void ActivateModule() { }
        public virtual void UpdateModule() { }
        public virtual bool IsModuleSupported() => true;

        public virtual int ConvertUIToolkitPointerId(PointerEventData sourcePointerData)
        {
            return sourcePointerData != null ? sourcePointerData.pointerId : -1;
        }

        public virtual Vector2 ConvertPointerEventScrollDeltaToTicks(Vector2 scrollDelta)
        {
            float perTick = input != null ? input.mouseScrollDeltaPerTick : 1f;
            return perTick != 0f ? scrollDelta / perTick : scrollDelta;
        }
    }
}
