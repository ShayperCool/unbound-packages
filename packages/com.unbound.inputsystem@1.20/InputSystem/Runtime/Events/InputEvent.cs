// Clean-room Unbound Input System implementation.
using System;
using System.Runtime.InteropServices;
using Unity.Collections.LowLevel.Unsafe;
using UnityEngine.InputSystem.Utilities;
using UnityEngineInternal.Input;

namespace UnityEngine.InputSystem.LowLevel
{
    [StructLayout(LayoutKind.Explicit, Pack = 1, Size = 20)]
    public unsafe partial struct InputEvent
    {
        public const int InvalidEventId = 0;
        internal const uint kHandledMask = 0x80000000u;
        internal const uint kIdMask = 0x7FFFFFFFu;
        internal const int kAlignment = 4;

        [FieldOffset(0)] internal NativeInputEvent m_Event;

        public FourCC type
        {
            get => new FourCC((int)m_Event.type);
            set => m_Event.type = (NativeInputEventType)(int)value;
        }

        public uint sizeInBytes
        {
            get => m_Event.sizeInBytes;
            set
            {
                if (value > ushort.MaxValue)
                    throw new ArgumentException($"Event size {value} exceeds maximum {ushort.MaxValue}.", nameof(value));
                m_Event.sizeInBytes = (ushort)value;
            }
        }

        public int eventId
        {
            get => (int)((uint)m_Event.eventId & kIdMask);
            set => m_Event.eventId = (int)(((uint)m_Event.eventId & kHandledMask) | ((uint)value & kIdMask));
        }

        public int deviceId
        {
            get => m_Event.deviceId;
            set => m_Event.deviceId = (ushort)value;
        }

        public double time
        {
            get => m_Event.time - NativeInputSystem.currentTimeOffsetToRealtimeSinceStartup;
            set => m_Event.time = value + NativeInputSystem.currentTimeOffsetToRealtimeSinceStartup;
        }

        internal double internalTime
        {
            get => m_Event.time;
            set => m_Event.time = value;
        }

        public bool handled
        {
            get => ((uint)m_Event.eventId & kHandledMask) != 0;
            set
            {
                if (value)
                    m_Event.eventId = (int)((uint)m_Event.eventId | kHandledMask);
                else
                    m_Event.eventId = (int)((uint)m_Event.eventId & ~kHandledMask);
            }
        }

        public InputEvent(FourCC type, int sizeInBytes, int deviceId, double time = -1.0d)
        {
            if (time < 0)
                time = NativeInputSystem.currentTime;
            else
                time += NativeInputSystem.currentTimeOffsetToRealtimeSinceStartup;

            m_Event = new NativeInputEvent((NativeInputEventType)(int)type, sizeInBytes, deviceId, time);
        }

        internal static uint AlignSizeInBytes(uint sizeInBytes) => (sizeInBytes + 3u) & ~3u;

        internal static InputEvent* GetNextInMemory(InputEvent* currentPtr)
        {
            uint aligned = AlignSizeInBytes(currentPtr->sizeInBytes);
            return (InputEvent*)((byte*)currentPtr + aligned);
        }

        public static bool Equals(InputEvent* first, InputEvent* second)
        {
            if (first == second)
                return true;
            if (first == null || second == null)
                return false;
            if (first->sizeInBytes != second->sizeInBytes)
                return false;
            return UnsafeUtility.MemCmp(first, second, first->sizeInBytes) == 0;
        }

        public override string ToString()
        {
            return $"id={eventId} type={type} device={deviceId} size={sizeInBytes} time={time}";
        }
    }
}
