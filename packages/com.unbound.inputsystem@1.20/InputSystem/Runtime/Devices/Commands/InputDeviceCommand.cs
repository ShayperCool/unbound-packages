// Clean-room Unbound Input System implementation.
using System;
using System.Runtime.InteropServices;
using Unity.Collections;
using Unity.Collections.LowLevel.Unsafe;
using UnityEngine.InputSystem.Utilities;

namespace UnityEngine.InputSystem.LowLevel
{
    [StructLayout(LayoutKind.Explicit, Size = 8)]
    public unsafe partial struct InputDeviceCommand : IInputDeviceCommandInfo
    {
        public const int BaseCommandSize = 8;
        public const long GenericSuccess = 1L;
        public const long GenericFailure = -1L;

        [FieldOffset(0)] public FourCC type;
        [FieldOffset(4)] public int sizeInBytes;

        public int payloadSizeInBytes => sizeInBytes - BaseCommandSize;

        public void* payloadPtr
        {
            get
            {
                fixed (InputDeviceCommand* p = &this)
                    return (byte*)p + BaseCommandSize;
            }
        }

        public FourCC typeStatic => default;

        public InputDeviceCommand(FourCC type, int sizeInBytes = BaseCommandSize)
        {
            this.type = type;
            this.sizeInBytes = sizeInBytes;
        }

        public static NativeArray<byte> AllocateNative(FourCC type, int payloadSize)
        {
            int total = BaseCommandSize + Math.Max(0, payloadSize);
            var arr = new NativeArray<byte>(total, Allocator.Temp);
            var cmd = (InputDeviceCommand*)arr.GetUnsafePtr();
            cmd->type = type;
            cmd->sizeInBytes = total;
            return arr;
        }
    }
}
