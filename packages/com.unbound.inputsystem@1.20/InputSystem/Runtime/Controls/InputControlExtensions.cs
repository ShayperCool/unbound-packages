// Clean-room Unbound Input System implementation.
#pragma warning disable CS0108, CS0114, CS0169, CS0414, CS0618, CS0649, CS0660, CS0661, CS1591
using System;
using System.Collections;
using System.Collections.Generic;
using Unity.Collections.LowLevel.Unsafe;
using UnityEngine.InputSystem.Controls;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.InputSystem.Utilities;

namespace UnityEngine.InputSystem
{
    public static unsafe partial class InputControlExtensions
    {
        public static TControl FindInParentChain<TControl>(this InputControl control) where TControl : InputControl
        {
            var cur = control;
            while (cur != null)
            {
                if (cur is TControl match)
                    return match;
                cur = cur.parent;
            }
            return null;
        }

        public static void FindControlsRecursive<TControl>(this InputControl parent, IList<TControl> controls, Func<TControl, bool> predicate) where TControl : InputControl
        {
            if (parent == null || controls == null) return;
            var children = parent.children;
            for (int i = 0; i < children.Count; i++)
            {
                var child = children[i];
                if (child is TControl typed && (predicate == null || predicate(typed)))
                    controls.Add(typed);
                FindControlsRecursive(child, controls, predicate);
            }
        }

        public static bool IsPressed(this InputControl control, float buttonPressPoint = 0.0f)
        {
            if (control == null) return false;
            float threshold = buttonPressPoint > 0f ? buttonPressPoint :
                (control is ButtonControl bc ? bc.pressPointOrDefault : InputSystem.settings.defaultButtonPressPoint);
            return control.EvaluateMagnitude() >= threshold;
        }

        public static bool IsActuated(this InputControl control, float threshold = 0.0f)
        {
            if (control == null) return false;
            float mag = control.EvaluateMagnitude();
            if (mag < 0f) return false;
            return threshold > 0f ? mag >= threshold : mag > 0f;
        }

        public static object ReadValueAsObject(this InputControl control)
        {
            if (control == null) throw new ArgumentNullException(nameof(control));
            return control.ReadValueFromStateAsObject(control.currentStatePtr);
        }

        public static object ReadDefaultValueAsObject(this InputControl control)
        {
            if (control == null) throw new ArgumentNullException(nameof(control));
            return control.ReadValueFromStateAsObject(control.defaultStatePtr);
        }

        public static void ReadValueIntoBuffer(this InputControl control, void* buffer, int bufferSize)
        {
            if (control == null) throw new ArgumentNullException(nameof(control));
            control.ReadValueFromStateIntoBuffer(control.currentStatePtr, buffer, bufferSize);
        }

        public static void* GetStatePtrFromStateEvent(this InputControl control, InputEventPtr eventPtr)
        {
            if (control == null || !eventPtr.valid) return null;
            uint sizeInBits = control.m_StateBlock.sizeInBits;
            if (sizeInBits == 0)
                return null;
            uint devOff = control.device != null ? control.device.m_StateBlock.byteOffset : 0u;
            uint effByteOff = control.m_StateBlock.effectiveByteOffset;
            if (effByteOff < devOff)
                return null;
            uint relOff = effByteOff - devOff;
            uint localBitOff = control.m_StateBlock.effectiveBitOffset;
            uint byteSpan = (localBitOff + sizeInBits + 7u) >> 3;

            var dev = control.device;
            if (eventPtr.IsA<StateEvent>())
            {
                var se = StateEvent.From(eventPtr);
                if (dev != null && dev.m_StateBlock.format != default &&
                    se->stateFormat != dev.m_StateBlock.format &&
                    !(dev is Touchscreen && se->stateFormat == TouchState.Format))
                {
                    return null;
                }
                if ((ulong)relOff + byteSpan > se->stateSizeInBytes)
                    return null;
                return (byte*)se->state - devOff;
            }
            if (eventPtr.IsA<DeltaStateEvent>())
            {
                var de = DeltaStateEvent.From(eventPtr);
                bool isBitDelta = de->stateFormat == InputStateBlock.FormatBitDelta;
                if (isBitDelta)
                {
                    if (dev != null && de->baseEvent.deviceId != InputDevice.InvalidDeviceId && de->baseEvent.deviceId != dev.deviceId)
                        return null;
                }
                else
                {
                    if (dev != null && dev.m_StateBlock.format != default && de->stateFormat != dev.m_StateBlock.format)
                        return null;
                }
                uint payloadLen = isBitDelta
                    ? (de->deltaStateSizeInBytes >> 1)
                    : de->deltaStateSizeInBytes;
                if (relOff < de->stateOffset || (ulong)relOff + byteSpan > (ulong)de->stateOffset + payloadLen)
                    return null;
                if (isBitDelta)
                {
                    byte* maskSlice = (byte*)de->deltaState + payloadLen + (relOff - de->stateOffset);
                    bool anyMaskBitSet = false;
                    for (uint i = 0; i < sizeInBits; i++)
                    {
                        uint b = localBitOff + i;
                        if (((maskSlice[b >> 3] >> (int)(b & 7u)) & 1) != 0)
                        {
                            anyMaskBitSet = true;
                            break;
                        }
                    }
                    if (!anyMaskBitSet)
                        return null;
                }
                return (byte*)de->deltaState - de->stateOffset - devOff;
            }
            return null;
        }

