// Clean-room Unbound Input System implementation.
#pragma warning disable CS0108, CS0114, CS0169, CS0414, CS0618, CS0649, CS0660, CS0661, CS1591

namespace UnityEngine.InputSystem
{
    public unsafe partial interface IInputActionCollection2 : global::UnityEngine.InputSystem.IInputActionCollection
    {
        global::System.Collections.Generic.IEnumerable<global::UnityEngine.InputSystem.InputBinding> bindings { get; }
        global::UnityEngine.InputSystem.InputAction FindAction(string actionNameOrId, bool throwIfNotFound = false);
        int FindBinding(global::UnityEngine.InputSystem.InputBinding mask, out global::UnityEngine.InputSystem.InputAction action);
    }
}
