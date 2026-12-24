using System;
using System.Collections.Generic;

namespace UnityEditor.Build.Pipeline.Utilities
{
    internal static class ReflectionExtensions
    {
        public static bool IsAssignableTo(this Type type, Type target)
        {
            return target != null && type != null && target.IsAssignableFrom(type);
        }
    }
}