        public static TValue ReadValueFromEvent<TValue>(this InputControl<TValue> control, InputEventPtr inputEvent) where TValue : struct
        {
            return ReadValueFromEvent(control, inputEvent, out var val) ? val : default;
        }

        public static bool ReadValueFromEvent<TValue>(this InputControl<TValue> control, InputEventPtr inputEvent, out TValue value) where TValue : struct
        {
            var ptr = GetStatePtrFromStateEvent(control, inputEvent);
            if (ptr == null)
            {
                value = default;
                return false;
            }
            value = control.ReadValueFromState(ptr);
            return true;
        }

        public static TValue ReadUnprocessedValueFromEvent<TValue>(this InputControl<TValue> control, InputEventPtr eventPtr) where TValue : struct
        {
            return ReadUnprocessedValueFromEvent(control, eventPtr, out var val) ? val : default;
        }

        public static bool ReadUnprocessedValueFromEvent<TValue>(this InputControl<TValue> control, InputEventPtr inputEvent, out TValue value) where TValue : struct
        {
            var ptr = GetStatePtrFromStateEvent(control, inputEvent);
            if (ptr == null)
            {
                value = default;
                return false;
            }
            value = control.ReadUnprocessedValueFromState(ptr);
            return true;
        }

        public static object ReadValueFromEventAsObject(this InputControl control, InputEventPtr inputEvent)
        {
            var ptr = GetStatePtrFromStateEvent(control, inputEvent);
            return ptr != null ? control.ReadValueFromStateAsObject(ptr) : null;
        }

        public static void WriteValueIntoState(this InputControl control, void* statePtr)
        {
            if (control == null || statePtr == null || control.currentStatePtr == null || control.m_StateBlock.sizeInBits == 0) return;
            control.m_StateBlock.CopyToFrom(statePtr, control.currentStatePtr);
        }

        public static void WriteValueIntoState<TValue>(this InputControl control, TValue value, void* statePtr) where TValue : struct
        {
            if (control is InputControl<TValue> typed)
                typed.WriteValueIntoState(value, statePtr);
            else if (control != null)
                control.WriteValueFromBufferIntoState(UnsafeUtility.AddressOf(ref value), UnsafeUtility.SizeOf<TValue>(), statePtr);
        }

        public static void WriteValueIntoState<TValue>(this InputControl<TValue> control, void* statePtr) where TValue : struct
        {
            if (control != null)
                control.WriteValueIntoState(control.ReadValue(), statePtr);
        }

        public static void WriteValueIntoState<TValue>(this InputControl<TValue> control, TValue value, void* statePtr) where TValue : struct
        {
            control?.WriteValueIntoState(value, statePtr);
        }

        public static void WriteValueIntoState<TValue, TState>(this InputControl<TValue> control, TValue value, ref TState state)
            where TValue : struct where TState : struct, IInputStateTypeInfo
        {
            control?.WriteValueIntoState(value, UnsafeUtility.AddressOf(ref state));
        }

        public static void WriteValueIntoEvent<TValue>(this InputControl control, TValue value, InputEventPtr eventPtr) where TValue : struct
        {
            var ptr = GetStatePtrFromStateEvent(control, eventPtr);
            if (ptr != null)
                WriteValueIntoState(control, value, ptr);
        }

