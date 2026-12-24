using System;

namespace UnityEditor.ShaderGraph
{
    internal static class EnumInfo<T> where T : struct, Enum
    {
        public static readonly T[] values = (T[])Enum.GetValues(typeof(T));
        public static readonly string[] names = Enum.GetNames(typeof(T));
    }
}
