// Clean-room Unbound Input System implementation.
#pragma warning disable CS0108, CS0114, CS0169, CS0414, CS0618, CS0649, CS0660, CS0661, CS1591

namespace UnityEngine.InputSystem
{
    public enum InputDeviceChange
    {
        Added = 0,
        Removed = 1,
        Disconnected = 2,
        Reconnected = 3,
        Enabled = 4,
        Disabled = 5,
        UsageChanged = 6,
        ConfigurationChanged = 7,
        SoftReset = 8,
        HardReset = 9,
        Destroyed = 10,
    }
}
