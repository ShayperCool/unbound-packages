// Clean-room Unbound Input System implementation.
#pragma warning disable CS0108, CS0114, CS0169, CS0414, CS0618, CS0649, CS0660, CS0661, CS1591

namespace Unity.XR.OpenVR
{
    [global::UnityEngine.InputSystem.Layouts.InputControlLayout(commonUsages = new[] { "LeftHand", "RightHand" }, displayName = "Handed Vive Tracker", hideInUI = true)]
    public unsafe partial class HandedViveTracker : global::Unity.XR.OpenVR.ViveTracker
    {
        public global::UnityEngine.InputSystem.Controls.AxisControl grip { get => default; protected set { } }
        public global::UnityEngine.InputSystem.Controls.ButtonControl gripPressed { get => default; protected set { } }
        public global::UnityEngine.InputSystem.Controls.ButtonControl primary { get => default; protected set { } }
        public global::UnityEngine.InputSystem.Controls.ButtonControl trackpadPressed { get => default; protected set { } }
        public global::UnityEngine.InputSystem.Controls.ButtonControl triggerPressed { get => default; protected set { } }
        public HandedViveTracker() { }
        protected override void FinishSetup() { base.FinishSetup(); }
    }
}
