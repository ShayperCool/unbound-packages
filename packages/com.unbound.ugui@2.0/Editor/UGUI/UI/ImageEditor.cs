// Clean-room Unbound UGUI implementation (MIT License)
#pragma warning disable 0108, 0109, 0114, 0169, 0414, 0649, 0618, 0628
namespace UnityEditor.UI
{
    public partial class ImageEditor : global::UnityEditor.UI.GraphicEditor
    {
        public ImageEditor() { }
        public override string GetInfoString() { return default(string); }
        public override bool HasPreviewGUI() { return default(bool); }
        protected override void OnDisable() {  }
        protected override void OnEnable() {  }
        public override void OnInspectorGUI() {  }
        public override void OnPreviewGUI(global::UnityEngine.Rect rect, global::UnityEngine.GUIStyle background) {  }
        protected void SpriteGUI() {  }
        protected void TypeGUI() {  }
    }
}
#pragma warning restore 0108, 0109, 0114, 0169, 0414, 0649, 0618, 0628
