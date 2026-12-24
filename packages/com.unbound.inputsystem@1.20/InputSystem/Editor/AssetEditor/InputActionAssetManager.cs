// Clean-room Unbound Input System implementation.
#pragma warning disable CS0108, CS0114, CS0169, CS0414, CS0618, CS0649, CS0660, CS0661, CS1591

namespace UnityEngine.InputSystem.Editor
{
#if UNITY_EDITOR
    internal partial class InputActionAssetManager : global::UnityEngine.ScriptableObject
    {
        [global::UnityEngine.SerializeField]
        internal global::UnityEngine.InputSystem.InputActionAsset m_AssetObjectForEditing;
        [global::UnityEngine.SerializeField]
        internal global::UnityEngine.InputSystem.InputActionAsset m_ImportedAssetObject;
        [global::UnityEngine.SerializeField]
        internal string m_AssetGUID;
        [global::UnityEngine.SerializeField]
        internal string m_ImportedAssetJson;
        [global::UnityEngine.SerializeField]
        internal bool m_IsDirty;
    }
#endif
}
