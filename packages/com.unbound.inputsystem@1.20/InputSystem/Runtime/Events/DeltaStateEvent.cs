// Clean-room Unbound Input System implementation.
using System;
using System.Runtime.InteropServices;
using Unity.Collections;
using Unity.Collections.LowLevel.Unsafe;
using UnityEngine.InputSystem.Utilities;

namespace UnityEngine.InputSystem.LowLevel
{
    [StructLayout(LayoutKind.Explicit, Pack = 1, Size = 29)]
    public unsafe partial struct DeltaStateEvent : IInputEventTypeInfo
    {
        public const int Type = 1145852993; // 'DLTA'

        [FieldOffset(0)] public InputEvent baseEvent;
        [FieldOffset(20)] public FourCC stateFormat;
        [FieldOffset(24)] public uint stateOffset;
        [FieldOffset(28)] internal byte stateData;

        public uint deltaStateSizeInBytes => baseEvent.sizeInBytes >= 28 ? baseEvent.sizeInBytes - 28u : 0u;

        public void* deltaState
        {
            get
            {
                fixed (byte* ptr = &stateData)
                    return ptr;
            }
        }

        public FourCC typeStatic => new FourCC(Type);

        public InputEventPtr ToEventPtr()
        {
            fixed (DeltaStateEvent* ptr = &this)
                return new InputEventPtr((InputEvent*)ptr);
        }

        public static DeltaStateEvent* From(InputEventPtr ptr)
        {
            if (!ptr.valid)
                throw new ArgumentNullException(nameof(ptr));
            if (!ptr.IsA<DeltaStateEvent>())
                throw new InvalidCastException($"Cannot cast event of type '{ptr.type}' into DeltaStateEvent.");
            return (DeltaStateEvent*)ptr.data;
        }

        public static NativeArray<byte> From(InputControl control, out InputEventPtr eventPtr, Allocator allocator = Allocator.Temp)
        {
            if (control == null)
                throw new ArgumentNullException(nameof(control));
            var device = control.device;
            if (device == null || !device.added)
                throw new ArgumentException($"Control '{control}' is not part of an added device.", nameof(control));

            uint sizeInBits = control.m_StateBlock.sizeInBits;
            uint relByteOffset = control.m_StateBlock.effectiveByteOffset - device.m_StateBlock.byteOffset;
            int controlSize = sizeInBits > 0
                ? (int)((control.m_StateBlock.effectiveBitOffset + sizeInBits + 7u) >> 3)
                : 0;
            var eventSize = 28 + controlSize;
            var buffer = new NativeArray<byte>(eventSize, allocator);
            var ev = (DeltaStateEvent*)buffer.GetUnsafePtr();
            ev->baseEvent = new InputEvent(new FourCC(Type), eventSize, device.deviceId);
            ev->stateFormat = device.m_StateBlock.format;
            ev->stateOffset = relByteOffset;
            if (device.currentStatePtr != null && controlSize > 0 && relByteOffset < (uint)device.m_StateSizeInBytes)
            {
                int copyLen = Math.Min(controlSize, Math.Max(0, device.m_StateSizeInBytes - (int)relByteOffset));
                if (copyLen > 0)
                    UnsafeUtility.MemCpy(ev->deltaState, (byte*)device.currentStatePtr + relByteOffset, copyLen);
            }
            eventPtr = ev->ToEventPtr();
            return buffer;
        }
    }
}
