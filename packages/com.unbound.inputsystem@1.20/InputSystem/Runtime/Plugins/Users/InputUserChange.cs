// Clean-room Unbound Input System implementation.
#pragma warning disable CS0108, CS0114, CS0169, CS0414, CS0618, CS0649, CS0660, CS0661, CS1591

namespace UnityEngine.InputSystem.Users
{
    public enum InputUserChange
    {
        Added = 0,
        Removed = 1,
        DevicePaired = 2,
        DeviceUnpaired = 3,
        DeviceLost = 4,
        DeviceRegained = 5,
        AccountChanged = 6,
        AccountNameChanged = 7,
        AccountSelectionInProgress = 8,
        AccountSelectionCanceled = 9,
        AccountSelectionComplete = 10,
        ControlSchemeChanged = 11,
        ControlsChanged = 12,
    }
}
