// Clean-room Unbound Input System implementation.
#pragma warning disable CS0108, CS0114, CS0169, CS0414, CS0618, CS0649, CS0660, CS0661, CS1591

namespace Unity.XR.Oculus.Input
{
    [global::UnityEngine.InputSystem.Layouts.InputControlLayout(commonUsages = new[] { "LeftHand", "RightHand" }, displayName = "GearVR Controller", hideInUI = true)]
    public unsafe partial class GearVRTrackedController : global::UnityEngine.InputSystem.XR.XRController
    {
        public global::UnityEngine.InputSystem.Controls.ButtonControl back { get => default; protected set { } }
        public global::UnityEngine.InputSystem.Controls.Vector3Control deviceAcceleration { get => default; protected set { } }
        public global::UnityEngine.InputSystem.Controls.Vector3Control deviceAngularAcceleration { get => default; protected set { } }
        public global::UnityEngine.InputSystem.Controls.Vector3Control deviceAngularVelocity { get => default; protected set { } }
        public global::UnityEngine.InputSystem.Controls.Vector2Control touchpad { get => default; protected set { } }
        public global::UnityEngine.InputSystem.Controls.ButtonControl touchpadClicked { get => default; protected set { } }
        public global::UnityEngine.InputSystem.Controls.ButtonControl touchpadTouched { get => default; protected set { } }
        public global::UnityEngine.InputSystem.Controls.AxisControl trigger { get => default; protected set { } }
        public global::UnityEngine.InputSystem.Controls.ButtonControl triggerPressed { get => default; protected set { } }
        public GearVRTrackedController() { }
        protected override void FinishSetup() { base.FinishSetup(); }
    }
}
