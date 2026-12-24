// Clean-room Unbound Input System implementation.
using System;
using Unity.Collections.LowLevel.Unsafe;

namespace UnityEngine.InputSystem
{
    public abstract unsafe partial class InputProcessor
    {
        public virtual CachingPolicy cachingPolicy => CachingPolicy.CacheResult;

        public abstract object ProcessAsObject(object value, InputControl control);
        public abstract void Process(void* buffer, int bufferSize, InputControl control);

        public enum CachingPolicy
        {
            CacheResult = 0,
            EvaluateOnEveryRead = 1,
        }
    }
}
