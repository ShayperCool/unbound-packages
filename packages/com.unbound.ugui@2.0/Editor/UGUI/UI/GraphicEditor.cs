// Clean-room Unbound UGUI implementation (MIT License)
#pragma warning disable 0108, 0109, 0114, 0169, 0414, 0649, 0618, 0628
namespace UnityEditor.UI
{
    public partial class GraphicEditor : global::UnityEditor.Editor
    {
        protected global::UnityEditor.SerializedProperty m_Color;
        protected global::UnityEditor.SerializedProperty m_Maskable;
        protected global::UnityEditor.SerializedProperty m_Material;
        protected global::UnityEditor.SerializedProperty m_RaycastPadding;
        protected global::UnityEditor.SerializedProperty m_RaycastTarget;
        protected global::UnityEditor.SerializedProperty m_Script;
        protected global::UnityEditor.AnimatedValues.AnimBool m_ShowNativeSize;
        public GraphicEditor() { }
        protected void AppearanceControlsGUI() {  }
        protected void MaskableControlsGUI() {  }
        protected void NativeSizeButtonGUI() {  }
        protected virtual void OnDisable() {  }
        protected virtual void OnEnable() {  }
        public override void OnInspectorGUI() { DrawDefaultInspector(); }
        protected void RaycastControlsGUI() {  }
        protected void SetShowNativeSize(bool show, bool instant) {  }
    }
}
#pragma warning restore 0108, 0109, 0114, 0169, 0414, 0649, 0618, 0628
