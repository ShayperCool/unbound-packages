namespace UnityEditor.VFX.Operator
{
    internal partial class CustomHLSL : global::UnityEditor.VFX.VFXOperator
    {
        [global::UnityEngine.SerializeField] private string m_OperatorName = "Custom HLSL";
        [global::UnityEngine.SerializeField] private string m_HLSLCode;
        [global::UnityEngine.SerializeField] private global::UnityEditor.ShaderInclude m_ShaderFile;
        [global::UnityEngine.SerializeField] private global::UnityEditor.VFX.UI.MultipleValuesChoice<string> m_AvailableFunctions;
    }
}
