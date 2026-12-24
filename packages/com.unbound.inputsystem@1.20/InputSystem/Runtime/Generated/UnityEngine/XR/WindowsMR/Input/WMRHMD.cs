// Clean-room Unbound Input System implementation.
#pragma warning disable CS0108, CS0114, CS0169, CS0414, CS0618, CS0649, CS0660, CS0661, CS1591

namespace UnityEngine.XR.WindowsMR.Input
{
#if UNITY_INPUT_SYSTEM_ENABLE_XR || UNITY_EDITOR
    [global::UnityEngine.InputSystem.Layouts.InputControlLayout(displayName = "Windows MR Headset", hideInUI = true)]
    public unsafe partial class WMRHMD : global::UnityEngine.InputSystem.XR.XRHMD
    {
        public global::UnityEngine.InputSystem.Controls.ButtonControl userPresence { get => default; protected set { } }
        public WMRHMD() { }
        protected override void FinishSetup() { base.FinishSetup(); }
    }
#endif
}
