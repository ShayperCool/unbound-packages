// Clean-room Unbound UGUI LayoutRebuilder (MIT License)
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

namespace UnityEngine.UI
{
    public partial class LayoutRebuilder : ICanvasElement
    {
        private RectTransform m_ToRebuild;
        private int m_CachedHashFromTransform;

        private static readonly UguiObjectPool<LayoutRebuilder> s_Rebuilders = new UguiObjectPool<LayoutRebuilder>(null, x => x.Clear());
        private static readonly UnityAction<Component> s_CalcHorizontal = e => (e as ILayoutElement)?.CalculateLayoutInputHorizontal();
        private static readonly UnityAction<Component> s_SetHorizontal = e => (e as ILayoutController)?.SetLayoutHorizontal();
        private static readonly UnityAction<Component> s_CalcVertical = e => (e as ILayoutElement)?.CalculateLayoutInputVertical();
        private static readonly UnityAction<Component> s_SetVertical = e => (e as ILayoutController)?.SetLayoutVertical();

        static LayoutRebuilder()
        {
            RectTransform.reapplyDrivenProperties += ReapplyDrivenProperties;
        }

        private void Initialize(RectTransform controller)
        {
            m_ToRebuild = controller;
            m_CachedHashFromTransform = controller.GetHashCode();
        }

        private void Clear()
        {
            m_ToRebuild = null;
            m_CachedHashFromTransform = 0;
        }

        private static void ReapplyDrivenProperties(RectTransform driven)
        {
            MarkLayoutForRebuild(driven);
        }

        public Transform transform => m_ToRebuild;

        public bool IsDestroyed() => m_ToRebuild == null;

        private static void StripDisabledBehavioursFromList(List<Component> components)
        {
            for (int i = components.Count - 1; i >= 0; i--)
            {
                if (components[i] is Behaviour b && !b.isActiveAndEnabled)
                    components.RemoveAt(i);
            }
        }

        public static void ForceRebuildLayoutImmediate(RectTransform layoutRoot)
        {
            if (layoutRoot == null) return;
            var rebuilder = s_Rebuilders.Get();
            rebuilder.Initialize(layoutRoot);
            rebuilder.Rebuild(CanvasUpdate.Layout);
            s_Rebuilders.Release(rebuilder);
        }

        public void Rebuild(CanvasUpdate executing)
        {
            if (executing == CanvasUpdate.Layout)
            {
                PerformLayoutCalculation(m_ToRebuild, s_CalcHorizontal);
                PerformLayoutControl(m_ToRebuild, s_SetHorizontal);
                PerformLayoutCalculation(m_ToRebuild, s_CalcVertical);
                PerformLayoutControl(m_ToRebuild, s_SetVertical);
            }
        }

        private void PerformLayoutControl(RectTransform rect, UnityAction<Component> action)
        {
            if (rect == null) return;

            var components = UguiListPool<Component>.Get();
            rect.GetComponents(typeof(ILayoutController), components);
            StripDisabledBehavioursFromList(components);

            if (components.Count > 0)
            {
                for (int i = 0; i < components.Count; i++)
                {
                    if (components[i] is ILayoutSelfController)
                        action(components[i]);
                }
                for (int i = 0; i < components.Count; i++)
                {
                    if (!(components[i] is ILayoutSelfController))
                        action(components[i]);
                }

                int childCount = rect.childCount;
                for (int i = 0; i < childCount; i++)
                    PerformLayoutControl(rect.GetChild(i) as RectTransform, action);
            }

            UguiListPool<Component>.Release(components);
        }

        private void PerformLayoutCalculation(RectTransform rect, UnityAction<Component> action)
        {
            if (rect == null) return;

            var components = UguiListPool<Component>.Get();
            rect.GetComponents(typeof(ILayoutElement), components);
            StripDisabledBehavioursFromList(components);

            if (components.Count > 0 || ValidController(rect, components))
            {
                int childCount = rect.childCount;
                for (int i = 0; i < childCount; i++)
                    PerformLayoutCalculation(rect.GetChild(i) as RectTransform, action);

                for (int i = 0; i < components.Count; i++)
                    action(components[i]);
            }

            UguiListPool<Component>.Release(components);
        }

        public static void MarkLayoutForRebuild(RectTransform rect)
        {
            if (rect == null || rect.gameObject == null)
                return;

            var comps = UguiListPool<Component>.Get();
            bool validLayoutGroup = true;
            RectTransform layoutRoot = rect;
            var parent = layoutRoot.parent as RectTransform;
            while (validLayoutGroup && !(parent == null || parent.gameObject == null))
            {
                validLayoutGroup = false;
                parent.GetComponents(typeof(ILayoutGroup), comps);
                for (int i = 0; i < comps.Count; ++i)
                {
                    var cur = comps[i];
                    if (cur != null && cur is Behaviour b && b.isActiveAndEnabled)
                    {
                        validLayoutGroup = true;
                        layoutRoot = parent;
                        break;
                    }
                }
                parent = parent.parent as RectTransform;
            }

            if (layoutRoot == rect && !ValidController(layoutRoot, comps))
            {
                UguiListPool<Component>.Release(comps);
                return;
            }

            MarkLayoutRootForRebuild(layoutRoot);
            UguiListPool<Component>.Release(comps);
        }

        private static bool ValidController(RectTransform layoutRoot, List<Component> comps)
        {
            if (layoutRoot == null || layoutRoot.gameObject == null)
                return false;
            layoutRoot.GetComponents(typeof(ILayoutController), comps);
            for (int i = 0; i < comps.Count; ++i)
            {
                var cur = comps[i];
                if (cur != null && cur is Behaviour b && b.isActiveAndEnabled)
                    return true;
            }
            return false;
        }

        private static void MarkLayoutRootForRebuild(RectTransform controller)
        {
            if (controller == null) return;
            var rebuilder = s_Rebuilders.Get();
            rebuilder.Initialize(controller);
            if (!CanvasUpdateRegistry.TryRegisterCanvasElementForLayoutRebuild(rebuilder))
                s_Rebuilders.Release(rebuilder);
        }

        public void LayoutComplete()
        {
            s_Rebuilders.Release(this);
        }

        public void GraphicUpdateComplete() { }

        public override int GetHashCode() => m_CachedHashFromTransform;

        public override bool Equals(object obj) => obj != null && obj.GetHashCode() == GetHashCode();

        public override string ToString() => "(Layout Rebuilder for) " + m_ToRebuild;
    }
}
