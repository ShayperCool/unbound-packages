// Clean-room Unbound Input System implementation.
#pragma warning disable CS0108, CS0114, CS0169, CS0414, CS0618, CS0649, CS0660, CS0661, CS1591

namespace Unity.XR.Oculus.Input
{
    public unsafe partial class OculusTrackingReference : global::UnityEngine.InputSystem.TrackedDevice
    {
        public global::UnityEngine.InputSystem.Controls.ButtonControl isTracked { get => default; protected set { } }
        public global::UnityEngine.InputSystem.Controls.IntegerControl trackingState { get => default; protected set { } }
        public OculusTrackingReference() { }
        protected override void FinishSetup() { base.FinishSetup(); }
    }
}
