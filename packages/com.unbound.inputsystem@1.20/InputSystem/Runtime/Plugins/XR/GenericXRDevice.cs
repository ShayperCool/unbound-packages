// Clean-room Unbound Input System implementation.
#pragma warning disable CS0108, CS0114, CS0169, CS0414, CS0618, CS0649, CS0660, CS0661, CS1591

namespace UnityEngine.InputSystem.XR
{
    [global::UnityEngine.InputSystem.Layouts.InputControlLayout(commonUsages = new[] { "LeftHand", "RightHand" }, displayName = "XR Controller", isGenericTypeOfDevice = true)]
    public unsafe partial class XRController : global::UnityEngine.InputSystem.TrackedDevice
    {
        public static global::UnityEngine.InputSystem.XR.XRController leftHand { get => default; }
        public static global::UnityEngine.InputSystem.XR.XRController rightHand { get => default; }
        public XRController() { }
        protected override void FinishSetup() { base.FinishSetup(); }
    }
}
