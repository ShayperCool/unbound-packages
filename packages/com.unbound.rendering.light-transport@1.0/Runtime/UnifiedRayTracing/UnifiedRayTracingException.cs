using System;

namespace UnityEngine.Rendering.UnifiedRayTracing
{
    public enum UnifiedRayTracingError
    {
        Unknown = 0,
        OutOfGraphicsBufferMemory = 1
    }

    public class UnifiedRayTracingException : Exception
    {
        public UnifiedRayTracingError errorCode { get; private set; }

        public UnifiedRayTracingException(string message, UnifiedRayTracingError errorCode)
            : base(message)
        {
            this.errorCode = errorCode;
        }
    }
}
