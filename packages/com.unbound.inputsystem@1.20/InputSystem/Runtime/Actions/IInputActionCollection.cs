// Clean-room Unbound Input System implementation.
#pragma warning disable CS0108, CS0114, CS0169, CS0414, CS0618, CS0649, CS0660, CS0661, CS1591

namespace UnityEngine.InputSystem
{
    public unsafe partial interface IInputActionCollection : global::System.Collections.Generic.IEnumerable<global::UnityEngine.InputSystem.InputAction>
    {
        global::UnityEngine.InputSystem.InputBinding? bindingMask { get; set; }
        global::UnityEngine.InputSystem.Utilities.ReadOnlyArray<global::UnityEngine.InputSystem.InputControlScheme> controlSchemes { get; }
        global::UnityEngine.InputSystem.Utilities.ReadOnlyArray<global::UnityEngine.InputSystem.InputDevice>? devices { get; set; }
        bool Contains(global::UnityEngine.InputSystem.InputAction action);
        void Disable();
        void Enable();
    }
}
