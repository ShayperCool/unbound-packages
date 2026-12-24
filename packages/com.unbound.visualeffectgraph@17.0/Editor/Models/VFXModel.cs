namespace UnityEditor.VFX
{
    internal abstract partial class VFXModel : global::UnityEditor.VFX.VFXObject
    {
        [global::UnityEngine.SerializeField] private System.Collections.Generic.List<string> m_UIIgnoredErrors;
        [global::UnityEngine.SerializeField] protected global::UnityEditor.VFX.VFXModel m_Parent;
        [global::UnityEngine.SerializeField] protected System.Collections.Generic.List<global::UnityEditor.VFX.VFXModel> m_Children;
        [global::UnityEngine.SerializeField] protected global::UnityEngine.Vector2 m_UIPosition;
        [global::UnityEngine.SerializeField] protected bool m_UICollapsed;
        [global::UnityEngine.SerializeField] protected bool m_UISuperCollapsed;
    }
}
