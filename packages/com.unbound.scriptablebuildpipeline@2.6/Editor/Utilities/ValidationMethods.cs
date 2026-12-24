using System;
using System.IO;

namespace UnityEditor.Build.Pipeline.Utilities
{
    internal static class ValidationMethods
    {
        public enum Status
        {
            Invalid = 0,
            Asset = 1,
            Scene = 2
        }

        public static Status ValidAsset(GUID asset)
        {
            if (asset.Empty())
                return Status.Invalid;

            string path = AssetDatabase.GUIDToAssetPath(asset.ToString());
            if (string.IsNullOrEmpty(path))
                return Status.Invalid;

            if (path.EndsWith(".unity", StringComparison.OrdinalIgnoreCase))
                return Status.Scene;

            if (AssetDatabase.IsValidFolder(path))
                return Status.Invalid;

            return Status.Asset;
        }
    }
}
