namespace UnityEditor.VFX
{
    internal partial class VFXParameter : global::UnityEditor.VFX.VFXSlotContainerModel<global::UnityEditor.VFX.VFXModel, global::UnityEditor.VFX.VFXModel>
    {
        [global::UnityEngine.SerializeField, global::UnityEngine.Serialization.FormerlySerializedAs("m_exposedName")] private string m_ExposedName;
        [global::UnityEngine.SerializeField, global::UnityEngine.Serialization.FormerlySerializedAs("m_exposed")] private bool m_Exposed;
        [global::UnityEngine.SerializeField] private int m_Order;
        [global::UnityEngine.SerializeField] private string m_Category;
        [global::UnityEngine.SerializeField] protected global::UnityEditor.VFX.VFXSerializableObject m_Min;
        [global::UnityEngine.SerializeField] protected global::UnityEditor.VFX.VFXSerializableObject m_Max;
        [global::UnityEngine.SerializeField] private bool m_IsOutput;
        [global::UnityEngine.SerializeField] protected System.Collections.Generic.List<string> m_EnumValues;
        [global::UnityEngine.SerializeField] private global::UnityEditor.VFX.VFXValueFilter m_ValueFilter;
        [global::UnityEngine.SerializeField] private string m_Tooltip;
        [global::UnityEngine.SerializeField] protected System.Collections.Generic.List<global::UnityEditor.VFX.VFXParameter.Node> m_Nodes;
    }
}
