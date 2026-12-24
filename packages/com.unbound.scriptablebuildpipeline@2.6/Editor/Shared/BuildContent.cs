using System;
using System.Collections.Generic;
using UnityEditor.Build.Content;
using UnityEditor.Build.Pipeline.Interfaces;
using UnityEditor.Build.Pipeline.Utilities;

namespace UnityEditor.Build.Pipeline
{
    [Serializable]
    public class BuildContent : IBuildContent
    {
        public List<GUID> Assets { get; }
        public List<CustomContent> CustomAssets { get; }
        public List<GUID> Scenes { get; }

        public BuildContent()
        {
            Assets = new List<GUID>();
            Scenes = new List<GUID>();
            CustomAssets = new List<CustomContent>();
        }

        public BuildContent(IEnumerable<GUID> assets)
            : this()
        {
            if (assets == null)
                throw new ArgumentNullException(nameof(assets));

            foreach (var guid in assets)
            {
                var status = ValidationMethods.ValidAsset(guid);
                if (status == ValidationMethods.Status.Asset)
                    Assets.Add(guid);
                else if (status == ValidationMethods.Status.Scene)
                    Scenes.Add(guid);
                else
                    throw new ArgumentException($"GUID '{guid}' is not a valid project asset or scene.", nameof(assets));
            }
        }
    }

    [Serializable]
    public class BundleBuildContent : IBundleBuildContent
    {
        public List<GUID> Assets { get; }
        public List<CustomContent> CustomAssets { get; }
        public List<GUID> Scenes { get; }
        public Dictionary<string, List<GUID>> BundleLayout { get; }
        public Dictionary<GUID, string> Addresses { get; }
        public Dictionary<string, List<ResourceFile>> AdditionalFiles { get; }

        public BundleBuildContent()
        {
            Assets = new List<GUID>();
            Scenes = new List<GUID>();
            CustomAssets = new List<CustomContent>();
            BundleLayout = new Dictionary<string, List<GUID>>();
            Addresses = new Dictionary<GUID, string>();
            AdditionalFiles = new Dictionary<string, List<ResourceFile>>();
        }

        public BundleBuildContent(IEnumerable<AssetBundleBuild> bundleBuilds)
            : this()
        {
            if (bundleBuilds == null)
                throw new ArgumentNullException(nameof(bundleBuilds));

            var seenAssets = new HashSet<GUID>();
            var seenScenes = new HashSet<GUID>();

            foreach (var build in bundleBuilds)
            {
                string bundleName = string.IsNullOrEmpty(build.assetBundleVariant)
                    ? build.assetBundleName
                    : $"{build.assetBundleName}.{build.assetBundleVariant}";

                if (string.IsNullOrEmpty(bundleName))
                    continue;

                if (!BundleLayout.TryGetValue(bundleName, out var guids))
                {
                    guids = new List<GUID>();
                    BundleLayout[bundleName] = guids;
                }

                if (build.assetNames == null)
                    continue;

                for (int i = 0; i < build.assetNames.Length; i++)
                {
                    string assetPath = build.assetNames[i];
                    if (string.IsNullOrEmpty(assetPath))
                        continue;

                    string guidStr = AssetDatabase.AssetPathToGUID(assetPath);
                    var guid = new GUID(guidStr);
                    var status = ValidationMethods.ValidAsset(guid);
                    if (status == ValidationMethods.Status.Invalid)
                        throw new ArgumentException($"Asset '{assetPath}' in bundle '{bundleName}' is not a valid project asset or scene.");

                    if (status == ValidationMethods.Status.Scene)
                    {
                        if (seenScenes.Add(guid))
                            Scenes.Add(guid);
                    }
                    else
                    {
                        if (seenAssets.Add(guid))
                            Assets.Add(guid);
                    }

                    guids.Add(guid);

                    string address = (build.addressableNames != null && i < build.addressableNames.Length && !string.IsNullOrEmpty(build.addressableNames[i]))
                        ? build.addressableNames[i]
                        : assetPath;
                    Addresses[guid] = address;
                }
            }
        }
    }

    [Serializable]
    public class CustomAssets : ICustomAssets
    {
        public List<GUID> Assets { get; }

        public CustomAssets()
        {
            Assets = new List<GUID>();
        }
    }
}
