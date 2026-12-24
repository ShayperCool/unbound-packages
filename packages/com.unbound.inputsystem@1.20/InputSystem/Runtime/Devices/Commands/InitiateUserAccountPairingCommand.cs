// Clean-room Unbound Input System implementation.
#pragma warning disable CS0108, CS0114, CS0169, CS0414, CS0618, CS0649, CS0660, CS0661, CS1591

namespace UnityEngine.InputSystem.LowLevel
{
    [global::System.Runtime.InteropServices.StructLayout(global::System.Runtime.InteropServices.LayoutKind.Explicit, Size = 8)]
    public unsafe partial struct InitiateUserAccountPairingCommand : global::UnityEngine.InputSystem.LowLevel.IInputDeviceCommandInfo
    {
        [global::System.Runtime.InteropServices.FieldOffset(0)]
        public global::UnityEngine.InputSystem.LowLevel.InputDeviceCommand baseCommand;
        public static global::UnityEngine.InputSystem.Utilities.FourCC Type => new global::UnityEngine.InputSystem.Utilities.FourCC('P', 'A', 'I', 'R');
        public global::UnityEngine.InputSystem.Utilities.FourCC typeStatic => Type;
        public static global::UnityEngine.InputSystem.LowLevel.InitiateUserAccountPairingCommand Create()
        {
            return new InitiateUserAccountPairingCommand { baseCommand = new InputDeviceCommand(Type, 8) };
        }
        public enum Result
        {
            SuccessfullyInitiated = 1,
            ErrorNotSupported = -1,
            ErrorAlreadyInProgress = -2,
        }
    }
}
