// Clean-room Unbound Input System implementation.
#pragma warning disable CS0108, CS0114, CS0169, CS0414, CS0618, CS0649, CS0660, CS0661, CS1591

namespace UnityEngine.InputSystem
{
    public enum InputActionChange
    {
        ActionEnabled = 0,
        ActionDisabled = 1,
        ActionMapEnabled = 2,
        ActionMapDisabled = 3,
        ActionStarted = 4,
        ActionPerformed = 5,
        ActionCanceled = 6,
        BoundControlsAboutToChange = 7,
        BoundControlsChanged = 8,
    }
}
