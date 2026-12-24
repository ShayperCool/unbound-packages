// Clean-room Unbound Input System implementation.
#pragma warning disable CS0108, CS0114, CS0169, CS0414, CS0618, CS0649, CS0660, CS0661, CS1591

namespace UnityEngine.InputSystem.XR
{
    public unsafe partial class EyesControl : global::UnityEngine.InputSystem.InputControl<global::UnityEngine.InputSystem.XR.Eyes>
    {
        public global::UnityEngine.InputSystem.Controls.Vector3Control fixationPoint { get => default; set { } }
        public global::UnityEngine.InputSystem.Controls.AxisControl leftEyeOpenAmount { get => default; set { } }
        public global::UnityEngine.InputSystem.Controls.Vector3Control leftEyePosition { get => default; set { } }
        public global::UnityEngine.InputSystem.Controls.QuaternionControl leftEyeRotation { get => default; set { } }
        public global::UnityEngine.InputSystem.Controls.AxisControl rightEyeOpenAmount { get => default; set { } }
        public global::UnityEngine.InputSystem.Controls.Vector3Control rightEyePosition { get => default; set { } }
        public global::UnityEngine.InputSystem.Controls.QuaternionControl rightEyeRotation { get => default; set { } }
        public EyesControl() { }
        protected override void FinishSetup() { base.FinishSetup(); }
        public override global::UnityEngine.InputSystem.XR.Eyes ReadUnprocessedValueFromState(void* statePtr) { return default; }
        public override void WriteValueIntoState(global::UnityEngine.InputSystem.XR.Eyes value, void* statePtr) {  }
    }
}
