namespace UnityEditor.VFX.Block
{
    internal partial class CustomHLSL : global::UnityEditor.VFX.VFXBlock
    {
        [global::UnityEngine.SerializeField] private string m_BlockName = "Custom HLSL";
        [global::UnityEngine.SerializeField] private string m_HLSLCode;
        [global::UnityEngine.SerializeField] private global::UnityEditor.ShaderInclude m_ShaderFile;
        [global::UnityEngine.SerializeField] private global::UnityEditor.VFX.UI.MultipleValuesChoice<string> m_AvailableFunction;
    }
}