        public static void WriteValueIntoEvent<TValue>(this InputControl<TValue> control, TValue value, InputEventPtr eventPtr) where TValue : struct
        {
            var ptr = GetStatePtrFromStateEvent(control, eventPtr);
            if (ptr != null)
                control.WriteValueIntoState(value, ptr);
        }

        public static void WriteValueFromObjectIntoEvent(this InputControl control, InputEventPtr eventPtr, object value)
        {
            var ptr = GetStatePtrFromStateEvent(control, eventPtr);
            if (ptr != null)
                control.WriteValueFromObjectIntoState(value, ptr);
        }

        public static void QueueValueChange<TValue>(this InputControl<TValue> control, TValue value, double time = -1.0d) where TValue : struct
        {
            InputSystem.QueueDeltaStateEvent(control, value, time);
        }

        public static void CopyState(this InputDevice device, void* buffer, int bufferSizeInBytes)
        {
            if (device == null || buffer == null || device.currentStatePtr == null) return;
            int sz = Math.Min(bufferSizeInBytes, device.m_StateSizeInBytes);
            if (sz > 0)
                UnsafeUtility.MemCpy(buffer, device.currentStatePtr, sz);
        }

        public static void CopyState<TState>(this InputDevice device, out TState state) where TState : struct, IInputStateTypeInfo
        {
            state = default;
            CopyState(device, UnsafeUtility.AddressOf(ref state), UnsafeUtility.SizeOf<TState>());
        }

        public static bool CheckStateIsAtDefault(this InputControl control) =>
            control != null && CheckStateIsAtDefault(control, control.currentStatePtr);

        public static bool CheckStateIsAtDefault(this InputControl control, void* statePtr, void* maskPtr = null)
        {
            if (control == null || statePtr == null || control.defaultStatePtr == null) return true;
            return !control.CompareValue(statePtr, control.defaultStatePtr);
        }

        public static bool CheckStateIsAtDefaultIgnoringNoise(this InputControl control) => CheckStateIsAtDefault(control);
        public static bool CheckStateIsAtDefaultIgnoringNoise(this InputControl control, void* statePtr) => CheckStateIsAtDefault(control, statePtr);

        public static bool CompareState(this InputControl control, void* statePtr, void* maskPtr = null) =>
            control != null && CompareState(control, control.currentStatePtr, statePtr, maskPtr);

        public static bool CompareState(this InputControl control, void* firstStatePtr, void* secondStatePtr, void* maskPtr = null)
        {
            if (control == null || firstStatePtr == null || secondStatePtr == null) return false;
            return control.CompareValue(firstStatePtr, secondStatePtr);
        }

        public static bool CompareStateIgnoringNoise(this InputControl control, void* statePtr) => CompareState(control, statePtr);

        public static bool HasValueChangeInState(this InputControl control, void* statePtr) =>
            control != null && statePtr != null && control.CompareValue(control.currentStatePtr, statePtr);

        public static bool HasValueChangeInEvent(this InputControl control, InputEventPtr eventPtr)
        {
            var ptr = GetStatePtrFromStateEvent(control, eventPtr);
            return ptr != null && HasValueChangeInState(control, ptr);
        }

        public static bool ResetToDefaultStateInEvent(this InputControl control, InputEventPtr eventPtr)
        {
            if (control == null || control.m_StateBlock.sizeInBits == 0) return false;
            var ptr = GetStatePtrFromStateEvent(control, eventPtr);
            if (ptr == null || control.defaultStatePtr == null) return false;
            control.m_StateBlock.CopyToFrom(ptr, control.defaultStatePtr);
            return true;
        }

        public static void AccumulateValueInEvent(this InputControl<float> control, void* currentStatePtr, InputEventPtr newState)
        {
            if (control == null || currentStatePtr == null) return;
            if (ReadUnprocessedValueFromEvent(control, newState, out float incoming))
            {
                float cur = control.ReadUnprocessedValueFromState(currentStatePtr);
                WriteValueIntoEvent(control, cur + incoming, newState);
            }
        }

        public static bool HasButtonPress(this InputEventPtr eventPtr, float magnitude = -1.0f, bool buttonControlsOnly = true) =>
            GetFirstButtonPressOrNull(eventPtr, magnitude, buttonControlsOnly) != null;

        public static InputControl GetFirstButtonPressOrNull(this InputEventPtr eventPtr, float magnitude = -1.0f, bool buttonControlsOnly = true)
        {
            foreach (var c in GetAllButtonPresses(eventPtr, magnitude, buttonControlsOnly))
                return c;
            return null;
        }

