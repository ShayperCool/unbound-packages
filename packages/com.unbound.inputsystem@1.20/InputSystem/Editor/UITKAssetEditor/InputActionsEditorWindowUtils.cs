// Clean-room Unbound Input System implementation.
#pragma warning disable CS0108, CS0114, CS0169, CS0414, CS0618, CS0649, CS0660, CS0661, CS1591

namespace UnityEngine.InputSystem.Editor
{
#if UNITY_EDITOR
    internal partial class InputActionsEditorWindowUtils
    {
        [global::System.Serializable]
        internal partial struct WriteFileJsonNoName
        {
            public global::UnityEngine.InputSystem.InputActionMap.WriteMapJson[] maps;
            public global::UnityEngine.InputSystem.InputControlScheme.SchemeJson[] controlSchemes;
        }
    }
#endif
}
