// Clean-room Unbound Input System implementation.
#pragma warning disable CS0108, CS0114, CS0169, CS0414, CS0618, CS0649, CS0660, CS0661, CS1591
using System;
using System.Collections;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Text;
using Unity.Collections;
using Unity.Collections.LowLevel.Unsafe;
using UnityEngine.InputSystem.LowLevel;

namespace UnityEngine.InputSystem.Utilities
{
    public sealed unsafe partial class InputActionTrace : IEnumerable<InputActionTrace.ActionEventPtr>, IDisposable
    {
        private static readonly FourCC kActionEventType = new FourCC('A', 'C', 'T', 'N');

        [StructLayout(LayoutKind.Explicit, Pack = 1, Size = 52)]
        internal struct RecordedActionEvent
        {
            [FieldOffset(0)] public InputEvent baseEvent;
            [FieldOffset(20)] public double startTime;
            [FieldOffset(28)] public int actionIndex;
            [FieldOffset(32)] public int controlIndex;
            [FieldOffset(36)] public int interactionIndex;
            [FieldOffset(40)] public int phase;
            [FieldOffset(44)] public int valueSizeInBytes;
            [FieldOffset(48)] public int valueTypeIndex;

            public const int kHeaderSize = 52;

            public byte* valuePtr
            {
                get
                {
                    fixed (RecordedActionEvent* ptr = &this)
                        return (byte*)ptr + kHeaderSize;
                }
            }
        }

        private InputEventBuffer m_EventBuffer;
        private readonly List<InputAction> m_Actions = new List<InputAction>(8);
        private readonly List<InputControl> m_Controls = new List<InputControl>(8);
        private readonly List<IInputInteraction> m_Interactions = new List<IInputInteraction>(4);
        private readonly List<Type> m_ValueTypes = new List<Type>(8);
        private readonly List<InputAction> m_SubscribedActions = new List<InputAction>(4);
        private readonly List<InputActionMap> m_SubscribedActionMaps = new List<InputActionMap>(4);
        private readonly Action<InputAction.CallbackContext> m_ActionCallback;
        private readonly Action<InputAction.CallbackContext> m_ActionMapCallback;
        private readonly Action<InputAction.CallbackContext> m_GlobalCallback;
        private bool m_SubscribedToAll;
        private bool m_Disposed;

        public InputEventBuffer buffer => m_EventBuffer;
        public int count => m_EventBuffer.eventCount;

        public InputActionTrace()
        {
            m_ActionCallback = OnSubscribedActionCallback;
            m_ActionMapCallback = OnSubscribedActionMapCallback;
            m_GlobalCallback = RecordAction;
        }

        public InputActionTrace(InputAction action) : this()
        {
            if (action == null)
                throw new ArgumentNullException(nameof(action));
            SubscribeTo(action);
        }

        public InputActionTrace(InputActionMap actionMap) : this()
        {
            if (actionMap == null)
                throw new ArgumentNullException(nameof(actionMap));
            SubscribeTo(actionMap);
        }

        ~InputActionTrace()
        {
            DisposeInternal(disposing: false);
        }

        private void OnSubscribedActionCallback(InputAction.CallbackContext context)
        {
            if (m_SubscribedToAll || m_Disposed)
                return;
            // Avoid duplicate recording when both an InputAction and its parent InputActionMap are subscribed.
            var map = context.action?.actionMap;
            if (map != null)
            {
                for (int i = 0; i < m_SubscribedActionMaps.Count; i++)
                    if (ReferenceEquals(m_SubscribedActionMaps[i], map))
                        return;
            }
            RecordAction(context);
        }

        private void OnSubscribedActionMapCallback(InputAction.CallbackContext context)
        {
            if (m_SubscribedToAll || m_Disposed)
                return;
            RecordAction(context);
        }

        public void SubscribeToAll()
        {
            if (m_SubscribedToAll)
                return;
            m_SubscribedToAll = true;
            InputSystem.EnsureInitialized().m_OnAnyActionTriggered += m_GlobalCallback;
        }