        public static IEnumerable<InputControl> GetAllButtonPresses(this InputEventPtr eventPtr, float magnitude = -1.0f, bool buttonControlsOnly = true)
        {
            if (!eventPtr.valid) yield break;
            var dev = InputSystem.GetDeviceById(eventPtr.deviceId);
            if (dev == null) yield break;
            float threshold = magnitude >= 0f ? magnitude : InputSystem.settings.defaultButtonPressPoint;
            var all = dev.allControls;
            for (int i = 0; i < all.Count; i++)
            {
                var c = all[i];
                if (buttonControlsOnly && !(c is ButtonControl)) continue;
                if (IsControlPressedInEvent(c, eventPtr, threshold))
                    yield return c;
            }
        }

        private static bool IsControlPressedInEvent(InputControl c, InputEventPtr eventPtr, float threshold)
        {
            var ptr = GetStatePtrFromStateEvent(c, eventPtr);
            return ptr != null && c.EvaluateMagnitude(ptr) >= threshold;
        }

        public static InputEventControlCollection EnumerateControls(this InputEventPtr eventPtr, Enumerate flags, InputDevice device = default, float magnitudeThreshold = 0.0f)
        {
            return new InputEventControlCollection(eventPtr, flags, device, magnitudeThreshold);
        }

        public static InputEventControlCollection EnumerateChangedControls(this InputEventPtr eventPtr, InputDevice device = default, float magnitudeThreshold = 0.0f)
        {
            return new InputEventControlCollection(eventPtr, Enumerate.IgnoreControlsInCurrentState, device, magnitudeThreshold);
        }

        public static ControlBuilder Setup(this InputControl control) => new ControlBuilder(control);
        public static DeviceBuilder Setup(this InputDevice device, int controlCount, int usageCount, int aliasCount) => new DeviceBuilder(device);

        public unsafe partial struct ControlBuilder
        {
            internal InputControl m_Control;
            internal ControlBuilder(InputControl control) { m_Control = control; }
            public InputControl control => m_Control;
            public ControlBuilder At(InputDevice device, int index) => this;
            public ControlBuilder WithParent(InputControl parent) { if (m_Control != null) m_Control.m_Parent = parent; return this; }
            public ControlBuilder WithName(string name) { if (m_Control != null) m_Control.m_Name = new InternedString(name); return this; }
            public ControlBuilder WithDisplayName(string displayName) { if (m_Control != null) m_Control.m_DisplayName = displayName; return this; }
            public ControlBuilder WithShortDisplayName(string shortDisplayName) { if (m_Control != null) m_Control.m_ShortDisplayName = shortDisplayName; return this; }
            public ControlBuilder WithLayout(InternedString layout) { if (m_Control != null) m_Control.m_Layout = layout; return this; }
            public ControlBuilder WithUsages(int startIndex, int count) => this;
            public ControlBuilder WithAliases(int startIndex, int count) => this;
            public ControlBuilder WithChildren(int startIndex, int count) => this;
            public ControlBuilder WithStateBlock(InputStateBlock stateBlock) { if (m_Control != null) m_Control.m_StateBlock = stateBlock; return this; }
            public ControlBuilder WithDefaultState(PrimitiveValue value) => this;
            public ControlBuilder WithMinAndMax(PrimitiveValue min, PrimitiveValue max) => this;
            public ControlBuilder WithProcessor<TProcessor, TValue>(TProcessor processor) where TProcessor : InputProcessor<TValue> where TValue : struct => this;
            public ControlBuilder IsNoisy(bool value) { if (m_Control != null) m_Control.noisy = value; return this; }
            public ControlBuilder IsSynthetic(bool value) { if (m_Control != null) m_Control.synthetic = value; return this; }
            public ControlBuilder DontReset(bool value) => this;
            public ControlBuilder IsButton(bool value) => this;
            public void Finish() { m_Control?.CallFinishSetupRecursive(); }
        }

