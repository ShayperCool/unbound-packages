// Clean-room Unbound UGUI implementation (MIT License)
#pragma warning disable 0108, 0109, 0114, 0169, 0414, 0649, 0618, 0628
namespace UnityEditor.UI
{
    public partial class SelectableEditor : global::UnityEditor.Editor
    {
        public SelectableEditor() { }
        protected virtual void OnDisable() {  }
        protected virtual void OnEnable() {  }
        public override void OnInspectorGUI() { DrawDefaultInspector(); }
    }
}
#pragma warning restore 0108, 0109, 0114, 0169, 0414, 0649, 0618, 0628
