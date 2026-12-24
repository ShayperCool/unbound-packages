// Clean-room Unbound Input System implementation.
using System;
using Unity.Collections.LowLevel.Unsafe;

namespace UnityEngine.InputSystem
{
    public abstract unsafe partial class InputProcessor<TValue> : InputProcessor where TValue : struct
    {
        public abstract TValue Process(TValue value, InputControl control);

        public override object ProcessAsObject(object value, InputControl control)
        {
            if (value == null)
                throw new ArgumentNullException(nameof(value));
            if (!(value is TValue typed))
                throw new ArgumentException($"Expected value of type '{typeof(TValue).Name}', got '{value.GetType().Name}'.", nameof(value));
            return Process(typed, control);
        }

        public override void Process(void* buffer, int bufferSize, InputControl control)
        {
            int sz = UnsafeUtility.SizeOf<TValue>();
            if (buffer == null || bufferSize < sz)
                throw new ArgumentException($"Buffer too small for '{typeof(TValue).Name}'.", nameof(bufferSize));
            TValue val = default;
            UnsafeUtility.MemCpy(UnsafeUtility.AddressOf(ref val), buffer, sz);
            val = Process(val, control);
            UnsafeUtility.MemCpy(buffer, UnsafeUtility.AddressOf(ref val), sz);
        }
    }
}
