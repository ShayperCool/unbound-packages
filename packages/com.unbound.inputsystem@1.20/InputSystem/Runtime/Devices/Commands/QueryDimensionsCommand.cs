// Clean-room Unbound Input System implementation.
#pragma warning disable CS0108, CS0114, CS0169, CS0414, CS0618, CS0649, CS0660, CS0661, CS1591

namespace UnityEngine.InputSystem.LowLevel
{
    [global::System.Runtime.InteropServices.StructLayout(global::System.Runtime.InteropServices.LayoutKind.Explicit, Size = 16)]
    public unsafe partial struct QueryDimensionsCommand : global::UnityEngine.InputSystem.LowLevel.IInputDeviceCommandInfo
    {
        [global::System.Runtime.InteropServices.FieldOffset(0)]
        public global::UnityEngine.InputSystem.LowLevel.InputDeviceCommand baseCommand;
        [global::System.Runtime.InteropServices.FieldOffset(8)]
        public global::UnityEngine.Vector2 outDimensions;
        public static global::UnityEngine.InputSystem.Utilities.FourCC Type => new global::UnityEngine.InputSystem.Utilities.FourCC('D', 'I', 'M', 'S');
        public global::UnityEngine.InputSystem.Utilities.FourCC typeStatic => Type;
        public static global::UnityEngine.InputSystem.LowLevel.QueryDimensionsCommand Create()
        {
            return new QueryDimensionsCommand { baseCommand = new InputDeviceCommand(Type, 16) };
        }
    }
}
