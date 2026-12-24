// Clean-room Unbound Input System implementation.
#pragma warning disable CS0108, CS0114, CS0169, CS0414, CS0618, CS0649, CS0660, CS0661, CS1591

namespace UnityEngine.InputSystem.iOS.LowLevel
{
    [global::UnityEngine.InputSystem.Layouts.InputControlLayout(hideInUI = true, stateType = typeof(global::UnityEngine.InputSystem.iOS.LowLevel.iOSStepCounterState), variants = "StepCounter")]
    public unsafe partial class iOSStepCounter : global::UnityEngine.InputSystem.StepCounter
    {
        public static global::UnityEngine.InputSystem.iOS.LowLevel.MotionAuthorizationStatus AuthorizationStatus { get => default; }
        public iOSStepCounter() { }
        protected override long ExecuteCommand(global::UnityEngine.InputSystem.LowLevel.InputDeviceCommand* commandPtr) { return default; }
        public static bool IsAvailable() { return default; }
    }
}
