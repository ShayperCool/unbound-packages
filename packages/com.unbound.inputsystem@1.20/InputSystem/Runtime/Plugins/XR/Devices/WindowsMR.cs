// Clean-room Unbound Input System implementation.
#pragma warning disable CS0108, CS0114, CS0169, CS0414, CS0618, CS0649, CS0660, CS0661, CS1591

namespace UnityEngine.XR.WindowsMR.Input
{
#if UNITY_INPUT_SYSTEM_ENABLE_XR || UNITY_EDITOR
    [global::UnityEngine.InputSystem.Layouts.InputControlLayout(commonUsages = new[] { "LeftHand", "RightHand" }, displayName = "HoloLens Hand", hideInUI = true)]
    public unsafe partial class HololensHand : global::UnityEngine.InputSystem.XR.XRController
    {
        public global::UnityEngine.InputSystem.Controls.ButtonControl airTap { get => default; protected set { } }
        public global::UnityEngine.InputSystem.Controls.Vector3Control deviceVelocity { get => default; protected set { } }
        public global::UnityEngine.InputSystem.Controls.Vector3Control sourceLossMitigationDirection { get => default; protected set { } }
        public global::UnityEngine.InputSystem.Controls.AxisControl sourceLossRisk { get => default; protected set { } }
        public HololensHand() { }
        protected override void FinishSetup() { base.FinishSetup(); }
    }
#endif
}
