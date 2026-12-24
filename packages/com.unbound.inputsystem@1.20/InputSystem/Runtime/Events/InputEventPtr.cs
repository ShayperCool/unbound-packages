// Clean-room Unbound Input System implementation.
using System;
using UnityEngine.InputSystem.Utilities;

namespace UnityEngine.InputSystem.LowLevel
{
    public unsafe partial struct InputEventPtr : IEquatable<InputEventPtr>
    {
        private readonly InputEvent* m_EventPtr;

        public InputEventPtr(InputEvent* eventPtr)
        {
            m_EventPtr = eventPtr;
        }

        public bool valid => m_EventPtr != null;
        public InputEvent* data => m_EventPtr;

        public bool handled
        {
            get => valid && m_EventPtr->handled;
            set
            {
                if (!valid) throw new InvalidOperationException("InputEventPtr is null.");
                m_EventPtr->handled = value;
            }
        }

        public int id
        {
            get => valid ? m_EventPtr->eventId : 0;
            set
            {
                if (!valid) throw new InvalidOperationException("InputEventPtr is null.");
                m_EventPtr->eventId = value;
            }
        }

        public FourCC type => valid ? m_EventPtr->type : default;
        public uint sizeInBytes => valid ? m_EventPtr->sizeInBytes : 0u;

        public int deviceId
        {
            get => valid ? m_EventPtr->deviceId : InputDevice.InvalidDeviceId;
            set
            {
                if (!valid) throw new InvalidOperationException("InputEventPtr is null.");
                m_EventPtr->deviceId = value;
            }
        }

        public double time
        {
            get => valid ? m_EventPtr->time : 0.0;
            set
            {
                if (!valid) throw new InvalidOperationException("InputEventPtr is null.");
                m_EventPtr->time = value;
            }
        }

        internal double internalTime
        {
            get => valid ? m_EventPtr->internalTime : 0.0;
            set
            {
                if (!valid) throw new InvalidOperationException("InputEventPtr is null.");
                m_EventPtr->internalTime = value;
            }
        }

        public bool IsA<TOtherEvent>() where TOtherEvent : struct, IInputEventTypeInfo
        {
            if (m_EventPtr == null)
                return false;
            return m_EventPtr->type == default(TOtherEvent).typeStatic;
        }

        public InputEventPtr Next()
        {
            if (!valid)
                return default;
            return new InputEventPtr(InputEvent.GetNextInMemory(m_EventPtr));
        }

        public InputEvent* ToPointer() => m_EventPtr;
        public static InputEventPtr From(InputEvent* eventPtr) => new InputEventPtr(eventPtr);
        public static InputEvent* FromInputEventPtr(InputEventPtr eventPtr) => eventPtr.m_EventPtr;

        public static implicit operator InputEventPtr(InputEvent* eventPtr) => new InputEventPtr(eventPtr);
        public static implicit operator InputEvent*(InputEventPtr eventPtr) => eventPtr.m_EventPtr;

        public bool Equals(InputEventPtr other) => m_EventPtr == other.m_EventPtr;
        public override bool Equals(object obj) => obj is InputEventPtr other && m_EventPtr == other.m_EventPtr;
        public override int GetHashCode() => ((IntPtr)m_EventPtr).GetHashCode();

        public static bool operator ==(InputEventPtr left, InputEventPtr right) => left.m_EventPtr == right.m_EventPtr;
        public static bool operator !=(InputEventPtr left, InputEventPtr right) => left.m_EventPtr != right.m_EventPtr;

        public override string ToString() => valid ? m_EventPtr->ToString() : "null";
    }
}
