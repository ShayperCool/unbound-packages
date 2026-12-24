// Clean-room Unbound Input System implementation.
#pragma warning disable CS0108, CS0114, CS0169, CS0414, CS0618, CS0649, CS0660, CS0661, CS1591

namespace Unity.XR.OpenVR
{
    [global::UnityEngine.InputSystem.Layouts.InputControlLayout(displayName = "OpenVR Headset", hideInUI = true)]
    public unsafe partial class OpenVRHMD : global::UnityEngine.InputSystem.XR.XRHMD
    {
        public global::UnityEngine.InputSystem.Controls.Vector3Control centerEyeAngularVelocity { get => default; protected set { } }
        public global::UnityEngine.InputSystem.Controls.Vector3Control centerEyeVelocity { get => default; protected set { } }
        public global::UnityEngine.InputSystem.Controls.Vector3Control deviceAngularVelocity { get => default; protected set { } }
        public global::UnityEngine.InputSystem.Controls.Vector3Control deviceVelocity { get => default; protected set { } }
        public global::UnityEngine.InputSystem.Controls.Vector3Control leftEyeAngularVelocity { get => default; protected set { } }
        public global::UnityEngine.InputSystem.Controls.Vector3Control leftEyeVelocity { get => default; protected set { } }
        public global::UnityEngine.InputSystem.Controls.Vector3Control rightEyeAngularVelocity { get => default; protected set { } }
        public global::UnityEngine.InputSystem.Controls.Vector3Control rightEyeVelocity { get => default; protected set { } }
        public OpenVRHMD() { }
        protected override void FinishSetup() { base.FinishSetup(); }
    }
}
