// Copyright (c) 2026 Unbound Engine Contributors
// Licensed under the MIT License. See LICENSE.md in the package root.

using UnityEngine.UIElements;

namespace UnityEditor.Recorder
{
    internal static class UIElementHelper
    {
        public static void SetFlex(VisualElement element, float grow = 1.0f, float shrink = 1.0f)
        {
            if (element == null)
                return;
            element.style.flexGrow = grow;
            element.style.flexShrink = shrink;
        }

        public static void SetDisplay(VisualElement element, bool visible)
        {
            if (element == null)
                return;
            element.style.display = visible ? DisplayStyle.Flex : DisplayStyle.None;
        }

        public static void ToggleClass(VisualElement element, string className, bool enabled)
        {
            if (element == null || string.IsNullOrEmpty(className))
                return;
            if (enabled)
                element.AddToClassList(className);
            else
                element.RemoveFromClassList(className);
        }
    }
}
