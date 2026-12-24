// Clean-room Unbound Input System implementation.
#pragma warning disable CS0108, CS0114, CS0169, CS0414, CS0618, CS0649, CS0660, CS0661, CS1591

namespace Unity.XR.OpenVR
{
    [global::UnityEngine.InputSystem.Layouts.InputControlLayout(commonUsages = new[] { "LeftHand", "RightHand" }, displayName = "Oculus Touch Controller (OpenVR)", hideInUI = true)]
    public unsafe partial class OpenVROculusTouchController : global::UnityEngine.InputSystem.XR.XRControllerWithRumble
    {
        public global::UnityEngine.InputSystem.Controls.Vector3Control deviceAngularVelocity { get => default; protected set { } }
        public global::UnityEngine.InputSystem.Controls.Vector3Control deviceVelocity { get => default; protected set { } }
        public global::UnityEngine.InputSystem.Controls.AxisControl grip { get => default; protected set { } }
        public global::UnityEngine.InputSystem.Controls.ButtonControl gripPressed { get => default; protected set { } }
        public global::UnityEngine.InputSystem.Controls.ButtonControl primaryButton { get => default; protected set { } }
        public global::UnityEngine.InputSystem.Controls.ButtonControl secondaryButton { get => default; protected set { } }
        public global::UnityEngine.InputSystem.Controls.Vector2Control thumbstick { get => default; protected set { } }
        public global::UnityEngine.InputSystem.Controls.ButtonControl thumbstickClicked { get => default; protected set { } }
        public global::UnityEngine.InputSystem.Controls.ButtonControl thumbstickTouched { get => default; protected set { } }
        public global::UnityEngine.InputSystem.Controls.AxisControl trigger { get => default; protected set { } }
        public global::UnityEngine.InputSystem.Controls.ButtonControl triggerPressed { get => default; protected set { } }
        public OpenVROculusTouchController() { }
        protected override void FinishSetup() { base.FinishSetup(); }
    }
}
