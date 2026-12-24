// Clean-room Unbound Input System implementation.
#pragma warning disable CS0108, CS0114, CS0169, CS0414, CS0618, CS0649, CS0660, CS0661, CS1591

namespace UnityEngine.InputSystem.iOS
{
    [global::UnityEngine.InputSystem.Layouts.InputControlLayout(displayName = "iOS DualSense Gamepad", stateType = typeof(global::UnityEngine.InputSystem.iOS.LowLevel.iOSGameControllerState))]
    public unsafe partial class DualSenseGampadiOS : global::UnityEngine.InputSystem.DualShock.DualShockGamepad
    {
        public DualSenseGampadiOS() { }
    }
}
