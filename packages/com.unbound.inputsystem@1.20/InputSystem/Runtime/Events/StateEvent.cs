// Clean-room Unbound Input System implementation.
using System;
using System.Runtime.InteropServices;
using Unity.Collections;
using Unity.Collections.LowLevel.Unsafe;
using UnityEngine.InputSystem.Utilities;

namespace UnityEngine.InputSystem.LowLevel
{
    [StructLayout(LayoutKind.Explicit, Pack = 1, Size = 25)]
    public unsafe partial struct StateEvent : IInputEventTypeInfo
    {
        public const int Type = 1398030676; // 'STAT'
        internal const int kStateDataSizeToSubtract = 1;

        [FieldOffset(0)] public InputEvent baseEvent;
        [FieldOffset(20)] public FourCC stateFormat;
        [FieldOffset(24)] internal byte stateData;

        public uint stateSizeInBytes => baseEvent.sizeInBytes >= 24 ? baseEvent.sizeInBytes - 24u : 0u;

        public void* state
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
            fixed (StateEvent* ptr = &this)
                return new InputEventPtr((InputEvent*)ptr);
        }

        public TState GetState<TState>() where TState : struct, IInputStateTypeInfo
        {
            var size = UnsafeUtility.SizeOf<TState>();
            if (size > stateSizeInBytes)
                throw new InvalidOperationException($"StateEvent size ({stateSizeInBytes}) is smaller than {typeof(TState).Name} ({size}).");
            TState result = default;
            UnsafeUtility.MemCpy(UnsafeUtility.AddressOf(ref result), state, size);
            return result;
        }

        public static TState GetState<TState>(InputEventPtr ptr) where TState : struct, IInputStateTypeInfo
        {
            return From(ptr)->GetState<TState>();
        }

        public static int GetEventSizeWithPayload<TState>() where TState : struct
        {
            return 24 + UnsafeUtility.SizeOf<TState>();
        }

        public static StateEvent* From(InputEventPtr ptr)
        {
            if (!ptr.valid)
                throw new ArgumentNullException(nameof(ptr));
            if (!ptr.IsA<StateEvent>())
                throw new InvalidCastException($"Cannot cast event of type '{ptr.type}' into StateEvent.");
            return (StateEvent*)ptr.data;
        }

        public static NativeArray<byte> From(InputDevice device, out InputEventPtr eventPtr, Allocator allocator = Allocator.Temp)
        {
            return From(device, out eventPtr, allocator, useDefaultState: false);
        }

        public static NativeArray<byte> FromDefaultStateFor(InputDevice device, out InputEventPtr eventPtr, Allocator allocator = Allocator.Temp)
        {
            return From(device, out eventPtr, allocator, useDefaultState: true);
        }

        private static NativeArray<byte> From(InputDevice device, out InputEventPtr eventPtr, Allocator allocator, bool useDefaultState)
        {
            if (device == null)
                throw new ArgumentNullException(nameof(device));
            var stateSize = (int)device.m_StateBlock.alignedSizeInBytes;
            var eventSize = 24 + stateSize;
            var buffer = new NativeArray<byte>(eventSize, allocator);
            var ev = (StateEvent*)buffer.GetUnsafePtr();
            ev->baseEvent = new InputEvent(new FourCC(Type), eventSize, device.deviceId);
            ev->stateFormat = device.m_StateBlock.format;
            void* src = useDefaultState ? device.defaultStatePtr : device.currentStatePtr;
            if (src != null && stateSize > 0)
                UnsafeUtility.MemCpy(ev->state, src, stateSize);
            eventPtr = ev->ToEventPtr();
            return buffer;
        }
    }
}
