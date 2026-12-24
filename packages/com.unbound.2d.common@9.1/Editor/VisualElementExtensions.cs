using UnityEngine.UIElements;

namespace UnityEditor.U2D.Common
{
    internal static class VisualElementExtensions
    {
        public static void SetHiddenFromLayout(this VisualElement element, bool isHidden)
        {
            if (element == null)
                return;

            if (isHidden)
            {
                element.SetEnabled(false);
                element.style.display = DisplayStyle.None;
                element.style.position = Position.Absolute;
            }
            else
            {
                element.SetEnabled(true);
                element.style.display = DisplayStyle.Flex;
                element.style.position = Position.Relative;
            }
        }

        public static void LocalizeTextInChildren(this VisualElement element)
        {
            if (element == null)
                return;

            LocalizeRecursive(element);
        }

        private static void LocalizeRecursive(VisualElement current)
        {
            if (current is TextElement textElement && !string.IsNullOrEmpty(textElement.text))
            {
                textElement.text = L10n.Tr(textElement.text);
            }

            if (current is Button button && !string.IsNullOrEmpty(button.tooltip))
            {
                button.tooltip = L10n.Tr(button.tooltip);
            }

            int childCount = current.childCount;
            for (int i = 0; i < childCount; i++)
            {
                LocalizeRecursive(current[i]);
            }
        }
    }
}
