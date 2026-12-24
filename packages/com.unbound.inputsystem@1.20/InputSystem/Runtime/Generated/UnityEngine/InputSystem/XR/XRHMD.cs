// Clean-room Unbound Input System implementation.
#pragma warning disable CS0108, CS0114, CS0169, CS0414, CS0618, CS0649, CS0660, CS0661, CS1591

namespace UnityEngine.InputSystem.XR
{
    [global::UnityEngine.InputSystem.Layouts.InputControlLayout(canRunInBackground = true, displayName = "XR HMD", isGenericTypeOfDevice = true)]
    public unsafe partial class XRHMD : global::UnityEngine.InputSystem.TrackedDevice
    {
        public global::UnityEngine.InputSystem.Controls.Vector3Control centerEyePosition { get => default; protected set { } }
        public global::UnityEngine.InputSystem.Controls.QuaternionControl centerEyeRotation { get => default; protected set { } }
        public global::UnityEngine.InputSystem.Controls.Vector3Control leftEyePosition { get => default; protected set { } }
        public global::UnityEngine.InputSystem.Controls.QuaternionControl leftEyeRotation { get => default; protected set { } }
        public global::UnityEngine.InputSystem.Controls.Vector3Control rightEyePosition { get => default; protected set { } }
        public global::UnityEngine.InputSystem.Controls.QuaternionControl rightEyeRotation { get => default; protected set { } }
        public XRHMD() { }
        protected override void FinishSetup() { base.FinishSetup(); }
    }
}
