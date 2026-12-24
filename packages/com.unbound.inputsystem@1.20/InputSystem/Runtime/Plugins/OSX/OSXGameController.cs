// Clean-room Unbound Input System implementation.
#pragma warning disable CS0108, CS0114, CS0169, CS0414, CS0618, CS0649, CS0660, CS0661, CS1591

namespace UnityEngine.InputSystem.OSX
{
    [global::UnityEngine.InputSystem.Layouts.InputControlLayout(displayName = "Nimbus+ Gamepad", stateType = typeof(global::UnityEngine.InputSystem.OSX.LowLevel.NimbusPlusHIDInputReport))]
    public unsafe partial class NimbusGamepadHid : global::UnityEngine.InputSystem.Gamepad
    {
        public global::UnityEngine.InputSystem.Controls.ButtonControl homeButton { get => default; protected set { } }
        public NimbusGamepadHid() { }
        protected override void FinishSetup() { base.FinishSetup(); }
    }
}
