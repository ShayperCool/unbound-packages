// Clean-room Unbound Input System implementation.
#pragma warning disable CS0108, CS0114, CS0169, CS0414, CS0618, CS0649, CS0660, CS0661, CS1591

namespace UnityEngine.InputSystem.Switch
{
    [global::UnityEngine.InputSystem.Layouts.InputControlLayout(displayName = "Switch Pro Controller", stateType = typeof(global::UnityEngine.InputSystem.Switch.LowLevel.SwitchProControllerHIDInputState))]
    public unsafe partial class SwitchProControllerHID : global::UnityEngine.InputSystem.Switch.SwitchProController, global::UnityEngine.InputSystem.LowLevel.IEventPreProcessor, global::UnityEngine.InputSystem.LowLevel.IInputStateCallbackReceiver
    {
        public global::UnityEngine.InputSystem.Controls.ButtonControl captureButton { get => default; protected set { } }
        public global::UnityEngine.InputSystem.Controls.ButtonControl homeButton { get => default; protected set { } }
        public SwitchProControllerHID() { }
        public bool GetStateOffsetForEvent(global::UnityEngine.InputSystem.InputControl control, global::UnityEngine.InputSystem.LowLevel.InputEventPtr eventPtr, ref uint offset) { return default; }
        protected override void OnAdded() { base.OnAdded(); }
        public void OnNextUpdate() {  }
        public void OnStateEvent(global::UnityEngine.InputSystem.LowLevel.InputEventPtr eventPtr) {  }
        public bool PreProcessEvent(global::UnityEngine.InputSystem.LowLevel.InputEventPtr eventPtr) { return default; }
    }
}
