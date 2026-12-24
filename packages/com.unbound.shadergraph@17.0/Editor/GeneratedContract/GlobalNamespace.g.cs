// Clean-room Unbound Shader Graph contract types.
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;

public partial class TabButton : global::UnityEngine.UIElements.VisualElement
{
    public event global::System.Action<TabButton> OnClose;
    public event global::System.Action<TabButton> OnSelect;
    public bool IsCloseable { get; set; }
    public global::UnityEngine.UIElements.VisualElement Target { get; set; }
    public string TargetId { get; }
    public TabButton() { }
    public TabButton(string text, global::UnityEngine.UIElements.VisualElement target) { }
    public void Deselect() { }
    public void Select() { }
}

public partial class TabbedView : global::UnityEngine.UIElements.VisualElement
{
    [global::System.Obsolete("UxmlFactory is deprecated and will be removed. Use UxmlElementAttribute instead.", false)]
    public partial class UxmlFactory : global::UnityEngine.UIElements.UxmlFactory<TabbedView, global::UnityEngine.UIElements.VisualElement.UxmlTraits>
    {
        public UxmlFactory() { }
    }
    public override global::UnityEngine.UIElements.VisualElement contentContainer => default;
    public TabbedView() { }
    public void Activate(TabButton button) { }
    public void AddTab(TabButton tabButton, bool activate) { }
    public void RemoveTab(TabButton tabButton) { }
}

