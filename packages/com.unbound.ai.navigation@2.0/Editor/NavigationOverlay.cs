// Copyright (c) Unbound Contributors. Licensed under the MIT License.

using UnityEditor.Overlays;
using UnityEngine.UIElements;

namespace Unity.AI.Navigation.Editor
{
    internal class NavigationOverlay : Overlay
    {
        public override VisualElement CreatePanelContent()
        {
            var root = new VisualElement();
            var label = new Label("AI Navigation");
            root.Add(label);
            return root;
        }
    }
}
