namespace UnityEditor.VFX
{
    internal partial class VFXGraph : global::UnityEditor.VFX.VFXModel
    {
        [global::UnityEngine.SerializeField] private global::UnityEditor.VFX.VFXUI m_UIInfos;
        [global::UnityEngine.SerializeField] private System.Collections.Generic.List<global::UnityEditor.VFX.VFXCustomAttributeDescriptor> m_CustomAttributes;
        public global::UnityEditor.VFX.VFXParameterInfo[] m_ParameterInfo;
        [global::UnityEngine.SerializeField] private System.Collections.Generic.List<string> m_ImportDependencies;
        [global::UnityEngine.SerializeField] private int m_GraphVersion;
        [global::UnityEngine.SerializeField] private int m_ResourceVersion;
        [global::UnityEngine.SerializeField] private System.Collections.Generic.List<global::UnityEngine.VFX.VisualEffectObject> m_SubgraphDependencies;
        [global::UnityEngine.SerializeField] private string m_CategoryPath;
        [global::System.NonSerialized] public global::System.Action<global::UnityEditor.VFX.VFXGraph> onRuntimeDataChanged;
    }
}
