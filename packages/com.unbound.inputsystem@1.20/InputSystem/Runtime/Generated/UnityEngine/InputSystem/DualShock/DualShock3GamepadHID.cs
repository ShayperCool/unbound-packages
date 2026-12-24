// Clean-room Unbound Input System implementation.
#pragma warning disable CS0108, CS0114, CS0169, CS0414, CS0618, CS0649, CS0660, CS0661, CS1591

namespace UnityEngine.InputSystem.DualShock
{
    [global::UnityEngine.InputSystem.Layouts.InputControlLayout(displayName = "PS3 Controller", hideInUI = true, stateType = typeof(global::UnityEngine.InputSystem.DualShock.LowLevel.DualShock3HIDInputReport))]
    public unsafe partial class DualShock3GamepadHID : global::UnityEngine.InputSystem.DualShock.DualShockGamepad
    {
        public global::UnityEngine.InputSystem.Controls.ButtonControl leftTriggerButton { get => default; protected set { } }
        public global::UnityEngine.InputSystem.Controls.ButtonControl playStationButton { get => default; protected set { } }
        public global::UnityEngine.InputSystem.Controls.ButtonControl rightTriggerButton { get => default; protected set { } }
        public DualShock3GamepadHID() { }
        protected override void FinishSetup() { base.FinishSetup(); }
    }
}