        public void UnsubscribeFromAll()
        {
            if (m_SubscribedToAll)
            {
                m_SubscribedToAll = false;
                if (InputSystem.s_Manager != null)
                    InputSystem.s_Manager.m_OnAnyActionTriggered -= m_GlobalCallback;
            }

            for (int i = 0; i < m_SubscribedActions.Count; i++)
            {
                var act = m_SubscribedActions[i];
                if (act != null)
                {
                    act.started -= m_ActionCallback;
                    act.performed -= m_ActionCallback;
                    act.canceled -= m_ActionCallback;
                }
            }
            m_SubscribedActions.Clear();

            for (int i = 0; i < m_SubscribedActionMaps.Count; i++)
            {
                var map = m_SubscribedActionMaps[i];
                if (map != null)
                    map.actionTriggered -= m_ActionMapCallback;
            }
            m_SubscribedActionMaps.Clear();
        }

        public void SubscribeTo(InputAction action)
        {
            if (action == null)
                throw new ArgumentNullException(nameof(action));
            for (int i = 0; i < m_SubscribedActions.Count; i++)
                if (ReferenceEquals(m_SubscribedActions[i], action))
                    return;

            action.started += m_ActionCallback;
            action.performed += m_ActionCallback;
            action.canceled += m_ActionCallback;
            m_SubscribedActions.Add(action);
        }

        public void SubscribeTo(InputActionMap actionMap)
        {
            if (actionMap == null)
                throw new ArgumentNullException(nameof(actionMap));
            for (int i = 0; i < m_SubscribedActionMaps.Count; i++)
                if (ReferenceEquals(m_SubscribedActionMaps[i], actionMap))
                    return;

            actionMap.actionTriggered += m_ActionMapCallback;
            m_SubscribedActionMaps.Add(actionMap);
        }

        public void UnsubscribeFrom(InputAction action)
        {
            if (action == null)
                throw new ArgumentNullException(nameof(action));
            for (int i = m_SubscribedActions.Count - 1; i >= 0; i--)
            {
                if (ReferenceEquals(m_SubscribedActions[i], action))
                {
                    action.started -= m_ActionCallback;
                    action.performed -= m_ActionCallback;
                    action.canceled -= m_ActionCallback;
                    m_SubscribedActions.RemoveAt(i);
                    return;
                }
            }
        }

        public void UnsubscribeFrom(InputActionMap actionMap)
        {
            if (actionMap == null)
                throw new ArgumentNullException(nameof(actionMap));
            for (int i = m_SubscribedActionMaps.Count - 1; i >= 0; i--)
            {
                if (ReferenceEquals(m_SubscribedActionMaps[i], actionMap))
                {
                    actionMap.actionTriggered -= m_ActionMapCallback;
                    m_SubscribedActionMaps.RemoveAt(i);
                    return;
                }
            }
        }

        public void RecordAction(InputAction.CallbackContext context)
        {
            if (m_Disposed)
                return;

            var action = context.action;
            var control = context.control;
            var interaction = context.interaction;

            int valueSize = 0;
            if (action != null || control != null)
            {
                valueSize = context.valueSizeInBytes;
                if (valueSize < 0)
                    valueSize = 0;
            }

            int totalSize = RecordedActionEvent.kHeaderSize + valueSize;
            var rawPtr = m_EventBuffer.AllocateEvent(totalSize, capacityIncrementInBytes: 2048, allocator: Allocator.Persistent);
            var rec = (RecordedActionEvent*)rawPtr;

            int deviceId = control?.device != null ? control.device.deviceId : InputDevice.InvalidDeviceId;
            rec->baseEvent = new InputEvent(kActionEventType, totalSize, deviceId, context.time);
            rec->startTime = context.startTime;
            rec->actionIndex = FindOrAdd(m_Actions, action);
            rec->controlIndex = FindOrAdd(m_Controls, control);
            rec->interactionIndex = FindOrAdd(m_Interactions, interaction);
            rec->phase = (int)context.phase;
            rec->valueSizeInBytes = valueSize;
            rec->valueTypeIndex = FindOrAdd(m_ValueTypes, context.valueType);

            if (valueSize > 0)
            {
                byte* dst = (byte*)rec + RecordedActionEvent.kHeaderSize;
                UnsafeUtility.MemClear(dst, valueSize);
                if (action != null)
                    context.ReadValue(dst, valueSize);
                else if (control != null && control.currentStatePtr != null)
                    control.ReadValueFromStateIntoBuffer(control.currentStatePtr, dst, valueSize);
            }
        }

