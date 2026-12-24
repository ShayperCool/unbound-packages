// Clean-room Unbound Input System implementation.
#pragma warning disable CS0108, CS0114, CS0169, CS0414, CS0618, CS0649, CS0660, CS0661, CS1591

namespace UnityEngine.InputSystem.Editor
{
#if UNITY_EDITOR
    [global::System.Serializable]
    internal partial class AdvancedDropdownState
    {
        [global::UnityEngine.SerializeField]
        internal global::UnityEngine.InputSystem.Editor.AdvancedDropdownState.AdvancedDropdownItemState[] states;
        [global::System.Serializable]
        internal partial class AdvancedDropdownItemState
        {
            public int itemId;
            public int selectedIndex;
            public global::UnityEngine.Vector2 scroll;
        }
    }
#endif
}