        public unsafe partial struct DeviceBuilder
        {
            internal InputDevice m_Device;
            internal DeviceBuilder(InputDevice device) { m_Device = device; }
            public InputDevice device => m_Device;
            public DeviceBuilder WithName(string name) { if (m_Device != null) m_Device.m_Name = new InternedString(name); return this; }
            public DeviceBuilder WithDisplayName(string displayName) { if (m_Device != null) m_Device.m_DisplayName = displayName; return this; }
            public DeviceBuilder WithShortDisplayName(string shortDisplayName) { if (m_Device != null) m_Device.m_ShortDisplayName = shortDisplayName; return this; }
            public DeviceBuilder WithLayout(InternedString layout) { if (m_Device != null) m_Device.m_Layout = layout; return this; }
            public DeviceBuilder WithChildren(int startIndex, int count) => this;
            public DeviceBuilder WithStateBlock(InputStateBlock stateBlock) { if (m_Device != null) m_Device.m_StateBlock = stateBlock; return this; }
            public DeviceBuilder IsNoisy(bool value) { if (m_Device != null) m_Device.noisy = value; return this; }
            public DeviceBuilder WithControlUsage(int controlIndex, InternedString usage, InputControl control) => this;
            public DeviceBuilder WithControlAlias(int controlIndex, InternedString alias) => this;
            public DeviceBuilder WithStateOffsetToControlIndexMap(uint[] map) => this;
            public DeviceBuilder WithControlTree(byte[] controlTreeNodes, ushort[] controlTreeIndicies) => this;
            public void Finish() { m_Device?.CallFinishSetupRecursive(); }
        }

        [Flags]
        public enum Enumerate
        {
            IgnoreControlsInDefaultState = 1,
            IgnoreControlsInCurrentState = 2,
            IncludeSyntheticControls = 4,
            IncludeNoisyControls = 8,
            IncludeNonLeafControls = 16,
        }

        public unsafe partial struct InputEventControlCollection : IEnumerable<InputControl>
        {
            internal InputEventPtr m_EventPtr;
            internal Enumerate m_Flags;
            internal InputDevice m_Device;
            internal float m_MagnitudeThreshold;

            internal InputEventControlCollection(InputEventPtr eventPtr, Enumerate flags, InputDevice device, float magnitudeThreshold)
            {
                m_EventPtr = eventPtr;
                m_Flags = flags;
                m_Device = device ?? (eventPtr.valid ? InputSystem.GetDeviceById(eventPtr.deviceId) : null);
                m_MagnitudeThreshold = magnitudeThreshold;
            }

            public InputEventPtr eventPtr => m_EventPtr;

            public InputEventControlEnumerator GetEnumerator() => new InputEventControlEnumerator(this);
            IEnumerator<InputControl> IEnumerable<InputControl>.GetEnumerator() => GetEnumerator();
            IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
        }

        public unsafe partial struct InputEventControlEnumerator : IEnumerator<InputControl>
        {
            private readonly InputEventControlCollection m_Collection;
            private int m_Index;
            private InputControl m_Current;

            internal InputEventControlEnumerator(InputEventControlCollection collection)
            {
                m_Collection = collection;
                m_Index = -1;
                m_Current = null;
            }

            public InputControl Current => m_Current;
            object IEnumerator.Current => m_Current;

            public bool MoveNext()
            {
                var dev = m_Collection.m_Device;
                if (dev == null) return false;
                var all = dev.allControls;
                while (++m_Index < all.Count)
                {
                    var ctrl = all[m_Index];
                    if (ctrl == null) continue;
                    if ((m_Collection.m_Flags & Enumerate.IncludeNonLeafControls) == 0 && ctrl.children.Count > 0) continue;
                    if ((m_Collection.m_Flags & Enumerate.IncludeNoisyControls) == 0 && ctrl.noisy) continue;
                    if ((m_Collection.m_Flags & Enumerate.IncludeSyntheticControls) == 0 && ctrl.synthetic) continue;
                    var ptr = ctrl.GetStatePtrFromStateEvent(m_Collection.m_EventPtr);
                    if (ptr == null) continue;
                    if ((m_Collection.m_Flags & Enumerate.IgnoreControlsInCurrentState) != 0 && !ctrl.HasValueChangeInState(ptr)) continue;
                    if ((m_Collection.m_Flags & Enumerate.IgnoreControlsInDefaultState) != 0 && ctrl.CheckStateIsAtDefault(ptr)) continue;
                    if (m_Collection.m_MagnitudeThreshold > 0f && ctrl.EvaluateMagnitude(ptr) < m_Collection.m_MagnitudeThreshold) continue;
                    m_Current = ctrl;
                    return true;
                }
                m_Current = null;
                return false;
            }

            public void Reset() { m_Index = -1; m_Current = null; }
            public void Dispose() { }
        }
    }
}
