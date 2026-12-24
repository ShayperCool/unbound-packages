// Clean-room Unbound Input System implementation.
#pragma warning disable CS0108, CS0114, CS0169, CS0414, CS0618, CS0649, CS0660, CS0661, CS1591

namespace Unity.XR.Oculus.Input
{
    [global::UnityEngine.InputSystem.Layouts.InputControlLayout(displayName = "Oculus Remote", hideInUI = true)]
    public unsafe partial class OculusRemote : global::UnityEngine.InputSystem.InputDevice
    {
        public global::UnityEngine.InputSystem.Controls.ButtonControl back { get => default; protected set { } }
        public global::UnityEngine.InputSystem.Controls.ButtonControl start { get => default; protected set { } }
        public global::UnityEngine.InputSystem.Controls.Vector2Control touchpad { get => default; protected set { } }
        public OculusRemote() { }
        protected override void FinishSetup() { base.FinishSetup(); }
    }
}
