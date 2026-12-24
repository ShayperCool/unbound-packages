// MIT License - Copyright (c) 2026 Unbound Contributors
using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Cinemachine.Editor
{
    public class ScriptableObjectUtility : ScriptableObject
    {
        public static string kPackageRoot = "Packages/com.unbound.cinemachine";

        public static string CinemachineInstallPath
        {
            get
            {
                string rel = CinemachineRealativeInstallPath;
                return Path.GetFullPath(rel);
            }
        }

        public static string CinemachineRealativeInstallPath
        {
            get
            {
                if (Directory.Exists(kPackageRoot))
                    return kPackageRoot;
                return "Packages/com.unity.cinemachine";
            }
        }

        public static void Create<T>(bool prependFolderName = false, bool trimName = true) where T : ScriptableObject
        {
            string className = typeof(T).Name;
            if (className.Length == 0)
                return;

            string path = "Assets";
            UnityEngine.Object active = Selection.activeObject;
            if (active != null)
            {
                string assetPath = AssetDatabase.GetAssetPath(active);
                if (!string.IsNullOrEmpty(assetPath))
                    path = Directory.Exists(assetPath) ? assetPath : Path.GetDirectoryName(assetPath);
            }

            string assetName = className;
            if (trimName)
            {
                string[] standardNames = { "Asset", "Attributes", "Container" };
                for (int i = 0; i < standardNames.Length; ++i)
                    assetName = assetName.Replace(standardNames[i], "");
            }

            if (prependFolderName && !string.IsNullOrEmpty(path))
            {
                string folder = Path.GetFileName(path.TrimEnd('/', '\\'));
                if (!string.IsNullOrEmpty(folder))
                    assetName = folder + "_" + assetName;
            }

            string fullPath = AssetDatabase.GenerateUniqueAssetPath(Path.Combine(path, assetName + ".asset"));
            CreateAt<T>(fullPath);
        }

        public static T CreateAt<T>(string assetPath) where T : ScriptableObject
        {
            return CreateAt(typeof(T), assetPath) as T;
        }

        public static ScriptableObject CreateAt(Type assetType, string assetPath)
        {
            ScriptableObject asset = CreateInstance(assetType);
            if (asset == null)
                return null;
            AssetDatabase.CreateAsset(asset, assetPath);
            AssetDatabase.SaveAssets();
            Selection.activeObject = asset;
            return asset;
        }
    }
}
