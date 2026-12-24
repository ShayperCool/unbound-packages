// Clean-room Unbound Input System implementation.
#pragma warning disable CS0108, CS0114, CS0169, CS0414, CS0618, CS0649, CS0660, CS0661, CS1591

namespace UnityEngine.InputSystem.Editor
{
#if UNITY_EDITOR
    [global::System.Serializable]
    internal partial class InputActionsEditorState
    {
        [global::UnityEngine.SerializeField]
        internal int m_selectedActionMapIndex;
        [global::UnityEngine.SerializeField]
        internal int m_selectedActionIndex;
        [global::UnityEngine.SerializeField]
        internal int m_selectedBindingIndex;
        [global::UnityEngine.SerializeField]
        internal global::UnityEngine.InputSystem.Editor.SelectionType m_selectionType;
        [global::UnityEngine.SerializeField]
        internal int m_selectedControlSchemeIndex;
        [global::UnityEngine.SerializeField]
        internal int m_selectedDeviceRequirementIndex;
    }
#endif
}
