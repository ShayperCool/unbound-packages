// Auto-generated clean-room contract scaffold for com.unbound.render-pipelines.core.
// Authored exclusively from frozen Room A public API and serialization contracts.
#pragma warning disable 0108, 0109, 0114, 0169, 0414, 0618, 0649, 0659, 0660, 0661, 8600, 8601, 8602, 8603, 8604, 8618, 8625

namespace UnityEditor.Rendering
{
    [global::System.Serializable]
    public partial class FilterWindow : global::UnityEditor.EditorWindow
    {
        public static readonly float DefaultHeight;
        public static readonly float DefaultWidth;
        public FilterWindow() {  }
        public static bool Show(global::UnityEngine.Vector2 position, global::UnityEditor.Rendering.FilterWindow.IProvider provider) { return default; }
        public partial class Element : global::System.IComparable
        {
            public global::UnityEngine.GUIContent content;
            public int level;
            public Element() {  }
            public string name { get => default; }
            public int CompareTo(object o) { return default; }
        }
        [global::System.Serializable]
        public partial class GroupElement : global::UnityEditor.Rendering.FilterWindow.Element
        {
            public global::UnityEngine.Vector2 scroll;
            public int selectedIndex;
            public GroupElement(int level, string name) {  }
            public virtual bool ShouldDisable { get => default; }
            public bool WantsFocus { get; protected set; }
            public virtual bool HandleKeyboard(global::UnityEngine.Event evt, global::UnityEditor.Rendering.FilterWindow window, global::System.Action goToParent) { return default; }
            public virtual bool OnGUI(global::UnityEditor.Rendering.FilterWindow sFilterWindow) { return default; }
        }
        public partial interface IProvider
        {
            global::UnityEngine.Vector2 position { get; set; }
            void CreateComponentTree(global::System.Collections.Generic.List<global::UnityEditor.Rendering.FilterWindow.Element> tree);
            bool GoToChild(global::UnityEditor.Rendering.FilterWindow.Element element, bool addIfComponent);
        }
    }
}
