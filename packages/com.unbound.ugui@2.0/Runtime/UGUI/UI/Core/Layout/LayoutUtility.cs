// Clean-room Unbound UGUI LayoutUtility (MIT License)
using System;
using UnityEngine;

namespace UnityEngine.UI
{
    public static partial class LayoutUtility
    {
        private static readonly Func<ILayoutElement, float> s_GetMinWidth = e => e.minWidth;
        private static readonly Func<ILayoutElement, float> s_GetPreferredWidth = e => e.preferredWidth;
        private static readonly Func<ILayoutElement, float> s_GetFlexibleWidth = e => e.flexibleWidth;
        private static readonly Func<ILayoutElement, float> s_GetMinHeight = e => e.minHeight;
        private static readonly Func<ILayoutElement, float> s_GetPreferredHeight = e => e.preferredHeight;
        private static readonly Func<ILayoutElement, float> s_GetFlexibleHeight = e => e.flexibleHeight;

        public static float GetMinSize(RectTransform rect, int axis) => axis == 0 ? GetMinWidth(rect) : GetMinHeight(rect);
        public static float GetPreferredSize(RectTransform rect, int axis) => axis == 0 ? GetPreferredWidth(rect) : GetPreferredHeight(rect);
        public static float GetFlexibleSize(RectTransform rect, int axis) => axis == 0 ? GetFlexibleWidth(rect) : GetFlexibleHeight(rect);

        public static float GetMinWidth(RectTransform rect) => GetLayoutProperty(rect, s_GetMinWidth, 0f);
        public static float GetPreferredWidth(RectTransform rect) => Mathf.Max(GetLayoutProperty(rect, s_GetMinWidth, 0f), GetLayoutProperty(rect, s_GetPreferredWidth, 0f));
        public static float GetFlexibleWidth(RectTransform rect) => GetLayoutProperty(rect, s_GetFlexibleWidth, 0f);

        public static float GetMinHeight(RectTransform rect) => GetLayoutProperty(rect, s_GetMinHeight, 0f);
        public static float GetPreferredHeight(RectTransform rect) => Mathf.Max(GetLayoutProperty(rect, s_GetMinHeight, 0f), GetLayoutProperty(rect, s_GetPreferredHeight, 0f));
        public static float GetFlexibleHeight(RectTransform rect) => GetLayoutProperty(rect, s_GetFlexibleHeight, 0f);

        public static float GetLayoutProperty(RectTransform rect, Func<ILayoutElement, float> property, float defaultValue)
        {
            return GetLayoutProperty(rect, property, defaultValue, out _);
        }

        public static float GetLayoutProperty(RectTransform rect, Func<ILayoutElement, float> property, float defaultValue, out ILayoutElement source)
        {
            source = null;
            if (rect == null)
                return 0f;

            float min = defaultValue;
            int maxPriority = int.MinValue;
            var components = UguiListPool<Component>.Get();
            rect.GetComponents(typeof(ILayoutElement), components);

            int count = components.Count;
            for (int i = 0; i < count; i++)
            {
                var layoutComp = components[i] as ILayoutElement;
                if (layoutComp == null)
                    continue;
                if (layoutComp is Behaviour b && !b.isActiveAndEnabled)
                    continue;

                int priority = layoutComp.layoutPriority;
                if (priority < maxPriority)
                    continue;

                float prop = property(layoutComp);
                if (prop < 0f)
                    continue;

                if (priority > maxPriority)
                {
                    min = prop;
                    maxPriority = priority;
                    source = layoutComp;
                }
                else if (prop > min)
                {
                    min = prop;
                    source = layoutComp;
                }
            }

            UguiListPool<Component>.Release(components);
            return min;
        }
    }
}