        private static int FindOrAdd<T>(List<T> list, T item) where T : class
        {
            if (item == null)
                return -1;
            int count = list.Count;
            for (int i = 0; i < count; i++)
            {
                if (ReferenceEquals(list[i], item))
                    return i;
            }
            list.Add(item);
            return count;
        }

        internal InputAction GetAction(int index) =>
            (uint)index < (uint)m_Actions.Count ? m_Actions[index] : null;

        internal InputControl GetControl(int index) =>
            (uint)index < (uint)m_Controls.Count ? m_Controls[index] : null;

        internal IInputInteraction GetInteraction(int index) =>
            (uint)index < (uint)m_Interactions.Count ? m_Interactions[index] : null;

        internal Type GetValueType(int index) =>
            (uint)index < (uint)m_ValueTypes.Count ? m_ValueTypes[index] : null;

        public void Clear()
        {
            m_EventBuffer.Reset();
            m_Actions.Clear();
            m_Controls.Clear();
            m_Interactions.Clear();
            m_ValueTypes.Clear();
        }

        public void Dispose()
        {
            DisposeInternal(disposing: true);
            GC.SuppressFinalize(this);
        }

        private void DisposeInternal(bool disposing)
        {
            m_Disposed = true;
            if (disposing)
            {
                UnsubscribeFromAll();
                m_Actions.Clear();
                m_Controls.Clear();
                m_Interactions.Clear();
                m_ValueTypes.Clear();
            }
            m_EventBuffer.Dispose();
        }

        public IEnumerator<ActionEventPtr> GetEnumerator()
        {
            return new Enumerator(this);
        }

        IEnumerator IEnumerable.GetEnumerator()
        {
            return GetEnumerator();
        }

        public override string ToString()
        {
            if (count == 0)
                return "[]";

            var sb = new StringBuilder();
            sb.Append('[');
            bool first = true;
            var cur = (InputEvent*)m_EventBuffer.bufferPtr.data;
            int n = m_EventBuffer.eventCount;
            for (int i = 0; i < n && cur != null; i++)
            {
                if (!first)
                    sb.Append(",\n");
                first = false;
                var ptr = new ActionEventPtr(this, (RecordedActionEvent*)cur);
                sb.Append(ptr.ToString());
                cur = InputEvent.GetNextInMemory(cur);
            }
            sb.Append(']');
            return sb.ToString();
        }

        private struct Enumerator : IEnumerator<ActionEventPtr>
        {
            private readonly InputActionTrace m_Trace;
            private readonly InputEvent* m_Buffer;
            private readonly int m_EventCount;
            private InputEvent* m_CurrentEvent;
            private int m_CurrentIndex;

            public Enumerator(InputActionTrace trace)
            {
                m_Trace = trace;
                m_Buffer = trace.m_EventBuffer.bufferPtr.data;
                m_EventCount = trace.m_EventBuffer.eventCount;
                m_CurrentEvent = null;
                m_CurrentIndex = -1;
            }

            public ActionEventPtr Current => new ActionEventPtr(m_Trace, (RecordedActionEvent*)m_CurrentEvent);
            object IEnumerator.Current => Current;

            public bool MoveNext()
            {
                if (m_Buffer == null || m_CurrentIndex + 1 >= m_EventCount)
                {
                    m_CurrentEvent = null;
                    return false;
                }
                m_CurrentIndex++;
                m_CurrentEvent = m_CurrentIndex == 0 ? m_Buffer : InputEvent.GetNextInMemory(m_CurrentEvent);
                return true;
            }

            public void Reset()
            {
                m_CurrentEvent = null;
                m_CurrentIndex = -1;
            }

            public void Dispose()
            {
                m_CurrentEvent = null;
            }
        }

        public unsafe partial struct ActionEventPtr
        {
            internal InputActionTrace m_Trace;
            internal RecordedActionEvent* m_Event;

            internal ActionEventPtr(InputActionTrace trace, RecordedActionEvent* evt)
            {
                m_Trace = trace;
                m_Event = evt;
            }

