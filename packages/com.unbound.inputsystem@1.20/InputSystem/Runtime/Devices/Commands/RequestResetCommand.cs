// Clean-room Unbound Input System implementation.
using System.Runtime.InteropServices;
using UnityEngine.InputSystem.Utilities;

namespace UnityEngine.InputSystem.LowLevel
{
    [StructLayout(LayoutKind.Explicit, Size = 8)]
    public unsafe partial struct RequestResetCommand : IInputDeviceCommandInfo
    {
        public static FourCC Type => new FourCC('R', 'S', 'E', 'T');
        public FourCC typeStatic => Type;

        [FieldOffset(0)] public InputDeviceCommand baseCommand;

        public static RequestResetCommand Create()
        {
            return new RequestResetCommand { baseCommand = new InputDeviceCommand(Type, 8) };
        }
    }

    [StructLayout(LayoutKind.Explicit, Size = 16)]
    internal struct WarpMousePositionCommand : IInputDeviceCommandInfo
    {
        public static FourCC Type => new FourCC('W', 'P', 'M', 'S');
        public FourCC typeStatic => Type;

        [FieldOffset(0)] public InputDeviceCommand baseCommand;
        [FieldOffset(8)] public Vector2 warpPositionInPlayerDisplaySpace;

        public static WarpMousePositionCommand Create(Vector2 position)
        {
            return new WarpMousePositionCommand
            {
                baseCommand = new InputDeviceCommand(Type, 16),
                warpPositionInPlayerDisplaySpace = position,
            };
        }
    }

    [StructLayout(LayoutKind.Explicit, Size = 16)]
    internal struct DualMotorRumbleCommand : IInputDeviceCommandInfo
    {
        public static FourCC Type => new FourCC('R', 'M', 'B', 'L');
        public FourCC typeStatic => Type;

        [FieldOffset(0)] public InputDeviceCommand baseCommand;
        [FieldOffset(8)] public float lowFrequencyMotorSpeed;
        [FieldOffset(12)] public float highFrequencyMotorSpeed;

        public static DualMotorRumbleCommand Create(float lowFrequency, float highFrequency)
        {
            return new DualMotorRumbleCommand
            {
                baseCommand = new InputDeviceCommand(Type, 16),
                lowFrequencyMotorSpeed = lowFrequency,
                highFrequencyMotorSpeed = highFrequency,
            };
        }
    }
}
