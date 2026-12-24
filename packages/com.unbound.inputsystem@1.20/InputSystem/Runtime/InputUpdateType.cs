// Clean-room Unbound Input System implementation.
#pragma warning disable CS0108, CS0114, CS0169, CS0414, CS0618, CS0649, CS0660, CS0661, CS1591

namespace UnityEngine.InputSystem.LowLevel
{
    [global::System.Flags]
    public enum InputUpdateType
    {
        None = 0,
        Dynamic = 1,
        Fixed = 2,
        BeforeRender = 4,
        Editor = 8,
        Manual = 16,
        Default = 11,
    }
}
