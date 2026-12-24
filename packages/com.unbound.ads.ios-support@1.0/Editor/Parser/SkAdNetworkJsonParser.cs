// Copyright (c) Unbound Contributors. Licensed under the MIT License.

using System;
using System.Collections.Generic;
using UnityEngine;

namespace Unity.Advertisement.IosSupport.Editor
{
    internal class SkAdNetworkJsonParser : ISkAdNetworkParser
    {
#pragma warning disable 0649
        [Serializable]
        public class SkAdNetworkIdArray
        {
            public List<SkAdNetworkInfo> skadnetwork_ids;
        }

        [Serializable]
        public class SkAdNetworkInfo
        {
            public string skadnetwork_id;
        }
#pragma warning restore 0649

        public string GetExtension()
        {
            return SkAdNetworkFileExtension.JSON;
        }

        public HashSet<string> ParseSource(string sourceContent)
        {
            var ids = new HashSet<string>(StringComparer.Ordinal);
            if (string.IsNullOrWhiteSpace(sourceContent))
            {
                return ids;
            }

            try
            {
                string trimmed = sourceContent.Trim().TrimStart('\uFEFF').TrimStart();
                string normalized = trimmed.Length > 0 && trimmed[0] == '['
                    ? "{\"skadnetwork_ids\":" + trimmed + "}"
                    : trimmed;

                SkAdNetworkIdArray parsed = JsonUtility.FromJson<SkAdNetworkIdArray>(normalized);
                if (parsed != null && parsed.skadnetwork_ids != null)
                {
                    List<SkAdNetworkInfo> entries = parsed.skadnetwork_ids;
                    for (int i = 0; i < entries.Count; i++)
                    {
                        SkAdNetworkInfo entry = entries[i];
                        if (entry != null && !string.IsNullOrWhiteSpace(entry.skadnetwork_id))
                        {
                            ids.Add(entry.skadnetwork_id.Trim());
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[com.unbound.ads.ios-support] Failed to parse SKAdNetworks JSON source: {ex.Message}");
                ids.Clear();
            }

            return ids;
        }
    }
}
