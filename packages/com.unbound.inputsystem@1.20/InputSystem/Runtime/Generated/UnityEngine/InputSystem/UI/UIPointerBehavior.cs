// Clean-room Unbound Input System implementation.
#pragma warning disable CS0108, CS0114, CS0169, CS0414, CS0618, CS0649, CS0660, CS0661, CS1591

namespace UnityEngine.InputSystem.UI
{
#if UNITY_INPUT_SYSTEM_ENABLE_UI
    public enum UIPointerBehavior
    {
        SingleMouseOrPenButMultiTouchAndTrack = 0,
        SingleUnifiedPointer = 1,
        AllPointersAsIs = 2,
    }
#endif
}
