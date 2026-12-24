// Clean-room Unbound Input System implementation.
#pragma warning disable CS0108, CS0114, CS0169, CS0414, CS0618, CS0649, CS0660, CS0661, CS1591

namespace Unity.XR.Oculus.Input
{
    [global::UnityEngine.InputSystem.Layouts.InputControlLayout(displayName = "Oculus Headset", hideInUI = true)]
    public unsafe partial class OculusHMD : global::UnityEngine.InputSystem.XR.XRHMD
    {
        public global::UnityEngine.InputSystem.Controls.Vector3Control centerEyeAcceleration { get => default; protected set { } }
        public global::UnityEngine.InputSystem.Controls.Vector3Control centerEyeAngularAcceleration { get => default; protected set { } }
        public global::UnityEngine.InputSystem.Controls.Vector3Control centerEyeAngularVelocity { get => default; protected set { } }
        public global::UnityEngine.InputSystem.Controls.Vector3Control deviceAcceleration { get => default; protected set { } }
        public global::UnityEngine.InputSystem.Controls.Vector3Control deviceAngularAcceleration { get => default; protected set { } }
        public global::UnityEngine.InputSystem.Controls.Vector3Control deviceAngularVelocity { get => default; protected set { } }
        public global::UnityEngine.InputSystem.Controls.Vector3Control leftEyeAcceleration { get => default; protected set { } }
        public global::UnityEngine.InputSystem.Controls.Vector3Control leftEyeAngularAcceleration { get => default; protected set { } }
        public global::UnityEngine.InputSystem.Controls.Vector3Control leftEyeAngularVelocity { get => default; protected set { } }
        public global::UnityEngine.InputSystem.Controls.Vector3Control rightEyeAcceleration { get => default; protected set { } }
        public global::UnityEngine.InputSystem.Controls.Vector3Control rightEyeAngularAcceleration { get => default; protected set { } }
        public global::UnityEngine.InputSystem.Controls.Vector3Control rightEyeAngularVelocity { get => default; protected set { } }
        public global::UnityEngine.InputSystem.Controls.ButtonControl userPresence { get => default; protected set { } }
        public OculusHMD() { }
        protected override void FinishSetup() { base.FinishSetup(); }
    }
}