            public InputAction action => m_Event != null && m_Trace != null ? m_Trace.GetAction(m_Event->actionIndex) : null;
            public InputControl control => m_Event != null && m_Trace != null ? m_Trace.GetControl(m_Event->controlIndex) : null;
            public IInputInteraction interaction => m_Event != null && m_Trace != null ? m_Trace.GetInteraction(m_Event->interactionIndex) : null;
            public InputActionPhase phase => m_Event != null ? (InputActionPhase)m_Event->phase : InputActionPhase.Disabled;
            public double time => m_Event != null ? m_Event->baseEvent.time : 0.0;
            public double startTime => m_Event != null ? m_Event->startTime : 0.0;
            public double duration => m_Event != null ? (m_Event->baseEvent.time - m_Event->startTime) : 0.0;
            public int valueSizeInBytes => m_Event != null ? m_Event->valueSizeInBytes : 0;

            public object ReadValueAsObject()
            {
                if (m_Event == null)
                    throw new InvalidOperationException("ActionEventPtr is invalid.");

                int size = m_Event->valueSizeInBytes;
                if (size <= 0)
                    return null;

                byte* ptr = (byte*)m_Event + RecordedActionEvent.kHeaderSize;
                var recordedType = m_Trace != null ? m_Trace.GetValueType(m_Event->valueTypeIndex) : null;
                var ctrl = control;
                if (ctrl != null && (recordedType == null || (ctrl.valueType == recordedType && ctrl.valueSizeInBytes == size)))
                    return ctrl.ReadValueFromBufferAsObject(ptr, size);

                var valueType = recordedType ?? action?.activeValueType;
                if (valueType == typeof(float) && size >= sizeof(float)) return *(float*)ptr;
                if (valueType == typeof(Vector2) && size >= sizeof(Vector2)) return *(Vector2*)ptr;
                if (valueType == typeof(Vector3) && size >= sizeof(Vector3)) return *(Vector3*)ptr;
                if (valueType == typeof(Quaternion) && size >= sizeof(Quaternion)) return *(Quaternion*)ptr;
                if (valueType == typeof(int) && size >= sizeof(int)) return *(int*)ptr;
                if (valueType == typeof(bool) && size >= sizeof(bool)) return *(bool*)ptr;
                if (valueType == typeof(double) && size >= sizeof(double)) return *(double*)ptr;
                if (valueType != null && valueType.IsValueType && Marshal.SizeOf(valueType) <= size)
                    return Marshal.PtrToStructure((IntPtr)ptr, valueType);

                return null;
            }

            public void ReadValue(void* buffer, int bufferSize)
            {
                if (m_Event == null)
                    throw new InvalidOperationException("ActionEventPtr is invalid.");
                if (buffer == null)
                    throw new ArgumentNullException(nameof(buffer));

                int size = m_Event->valueSizeInBytes;
                if (bufferSize < size)
                    throw new ArgumentException($"Expected buffer of at least {size} bytes but got buffer of only {bufferSize} bytes instead.", nameof(bufferSize));

                if (size > 0)
                    UnsafeUtility.MemCpy(buffer, (byte*)m_Event + RecordedActionEvent.kHeaderSize, size);
            }

            public TValue ReadValue<TValue>() where TValue : struct
            {
                if (m_Event == null)
                    throw new InvalidOperationException("ActionEventPtr is invalid.");

                int size = UnsafeUtility.SizeOf<TValue>();
                if (size > m_Event->valueSizeInBytes)
                    throw new InvalidOperationException($"Cannot read value of type '{typeof(TValue).Name}' ({size} bytes) from action event with {m_Event->valueSizeInBytes} value bytes.");

                TValue value = default;
                if (size > 0)
                    UnsafeUtility.MemCpy(UnsafeUtility.AddressOf(ref value), (byte*)m_Event + RecordedActionEvent.kHeaderSize, size);
                return value;
            }

            public override string ToString()
            {
                if (m_Event == null)
                    return "<null>";

                var act = action;
                var ctrl = control;
                var actionName = act != null ? act.ToString() : "<none>";
                var controlPath = ctrl != null ? ctrl.path : "<none>";
                object val = m_Event->valueSizeInBytes > 0 ? ReadValueAsObject() : null;
                return $"{{ action={actionName}, phase={phase}, time={time}, control={controlPath}, value={val}, interaction={interaction} }}";
            }
        }
    }
}
