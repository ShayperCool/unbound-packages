// Clean-room Unbound Input System implementation.
#pragma warning disable CS0108, CS0114, CS0169, CS0414, CS0618, CS0649, CS0660, CS0661, CS1591

namespace Unity.XR.GoogleVr
{
    [global::UnityEngine.InputSystem.Layouts.InputControlLayout(commonUsages = new[] { "LeftHand", "RightHand" }, displayName = "Daydream Controller", hideInUI = true)]
    public unsafe partial class DaydreamController : global::UnityEngine.InputSystem.XR.XRController
    {
        public global::UnityEngine.InputSystem.Controls.ButtonControl app { get => default; protected set { } }
        public global::UnityEngine.InputSystem.Controls.Vector3Control deviceAcceleration { get => default; protected set { } }
        public global::UnityEngine.InputSystem.Controls.Vector3Control deviceVelocity { get => default; protected set { } }
        public global::UnityEngine.InputSystem.Controls.ButtonControl home { get => default; protected set { } }
        public global::UnityEngine.InputSystem.Controls.ButtonControl recentered { get => default; protected set { } }
        public global::UnityEngine.InputSystem.Controls.ButtonControl recentering { get => default; protected set { } }
        public global::UnityEngine.InputSystem.Controls.Vector2Control touchpad { get => default; protected set { } }
        public global::UnityEngine.InputSystem.Controls.ButtonControl touchpadClicked { get => default; protected set { } }
        public global::UnityEngine.InputSystem.Controls.ButtonControl touchpadTouched { get => default; protected set { } }
        public global::UnityEngine.InputSystem.Controls.ButtonControl volumeDown { get => default; protected set { } }
        public global::UnityEngine.InputSystem.Controls.ButtonControl volumeUp { get => default; protected set { } }
        public DaydreamController() { }
        protected override void FinishSetup() { base.FinishSetup(); }
    }
}
