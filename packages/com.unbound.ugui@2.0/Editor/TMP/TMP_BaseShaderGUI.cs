// Clean-room Unbound UGUI implementation (MIT License)
#pragma warning disable 0108, 0109, 0114, 0169, 0414, 0649, 0618, 0628
namespace TMPro.EditorUtilities
{
    public abstract partial class TMP_BaseShaderGUI : global::UnityEditor.ShaderGUI
    {
        protected global::UnityEditor.MaterialEditor m_Editor;
        protected global::UnityEngine.Material m_Material;
        protected global::UnityEditor.MaterialProperty[] m_Properties;
        protected static global::UnityEngine.GUIContent[] s_CullingTypeLabels;
        protected static bool s_DebugExtended;
        protected static global::UnityEngine.GUIContent[] s_LbrtVectorLabels;
        protected static global::UnityEngine.GUIContent[] s_XywhVectorLabels;
        public override void AssignNewShaderToMaterial(global::UnityEngine.Material material, global::UnityEngine.Shader oldShader, global::UnityEngine.Shader newShader) {  }
        protected bool BeginPanel(string panel, bool expanded) { return default(bool); }
        protected bool BeginPanel(string panel, global::TMPro.EditorUtilities.TMP_BaseShaderGUI.ShaderFeature feature, bool expanded, bool readState = true) { return default(bool); }
        protected void DoColor(string name, string label) {  }
        protected void DoCubeMap(string name, string label) {  }
        protected void DoFloat(string name, string label) {  }
        protected abstract void DoGUI();
        protected void DoOffset(string name, string label) {  }
        protected void DoPopup(string name, string label, global::UnityEngine.GUIContent[] options) {  }
        protected void DoSlider(string name, string label) {  }
        protected void DoSlider(string propertyName, string propertyField, string label) {  }
        protected void DoSlider(string propertyName, string propertyField, global::UnityEngine.Vector2 range, string label) {  }
        protected void DoSlider(string name, global::UnityEngine.Vector2 range, string label) {  }
        protected void DoTexture2D(string name, string label, bool withTilingOffset = false, string[] speedNames = null) {  }
        protected void DoToggle(string name, string label) {  }
        protected void DoUVSpeed(global::UnityEngine.Rect rect, string[] names) {  }
        protected void DoVector2(string name, string label) {  }
        protected void DoVector3(string name, string label) {  }
        protected void DoVector(string name, string label, global::UnityEngine.GUIContent[] subLabels) {  }
        public void EndPanel() {  }
        public override void OnGUI(global::UnityEditor.MaterialEditor materialEditor, global::UnityEditor.MaterialProperty[] properties) {  }
        protected partial class ShaderFeature
        {
            public global::UnityEngine.GUIContent[] keywordLabels;
            public string[] keywords;
            public global::UnityEngine.GUIContent label;
            public string undoLabel;
            public bool Active { get { return default(bool); } }
            public int State { get { return default(int); } }
            public ShaderFeature() { }
            public void DoPopup(global::UnityEditor.MaterialEditor editor, global::UnityEngine.Material material) {  }
            public void ReadState(global::UnityEngine.Material material) {  }
            public void SetActive(bool active, global::UnityEngine.Material material) {  }
        }
    }
}
#pragma warning restore 0108, 0109, 0114, 0169, 0414, 0649, 0618, 0628
