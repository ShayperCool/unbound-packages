// Copyright (c) Unbound Contributors. Licensed under the MIT License.

#if UNITY_IOS
using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.iOS.Xcode;
using UnityEngine;

namespace Unity.Advertisement.IosSupport.Editor
{
    internal class PostProcessBuildPlist : IPostprocessBuildWithReport
    {
        private const string SkAdNetworkItemsKey = "SKAdNetworkItems";
        private const string SkAdNetworkIdentifierKey = "SKAdNetworkIdentifier";

        public int callbackOrder => 0;

        public void OnPostprocessBuild(BuildReport report)
        {
            if (report == null || report.summary.platform != BuildTarget.iOS)
            {
                return;
            }

            try
            {
                var provider = new SkAdNetworkLocalSourceProvider();
                List<ISkAdNetworkSource> sources = provider.DiscoverSources();
                var parser = new SkAdNetworkParser();
                var discoveredIds = new HashSet<string>(StringComparer.Ordinal);

                for (int i = 0; i < sources.Count; i++)
                {
                    HashSet<string> sourceIds = parser.Parse(sources[i]);
                    foreach (string id in sourceIds)
                    {
                        if (!string.IsNullOrWhiteSpace(id))
                        {
                            discoveredIds.Add(id);
                        }
                    }
                }

                if (discoveredIds.Count == 0)
                {
                    return;
                }

                string outputPath = report.summary.outputPath;
                if (string.IsNullOrEmpty(outputPath))
                {
                    Debug.LogWarning("[com.unbound.ads.ios-support] iOS build output path is empty; skipping Info.plist SKAdNetworkItems update.");
                    return;
                }

                string plistPath = Path.Combine(outputPath, "Info.plist");
                if (!File.Exists(plistPath))
                {
                    Debug.LogWarning($"[com.unbound.ads.ios-support] Info.plist not found at '{plistPath}'; skipping SKAdNetworkItems update.");
                    return;
                }

                UpdateInfoPlist(plistPath, discoveredIds);
            }
            catch (Exception ex)
            {
                Debug.LogError($"[com.unbound.ads.ios-support] Failed to update Info.plist with SKAdNetworkItems: {ex.Message}");
            }
        }

        internal static void UpdateInfoPlist(string plistPath, HashSet<string> discoveredIds)
        {
            var plist = new PlistDocument();
            plist.ReadFromFile(plistPath);

            if (plist.root == null)
            {
                Debug.LogWarning($"[com.unbound.ads.ios-support] Info.plist root dictionary is null at '{plistPath}'.");
                return;
            }

            PlistElement existingElement = plist.root[SkAdNetworkItemsKey];
            PlistElementArray itemsArray;
            if (existingElement == null)
            {
                itemsArray = plist.root.CreateArray(SkAdNetworkItemsKey);
            }
            else if (existingElement is PlistElementArray arr)
            {
                itemsArray = arr;
            }
            else
            {
                Debug.LogWarning(
                    $"[com.unbound.ads.ios-support] '{SkAdNetworkItemsKey}' in '{plistPath}' is not an array; skipping SKAdNetworkItems update.");
                return;
            }

            var existingIds = new HashSet<string>(StringComparer.Ordinal);
            if (itemsArray.values != null)
            {
                for (int i = 0; i < itemsArray.values.Count; i++)
                {
                    if (itemsArray.values[i] is PlistElementDict entryDict &&
                        entryDict[SkAdNetworkIdentifierKey] is PlistElementString idStr &&
                        !string.IsNullOrEmpty(idStr.value))
                    {
                        existingIds.Add(idStr.value);
                    }
                }
            }

            bool modified = false;
            foreach (string id in discoveredIds)
            {
                if (string.IsNullOrWhiteSpace(id) || existingIds.Contains(id))
                {
                    continue;
                }

                PlistElementDict entryDict = itemsArray.AddDict();
                entryDict.SetString(SkAdNetworkIdentifierKey, id);
                existingIds.Add(id);
                modified = true;
            }

            if (modified || existingElement == null)
            {
                plist.WriteToFile(plistPath);
            }
        }
    }
}
#endif
