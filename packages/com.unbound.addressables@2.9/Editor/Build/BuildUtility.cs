#pragma warning disable 0108, 0109, 0114, 0169, 0414, 0649, 0618
using System;
using System.IO;
using System.Reflection;
using UnityEditor.AddressableAssets.Settings.GroupSchemas;
using UnityEditor.Build.Pipeline.Utilities;

namespace UnityEditor.AddressableAssets.Build
{
    public partial class BuildUtility
    {
        public BuildUtility()
        {
        }

        public static bool CheckModifiedScenesAndAskToSave()
        {
            return true;
        }

        public static string GetNameWithHashNaming(BundledAssetGroupSchema.BundleNamingStyle schemaBundleNaming, string hash, string sourceBundleName)
        {
            if (string.IsNullOrEmpty(sourceBundleName))
                return string.IsNullOrEmpty(hash) ? string.Empty : hash + ".bundle";

            string dir = Path.GetDirectoryName(sourceBundleName);
            string ext = Path.GetExtension(sourceBundleName);
            if (string.IsNullOrEmpty(ext))
                ext = ".bundle";
            string stem = Path.GetFileNameWithoutExtension(sourceBundleName);
            string leaf;

            switch (schemaBundleNaming)
            {
                case BundledAssetGroupSchema.BundleNamingStyle.NoHash:
                    leaf = stem + ext;
                    break;
                case BundledAssetGroupSchema.BundleNamingStyle.OnlyHash:
                    leaf = (string.IsNullOrEmpty(hash) ? stem : hash) + ext;
                    break;
                case BundledAssetGroupSchema.BundleNamingStyle.FileNameHash:
                    leaf = HashingMethods.Calculate(stem).ToString() + ext;
                    break;
                case BundledAssetGroupSchema.BundleNamingStyle.AppendHash:
                default:
                    leaf = string.IsNullOrEmpty(hash) ? (stem + ext) : (stem + "_" + hash + ext);
                    break;
            }

            if (string.IsNullOrEmpty(dir))
                return leaf;
            return Path.Combine(dir, leaf).Replace('\\', '/');
        }

        public static bool IsEditorAssembly(Assembly assembly)
        {
            if (assembly == null)
                return false;
            string asmName = assembly.GetName().Name ?? string.Empty;
            if (asmName.Equals("UnityEditor", StringComparison.OrdinalIgnoreCase)
                || asmName.StartsWith("UnityEditor.", StringComparison.OrdinalIgnoreCase)
                || asmName.EndsWith(".Editor", StringComparison.OrdinalIgnoreCase)
                || asmName.Equals("Assembly-CSharp-Editor", StringComparison.OrdinalIgnoreCase)
                || asmName.Equals("Assembly-CSharp-Editor-firstpass", StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }

            try
            {
                var refs = assembly.GetReferencedAssemblies();
                for (int i = 0; i < refs.Length; i++)
                {
                    if (string.Equals(refs[i].Name, "UnityEditor", StringComparison.OrdinalIgnoreCase))
                        return true;
                }
            }
            catch (NotSupportedException)
            {
                // Dynamic assemblies may not support GetReferencedAssemblies.
            }
            catch (Exception ex)
            {
                UnityEngine.Debug.LogWarning($"BuildUtility.IsEditorAssembly: failed to inspect references of '{asmName}': {ex.Message}");
            }
            return false;
        }
    }
}
