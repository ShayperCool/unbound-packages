namespace UnityEditor.VFX
{
    internal abstract partial class VFXSlotContainerModel<ParentType, ChildrenType> : global::UnityEditor.VFX.VFXModel<ParentType, ChildrenType>
    {
        [global::UnityEngine.SerializeField] private System.Collections.Generic.List<global::UnityEditor.VFX.VFXSlot> m_InputSlots;
        [global::UnityEngine.SerializeField] private System.Collections.Generic.List<global::UnityEditor.VFX.VFXSlot> m_OutputSlots;
    }
}
