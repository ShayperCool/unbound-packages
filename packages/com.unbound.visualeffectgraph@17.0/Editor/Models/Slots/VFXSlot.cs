namespace UnityEditor.VFX
{
    internal partial class VFXSlot : global::UnityEditor.VFX.VFXModel<global::UnityEditor.VFX.VFXSlot, global::UnityEditor.VFX.VFXSlot>
    {
        public enum Direction { kInput = 0, kOutput = 1 }
        [global::UnityEngine.SerializeField] private global::UnityEditor.VFX.VFXSlot m_MasterSlot;
        [global::UnityEngine.SerializeField] private global::UnityEditor.VFX.VFXSlot.MasterData m_MasterData;
        [global::UnityEngine.SerializeField] private global::UnityEditor.VFX.VFXProperty m_Property;
        [global::UnityEngine.SerializeField] private global::UnityEditor.VFX.VFXSlot.Direction m_Direction;
        [global::UnityEngine.SerializeField] private System.Collections.Generic.List<global::UnityEditor.VFX.VFXSlot> m_LinkedSlots;
    }
}
