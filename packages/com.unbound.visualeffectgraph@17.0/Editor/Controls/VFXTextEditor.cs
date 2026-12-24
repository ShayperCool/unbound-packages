namespace UnityEditor.VFX.UI
{
    internal partial class VFXTextEditor : global::UnityEditor.EditorWindow, global::UnityEngine.ISerializationCallbackReceiver
    {
        [global::UnityEngine.SerializeField] private System.Collections.Generic.List<global::UnityEditor.VFX.UI.OpenedTextProvider> m_OpenedModels;
        public virtual void OnBeforeSerialize() { }
        public virtual void OnAfterDeserialize() { }
    }
}
