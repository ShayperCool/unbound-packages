// Clean-room Unbound Input System implementation.
#pragma warning disable CS0108, CS0114, CS0169, CS0414, CS0618, CS0649, CS0660, CS0661, CS1591

namespace UnityEngine.XR.WindowsMR.Input
{
#if UNITY_INPUT_SYSTEM_ENABLE_XR || UNITY_EDITOR
    [global::UnityEngine.InputSystem.Layouts.InputControlLayout(commonUsages = new[] { "LeftHand", "RightHand" }, displayName = "Windows MR Controller", hideInUI = true)]
    public unsafe partial class WMRSpatialController : global::UnityEngine.InputSystem.XR.XRControllerWithRumble
    {
        public global::UnityEngine.InputSystem.Controls.AxisControl batteryLevel { get => default; protected set { } }
        public global::UnityEngine.InputSystem.Controls.Vector3Control deviceAngularVelocity { get => default; protected set { } }
        public global::UnityEngine.InputSystem.Controls.Vector3Control deviceVelocity { get => default; protected set { } }
        public global::UnityEngine.InputSystem.Controls.AxisControl grip { get => default; protected set { } }
        public global::UnityEngine.InputSystem.Controls.ButtonControl gripPressed { get => default; protected set { } }
        public global::UnityEngine.InputSystem.Controls.Vector2Control joystick { get => default; protected set { } }
        public global::UnityEngine.InputSystem.Controls.ButtonControl joystickClicked { get => default; protected set { } }
        public global::UnityEngine.InputSystem.Controls.ButtonControl menu { get => default; protected set { } }
        public global::UnityEngine.InputSystem.Controls.Vector3Control pointerPosition { get => default; protected set { } }
        public global::UnityEngine.InputSystem.Controls.QuaternionControl pointerRotation { get => default; protected set { } }
        public global::UnityEngine.InputSystem.Controls.Vector3Control sourceLossMitigationDirection { get => default; protected set { } }
        public global::UnityEngine.InputSystem.Controls.AxisControl sourceLossRisk { get => default; protected set { } }
        public global::UnityEngine.InputSystem.Controls.Vector2Control touchpad { get => default; protected set { } }
        public global::UnityEngine.InputSystem.Controls.ButtonControl touchpadClicked { get => default; protected set { } }
        public global::UnityEngine.InputSystem.Controls.ButtonControl touchpadTouched { get => default; protected set { } }
        public global::UnityEngine.InputSystem.Controls.AxisControl trigger { get => default; protected set { } }
        public global::UnityEngine.InputSystem.Controls.ButtonControl triggerPressed { get => default; protected set { } }
        public WMRSpatialController() { }
        protected override void FinishSetup() { base.FinishSetup(); }
    }
#endif
}
