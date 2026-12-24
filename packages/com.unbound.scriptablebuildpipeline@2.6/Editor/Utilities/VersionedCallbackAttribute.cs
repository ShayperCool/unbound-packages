using System;

namespace UnityEditor.Build.Pipeline.Utilities
{
    [AttributeUsage(AttributeTargets.Class, AllowMultiple = false, Inherited = true)]
    public class VersionedCallbackAttribute : Attribute
    {
        public readonly float version;

        public VersionedCallbackAttribute(float version)
        {
            this.version = version;
        }
    }
}
