namespace UnityEditor.VFX
{
    internal abstract partial class VFXContext : global::UnityEditor.VFX.VFXSlotContainerModel<global::UnityEditor.VFX.VFXGraph, global::UnityEditor.VFX.VFXBlock>
    {
        [global::UnityEngine.SerializeField] private string m_Label;
        [global::UnityEngine.SerializeField] private global::UnityEditor.VFX.VFXData m_Data;
        [global::UnityEngine.SerializeField] private global::UnityEditor.VFX.VFXContextSlot[] m_InputFlowSlot;
        [global::UnityEngine.SerializeField] private global::UnityEditor.VFX.VFXContextSlot[] m_OutputFlowSlot;
    }
}
