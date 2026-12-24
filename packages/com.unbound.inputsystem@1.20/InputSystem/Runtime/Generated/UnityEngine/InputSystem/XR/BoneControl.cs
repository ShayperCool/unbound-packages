// Clean-room Unbound Input System implementation.
#pragma warning disable CS0108, CS0114, CS0169, CS0414, CS0618, CS0649, CS0660, CS0661, CS1591

namespace UnityEngine.InputSystem.XR
{
    public unsafe partial class BoneControl : global::UnityEngine.InputSystem.InputControl<global::UnityEngine.InputSystem.XR.Bone>
    {
        public global::UnityEngine.InputSystem.Controls.IntegerControl parentBoneIndex { get => default; set { } }
        public global::UnityEngine.InputSystem.Controls.Vector3Control position { get => default; set { } }
        public global::UnityEngine.InputSystem.Controls.QuaternionControl rotation { get => default; set { } }
        public BoneControl() { }
        protected override void FinishSetup() { base.FinishSetup(); }
        public override global::UnityEngine.InputSystem.XR.Bone ReadUnprocessedValueFromState(void* statePtr) { return default; }
        public override void WriteValueIntoState(global::UnityEngine.InputSystem.XR.Bone value, void* statePtr) {  }
    }
}
