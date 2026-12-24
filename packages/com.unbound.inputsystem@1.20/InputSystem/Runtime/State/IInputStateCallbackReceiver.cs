// Clean-room Unbound Input System implementation.
#pragma warning disable CS0108, CS0114, CS0169, CS0414, CS0618, CS0649, CS0660, CS0661, CS1591

namespace UnityEngine.InputSystem.LowLevel
{
    public unsafe partial interface IInputStateCallbackReceiver
    {
        bool GetStateOffsetForEvent(global::UnityEngine.InputSystem.InputControl control, global::UnityEngine.InputSystem.LowLevel.InputEventPtr eventPtr, ref uint offset);
        void OnNextUpdate();
        void OnStateEvent(global::UnityEngine.InputSystem.LowLevel.InputEventPtr eventPtr);
    }
}
