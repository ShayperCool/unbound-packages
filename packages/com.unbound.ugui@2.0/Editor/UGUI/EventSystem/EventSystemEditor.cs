// Clean-room Unbound UGUI implementation (MIT License)
#pragma warning disable 0108, 0109, 0114, 0169, 0414, 0649, 0618, 0628
namespace UnityEditor.EventSystems
{
    public partial class EventSystemEditor : global::UnityEditor.Editor
    {
        protected global::UnityEngine.GUIStyle previewLabelStyle { get { return default(global::UnityEngine.GUIStyle); } }
        public EventSystemEditor() { }
        public override bool HasPreviewGUI() { return default(bool); }
        public override void OnInspectorGUI() {  }
        public override void OnPreviewGUI(global::UnityEngine.Rect rect, global::UnityEngine.GUIStyle background) {  }
        public override bool RequiresConstantRepaint() { return default(bool); }
    }
}
#pragma warning restore 0108, 0109, 0114, 0169, 0414, 0649, 0618, 0628
