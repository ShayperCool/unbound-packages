// Clean-room Unbound Input System implementation.
#pragma warning disable CS0108, CS0114, CS0169, CS0414, CS0618, CS0649, CS0660, CS0661, CS1591

namespace UnityEngine.InputSystem.DualShock
{
    [global::UnityEngine.InputSystem.Layouts.InputControlLayout(displayName = "DualSense HID", stateType = typeof(global::UnityEngine.InputSystem.DualShock.LowLevel.DualSenseHIDInputReport))]
    public unsafe partial class DualSenseGamepadHID : global::UnityEngine.InputSystem.DualShock.DualShockGamepad, global::UnityEngine.InputSystem.LowLevel.IEventMerger, global::UnityEngine.InputSystem.LowLevel.IEventPreProcessor, global::UnityEngine.InputSystem.LowLevel.IInputStateCallbackReceiver
    {
        protected global::UnityEngine.Color? m_LightBarColor;
        public global::UnityEngine.InputSystem.Controls.ButtonControl leftTriggerButton { get => default; protected set { } }
        public global::UnityEngine.InputSystem.Controls.ButtonControl playStationButton { get => default; protected set { } }
        public global::UnityEngine.InputSystem.Controls.ButtonControl rightTriggerButton { get => default; protected set { } }
        public DualSenseGamepadHID() { }
        protected override void FinishSetup() { base.FinishSetup(); }
        public bool GetStateOffsetForEvent(global::UnityEngine.InputSystem.InputControl control, global::UnityEngine.InputSystem.LowLevel.InputEventPtr eventPtr, ref uint offset) { return default; }
        public void OnNextUpdate() {  }
        public void OnStateEvent(global::UnityEngine.InputSystem.LowLevel.InputEventPtr eventPtr) {  }
        public override void PauseHaptics() {  }
        public override void ResetHaptics() {  }
        public override void ResumeHaptics() {  }
        public override void SetLightBarColor(global::UnityEngine.Color color) {  }
        public bool SetMotorSpeedsAndLightBarColor(float? lowFrequency, float? highFrequency, global::UnityEngine.Color? color) { return default; }
        public override void SetMotorSpeeds(float lowFrequency, float highFrequency) {  }
        bool UnityEngine.InputSystem.LowLevel.IEventMerger.MergeForward(global::UnityEngine.InputSystem.LowLevel.InputEventPtr currentEventPtr, global::UnityEngine.InputSystem.LowLevel.InputEventPtr nextEventPtr) { return default; }
        bool UnityEngine.InputSystem.LowLevel.IEventPreProcessor.PreProcessEvent(global::UnityEngine.InputSystem.LowLevel.InputEventPtr eventPtr) { return default; }
    }
}
