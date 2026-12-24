// Clean-room Unbound Universal RP (17.0) contract scaffold.
#pragma warning disable CS0108, CS0114, CS0169, CS0414, CS0618, CS0649

namespace UnityEditor.Rendering.Universal
{
    [global::System.Serializable]
    internal partial class RenderPipelineConvertersEditor : global::UnityEditor.Editor
    {
        public global::UnityEngine.UIElements.VisualTreeAsset converterEditorAsset;
        public global::UnityEngine.UIElements.VisualTreeAsset converterItem;
        public global::UnityEngine.UIElements.VisualTreeAsset converterWidgetMainAsset;
        [global::UnityEngine.SerializeField]
        private global::System.Collections.Generic.List<global::UnityEditor.Rendering.Universal.ConverterState> m_ConverterStates;
    }

}
