using System;
using UnityEditor.Build.Content;

internal static class BuildCacheUtility
{
    public static bool IsValidCachePath(string path) => !string.IsNullOrEmpty(path);
}

namespace UnityEditor.Build.Pipeline.Utilities
{
    [Serializable]
    internal class ObjectTypes
    {
        public ObjectIdentifier ObjectID;
        public Type[] Types;
    }
}
