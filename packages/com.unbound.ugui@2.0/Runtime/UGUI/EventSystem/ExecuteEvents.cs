// Clean-room Unbound UGUI ExecuteEvents (MIT License)
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace UnityEngine.EventSystems
{
    public static partial class ExecuteEvents
    {
        public delegate void EventFunction<T1>(T1 handler, BaseEventData eventData);

        public static T ValidateEventData<T>(BaseEventData data) where T : class
        {
            if (data as T == null)
                throw new ArgumentException(string.Format("Invalid type: {0} passed to event expecting {1}", data.GetType(), typeof(T)));
            return data as T;
        }

        private static readonly EventFunction<IPointerEnterHandler> s_PointerEnterHandler = Execute;
        private static readonly EventFunction<IPointerExitHandler> s_PointerExitHandler = Execute;
        private static readonly EventFunction<IPointerDownHandler> s_PointerDownHandler = Execute;
        private static readonly EventFunction<IPointerUpHandler> s_PointerUpHandler = Execute;
        private static readonly EventFunction<IPointerClickHandler> s_PointerClickHandler = Execute;
        private static readonly EventFunction<IInitializePotentialDragHandler> s_InitializePotentialDragHandler = Execute;
        private static readonly EventFunction<IBeginDragHandler> s_BeginDragHandler = Execute;
        private static readonly EventFunction<IDragHandler> s_DragHandler = Execute;
        private static readonly EventFunction<IEndDragHandler> s_EndDragHandler = Execute;
        private static readonly EventFunction<IDropHandler> s_DropHandler = Execute;
        private static readonly EventFunction<IScrollHandler> s_ScrollHandler = Execute;
        private static readonly EventFunction<IUpdateSelectedHandler> s_UpdateSelectedHandler = Execute;
        private static readonly EventFunction<ISelectHandler> s_SelectHandler = Execute;
        private static readonly EventFunction<IDeselectHandler> s_DeselectHandler = Execute;
        private static readonly EventFunction<IMoveHandler> s_MoveHandler = Execute;
        private static readonly EventFunction<ISubmitHandler> s_SubmitHandler = Execute;
        private static readonly EventFunction<ICancelHandler> s_CancelHandler = Execute;
        private static readonly EventFunction<IPointerMoveHandler> s_PointerMoveHandler = Execute;

        public static EventFunction<IPointerEnterHandler> pointerEnterHandler => s_PointerEnterHandler;
        public static EventFunction<IPointerExitHandler> pointerExitHandler => s_PointerExitHandler;
        public static EventFunction<IPointerDownHandler> pointerDownHandler => s_PointerDownHandler;
        public static EventFunction<IPointerUpHandler> pointerUpHandler => s_PointerUpHandler;
        public static EventFunction<IPointerClickHandler> pointerClickHandler => s_PointerClickHandler;
        public static EventFunction<IInitializePotentialDragHandler> initializePotentialDrag => s_InitializePotentialDragHandler;
        public static EventFunction<IBeginDragHandler> beginDragHandler => s_BeginDragHandler;
        public static EventFunction<IDragHandler> dragHandler => s_DragHandler;
        public static EventFunction<IEndDragHandler> endDragHandler => s_EndDragHandler;
        public static EventFunction<IDropHandler> dropHandler => s_DropHandler;
        public static EventFunction<IScrollHandler> scrollHandler => s_ScrollHandler;
        public static EventFunction<IUpdateSelectedHandler> updateSelectedHandler => s_UpdateSelectedHandler;
        public static EventFunction<ISelectHandler> selectHandler => s_SelectHandler;
        public static EventFunction<IDeselectHandler> deselectHandler => s_DeselectHandler;
        public static EventFunction<IMoveHandler> moveHandler => s_MoveHandler;
        public static EventFunction<ISubmitHandler> submitHandler => s_SubmitHandler;
        public static EventFunction<ICancelHandler> cancelHandler => s_CancelHandler;
        public static EventFunction<IPointerMoveHandler> pointerMoveHandler => s_PointerMoveHandler;

        private static void Execute(IPointerEnterHandler handler, BaseEventData eventData) => handler.OnPointerEnter(ValidateEventData<PointerEventData>(eventData));
        private static void Execute(IPointerExitHandler handler, BaseEventData eventData) => handler.OnPointerExit(ValidateEventData<PointerEventData>(eventData));
        private static void Execute(IPointerDownHandler handler, BaseEventData eventData) => handler.OnPointerDown(ValidateEventData<PointerEventData>(eventData));
        private static void Execute(IPointerUpHandler handler, BaseEventData eventData) => handler.OnPointerUp(ValidateEventData<PointerEventData>(eventData));
        private static void Execute(IPointerClickHandler handler, BaseEventData eventData) => handler.OnPointerClick(ValidateEventData<PointerEventData>(eventData));
        private static void Execute(IInitializePotentialDragHandler handler, BaseEventData eventData) => handler.OnInitializePotentialDrag(ValidateEventData<PointerEventData>(eventData));
        private static void Execute(IBeginDragHandler handler, BaseEventData eventData) => handler.OnBeginDrag(ValidateEventData<PointerEventData>(eventData));
        private static void Execute(IDragHandler handler, BaseEventData eventData) => handler.OnDrag(ValidateEventData<PointerEventData>(eventData));
        private static void Execute(IEndDragHandler handler, BaseEventData eventData) => handler.OnEndDrag(ValidateEventData<PointerEventData>(eventData));
        private static void Execute(IDropHandler handler, BaseEventData eventData) => handler.OnDrop(ValidateEventData<PointerEventData>(eventData));
        private static void Execute(IScrollHandler handler, BaseEventData eventData) => handler.OnScroll(ValidateEventData<PointerEventData>(eventData));
        private static void Execute(IUpdateSelectedHandler handler, BaseEventData eventData) => handler.OnUpdateSelected(eventData);
        private static void Execute(ISelectHandler handler, BaseEventData eventData) => handler.OnSelect(eventData);
        private static void Execute(IDeselectHandler handler, BaseEventData eventData) => handler.OnDeselect(eventData);
        private static void Execute(IMoveHandler handler, BaseEventData eventData) => handler.OnMove(ValidateEventData<AxisEventData>(eventData));
        private static void Execute(ISubmitHandler handler, BaseEventData eventData) => handler.OnSubmit(eventData);
        private static void Execute(ICancelHandler handler, BaseEventData eventData) => handler.OnCancel(eventData);
        private static void Execute(IPointerMoveHandler handler, BaseEventData eventData) => handler.OnPointerMove(ValidateEventData<PointerEventData>(eventData));

        private static bool ShouldSendToComponent<T>(Component component) where T : IEventSystemHandler
        {
            if (!(component is T))
                return false;
            var behaviour = component as Behaviour;
            if (behaviour != null)
                return behaviour.isActiveAndEnabled;
            return true;
        }

        private static void GetEventList<T>(GameObject go, List<IEventSystemHandler> results) where T : IEventSystemHandler
        {
            if (results == null)
                throw new ArgumentException("Results array is null", nameof(results));
            if (go == null || !go.activeInHierarchy)
                return;

            var components = UguiListPool<Component>.Get();
            go.GetComponents(components);
            for (int i = 0; i < components.Count; i++)
            {
                if (ShouldSendToComponent<T>(components[i]))
                    results.Add(components[i] as IEventSystemHandler);
            }
            UguiListPool<Component>.Release(components);
        }

        public static bool CanHandleEvent<T>(GameObject go) where T : IEventSystemHandler
        {
            var handlers = UguiListPool<IEventSystemHandler>.Get();
            GetEventList<T>(go, handlers);
            bool any = handlers.Count > 0;
            UguiListPool<IEventSystemHandler>.Release(handlers);
            return any;
        }

        public static GameObject GetEventHandler<T>(GameObject root) where T : IEventSystemHandler
        {
            if (root == null)
                return null;
            Transform t = root.transform;
            while (t != null)
            {
                if (CanHandleEvent<T>(t.gameObject))
                    return t.gameObject;
                t = t.parent;
            }
            return null;
        }

        public static bool Execute<T>(GameObject target, BaseEventData eventData, EventFunction<T> functor) where T : IEventSystemHandler
        {
            if (target == null)
                return false;
            var handlers = UguiListPool<IEventSystemHandler>.Get();
            GetEventList<T>(target, handlers);
            int count = handlers.Count;
            for (int i = 0; i < count; i++)
            {
                T arg;
                try
                {
                    arg = (T)handlers[i];
                }
                catch (Exception e)
                {
                    Debug.LogException(e);
                    continue;
                }
                try
                {
                    functor(arg, eventData);
                }
                catch (Exception e)
                {
                    Debug.LogException(e);
                }
            }
            UguiListPool<IEventSystemHandler>.Release(handlers);
            return count > 0;
        }

        public static GameObject ExecuteHierarchy<T>(GameObject root, BaseEventData eventData, EventFunction<T> callbackFunction) where T : IEventSystemHandler
        {
            if (root == null)
                return null;
            var chain = UguiListPool<Transform>.Get();
            Transform t = root.transform;
            while (t != null)
            {
                chain.Add(t);
                t = t.parent;
            }
            GameObject handled = null;
            for (int i = 0; i < chain.Count; i++)
            {
                Transform tr = chain[i];
                if (tr != null && Execute(tr.gameObject, eventData, callbackFunction))
                {
                    handled = tr.gameObject;
                    break;
                }
            }
            UguiListPool<Transform>.Release(chain);
            return handled;
        }
    }
}
