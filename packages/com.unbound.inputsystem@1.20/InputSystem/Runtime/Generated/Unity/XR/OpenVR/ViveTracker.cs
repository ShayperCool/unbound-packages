// Clean-room Unbound Input System implementation.
#pragma warning disable CS0108, CS0114, CS0169, CS0414, CS0618, CS0649, CS0660, CS0661, CS1591

namespace Unity.XR.OpenVR
{
    [global::UnityEngine.InputSystem.Layouts.InputControlLayout(displayName = "Vive Tracker")]
    public unsafe partial class ViveTracker : global::UnityEngine.InputSystem.TrackedDevice
    {
        public global::UnityEngine.InputSystem.Controls.Vector3Control deviceAngularVelocity { get => default; protected set { } }
        public global::UnityEngine.InputSystem.Controls.Vector3Control deviceVelocity { get => default; protected set { } }
        public ViveTracker() { }
        protected override void FinishSetup() { base.FinishSetup(); }
    }
}
