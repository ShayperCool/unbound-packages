// Clean-room Unbound Input System implementation.
using System;
using Unity.Collections.LowLevel.Unsafe;

namespace UnityEngine.InputSystem
{
    public abstract unsafe partial class InputBindingComposite<TValue> : InputBindingComposite where TValue : struct
    {
        public override Type valueType => typeof(TValue);
        public override int valueSizeInBytes => UnsafeUtility.SizeOf<TValue>();

        public abstract TValue ReadValue(ref InputBindingCompositeContext context);

        public override void ReadValue(ref InputBindingCompositeContext context, void* buffer, int bufferSize)
        {
            int sz = UnsafeUtility.SizeOf<TValue>();
            if (buffer == null || bufferSize < sz)
                throw new ArgumentException($"Buffer too small for {typeof(TValue).Name} (need {sz}, got {bufferSize}).");
            TValue val = ReadValue(ref context);
            UnsafeUtility.MemCpy(buffer, UnsafeUtility.AddressOf(ref val), sz);
        }

        public override object ReadValueAsObject(ref InputBindingCompositeContext context)
        {
            return ReadValue(ref context);
        }
    }
}
