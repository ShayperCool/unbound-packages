// Clean-room Editor utilities (VolumeProfileFactory).
using System;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace UnityEditor.Rendering
{
    public static partial class VolumeProfileFactory
    {
        public static VolumeProfile CreateVolumeProfileAtPath(string path) => CreateVolumeProfileAtPath(path, null);

        public static VolumeProfile CreateVolumeProfileAtPath(string path, VolumeProfile dataSource)
        {
            var profile = dataSource != null
                ? UnityEngine.Object.Instantiate(dataSource)
                : ScriptableObject.CreateInstance<VolumeProfile>();
            if (!string.IsNullOrEmpty(path))
            {
                AssetDatabase.CreateAsset(profile, path);
                AssetDatabase.SaveAssets();
            }
            return profile;
        }

        public static VolumeProfile CreateVolumeProfile(Scene scene, string targetName)
        {
            string basePath = string.IsNullOrEmpty(targetName) ? "Assets/New Volume Profile.asset" : $"Assets/{targetName} Profile.asset";
            string uniquePath = AssetDatabase.GenerateUniqueAssetPath(basePath);
            return CreateVolumeProfileAtPath(uniquePath);
        }

        public static T CreateVolumeComponent<T>(VolumeProfile profile, bool overrides = false, bool saveAsset = true) where T : VolumeComponent
        {
            if (profile == null)
                throw new ArgumentNullException(nameof(profile));
            var comp = profile.Add<T>(overrides);
            if (!string.IsNullOrEmpty(AssetDatabase.GetAssetPath(profile)))
                AssetDatabase.AddObjectToAsset(comp, profile);
            if (saveAsset)
                AssetDatabase.SaveAssets();
            return comp;
        }

        public static void CreateVolumeProfileWithCallback(string fullPath, Action<VolumeProfile> callback)
        {
            var profile = CreateVolumeProfileAtPath(fullPath);
            callback?.Invoke(profile);
        }
    }
}
