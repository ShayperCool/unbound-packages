// Clean-room Unbound Input System implementation.
using System;
using Unity.Collections.LowLevel.Unsafe;
using UnityEngine.InputSystem.LowLevel;

namespace UnityEngine.InputSystem
{
    [Serializable]
    public abstract unsafe partial class InputControl<TValue> : InputControl where TValue : struct
    {
        internal InputProcessor<TValue>[] m_ProcessorStack;

        public override Type valueType => typeof(TValue);
        public override int valueSizeInBytes => UnsafeUtility.SizeOf<TValue>();

        public TValue value => ReadValue();

        protected override void FinishSetup()
        {
            base.FinishSetup();
        }

        public abstract TValue ReadUnprocessedValueFromState(void* statePtr);

        public TValue ReadUnprocessedValue()
        {
            var ptr = currentStatePtr;
            return ptr != null ? ReadUnprocessedValueFromState(ptr) : default;
        }

        public TValue ReadUnprocessedValueFromStateWithCaching(void* statePtr)
        {
            return statePtr != null ? ReadUnprocessedValueFromState(statePtr) : default;
        }

        public TValue ReadValueFromState(void* statePtr)
        {
            if (statePtr == null)
                return default;
            var val = ReadUnprocessedValueFromState(statePtr);
            return ProcessValue(val);
        }

        public TValue ReadValueFromStateWithCaching(void* statePtr)
        {
            return ReadValueFromState(statePtr);
        }

        public TValue ReadValue()
        {
            var ptr = currentStatePtr;
            return ptr != null ? ReadValueFromState(ptr) : default;
        }

        public TValue ReadValueFromPreviousFrame()
        {
            var ptr = previousFrameStatePtr;
            return ptr != null ? ReadValueFromState(ptr) : default;
        }

        public TValue ReadDefaultValue()
        {
            var ptr = defaultStatePtr;
            return ptr != null ? ReadValueFromState(ptr) : default;
        }

        public TValue ProcessValue(TValue value)
        {
            ProcessValue(ref value);
            return value;
        }

        public void ProcessValue(ref TValue value)
        {
            var stack = m_ProcessorStack;
            if (stack == null)
                return;
            for (int i = 0; i < stack.Length; i++)
            {
                if (stack[i] != null)
                    value = stack[i].Process(value, this);
            }
        }

        public override object ReadValueFromBufferAsObject(void* buffer, int bufferSize)
        {
            int sz = UnsafeUtility.SizeOf<TValue>();
            if (buffer == null || bufferSize < sz)
                throw new ArgumentException($"Buffer too small for {typeof(TValue).Name} (need {sz}, got {bufferSize}).");
            TValue val = default;
            UnsafeUtility.MemCpy(UnsafeUtility.AddressOf(ref val), buffer, sz);
            return val;
        }

        public override object ReadValueFromStateAsObject(void* statePtr)
        {
            return ReadValueFromState(statePtr);
        }

        public override void ReadValueFromStateIntoBuffer(void* statePtr, void* bufferPtr, int bufferSize)
        {
            int sz = UnsafeUtility.SizeOf<TValue>();
            if (bufferPtr == null || bufferSize < sz)
                throw new ArgumentException($"Buffer too small for {typeof(TValue).Name} (need {sz}, got {bufferSize}).");
            TValue val = ReadValueFromState(statePtr);
            UnsafeUtility.MemCpy(bufferPtr, UnsafeUtility.AddressOf(ref val), sz);
        }

        public override bool CompareValue(void* firstStatePtr, void* secondStatePtr)
        {
            TValue a = ReadUnprocessedValueFromState(firstStatePtr);
            TValue b = ReadUnprocessedValueFromState(secondStatePtr);
            return UnsafeUtility.MemCmp(UnsafeUtility.AddressOf(ref a), UnsafeUtility.AddressOf(ref b), UnsafeUtility.SizeOf<TValue>()) != 0;
        }

        internal override void AssignProcessorsInternal(InputProcessor[] processors)
        {
            if (processors == null || processors.Length == 0)
            {
                m_ProcessorStack = null;
                return;
            }
            int matchCount = 0;
            for (int i = 0; i < processors.Length; i++)
                if (processors[i] is InputProcessor<TValue>) matchCount++;
            if (matchCount == 0)
            {
                m_ProcessorStack = null;
                return;
            }
            var typed = new InputProcessor<TValue>[matchCount];
            int idx = 0;
            for (int i = 0; i < processors.Length; i++)
                if (processors[i] is InputProcessor<TValue> tp) typed[idx++] = tp;
            m_ProcessorStack = typed;
            m_OptimizedControlDataType = CalculateOptimizedControlDataType();
        }

        public virtual void WriteValueIntoState(TValue value, void* statePtr)
        {
            throw new NotSupportedException($"Control '{this}' does not support writing values of type '{typeof(TValue).Name}'.");
        }

        public override void WriteValueFromBufferIntoState(void* bufferPtr, int bufferSize, void* statePtr)
        {
            int sz = UnsafeUtility.SizeOf<TValue>();
            if (bufferPtr == null || bufferSize < sz)
                throw new ArgumentException($"Buffer too small for {typeof(TValue).Name} (need {sz}, got {bufferSize}).");
            TValue val = default;
            UnsafeUtility.MemCpy(UnsafeUtility.AddressOf(ref val), bufferPtr, sz);
            WriteValueIntoState(val, statePtr);
        }

        public override void WriteValueFromObjectIntoState(object value, void* statePtr)
        {
            if (value is TValue typed)
                WriteValueIntoState(typed, statePtr);
            else if (value != null)
                WriteValueIntoState((TValue)Convert.ChangeType(value, typeof(TValue)), statePtr);
        }
    }
}
