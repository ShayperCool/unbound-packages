using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace UnityEngine.Build.Pipeline
{
    [Serializable]
    public class CompatibilityAssetBundleManifest : ScriptableObject, ISerializationCallbackReceiver
    {
        private readonly struct CachedBundleEntry
        {
            public readonly Hash128 Hash;
            public readonly uint Crc;
            public readonly string[] Dependencies;

            public CachedBundleEntry(BundleDetails details)
            {
                Hash = details.Hash;
                Crc = details.Crc;
                Dependencies = details.Dependencies;
            }
        }

        private Dictionary<string, BundleDetails> m_Details;
        private Dictionary<string, CachedBundleEntry> m_FastLookup;

        [SerializeField]
        private List<string> m_Keys;

        [SerializeField]
        private List<BundleDetails> m_Values;

        public void SetResults(Dictionary<string, BundleDetails> results)
        {
            if (results == null)
            {
                m_Details = null;
                m_FastLookup = null;
                return;
            }

            m_Details = new Dictionary<string, BundleDetails>(results);
            RebuildFastLookup();
        }

        public string[] GetAllAssetBundles()
        {
            if (m_Details == null)
                throw new NullReferenceException("CompatibilityAssetBundleManifest has not been initialized.");

            int count = m_Details.Count;
            if (count == 0)
                return Array.Empty<string>();

            var result = new string[count];
            int idx = 0;
            foreach (var key in m_Details.Keys)
                result[idx++] = key;
            return result;
        }

        public string[] GetAllAssetBundlesWithVariant()
        {
            return Array.Empty<string>();
        }

        public Hash128 GetAssetBundleHash(string assetBundleName)
        {
            if (m_FastLookup == null)
                throw new NullReferenceException("CompatibilityAssetBundleManifest has not been initialized.");

            if (assetBundleName != null && m_FastLookup.TryGetValue(assetBundleName, out var entry))
                return entry.Hash;
            return default;
        }

        public uint GetAssetBundleCrc(string assetBundleName)
        {
            if (m_FastLookup == null)
                throw new NullReferenceException("CompatibilityAssetBundleManifest has not been initialized.");

            if (assetBundleName != null && m_FastLookup.TryGetValue(assetBundleName, out var entry))
                return entry.Crc;
            return 0u;
        }

        public string[] GetDirectDependencies(string assetBundleName)
        {
            if (m_FastLookup == null)
                throw new NullReferenceException("CompatibilityAssetBundleManifest has not been initialized.");

            if (assetBundleName == null || !m_FastLookup.TryGetValue(assetBundleName, out var entry))
                return Array.Empty<string>();

            var deps = entry.Dependencies;
            if (deps == null || deps.Length == 0)
                return Array.Empty<string>();

            var copy = new string[deps.Length];
            Array.Copy(deps, copy, deps.Length);
            return copy;
        }

        public string[] GetAllDependencies(string assetBundleName)
        {
            return GetDirectDependencies(assetBundleName);
        }

        public void OnBeforeSerialize()
        {
            if (m_Details == null)
            {
                m_Keys = null;
                m_Values = null;
                return;
            }

            int count = m_Details.Count;
            if (m_Keys == null)
                m_Keys = new List<string>(count);
            else
                m_Keys.Clear();

            if (m_Values == null)
                m_Values = new List<BundleDetails>(count);
            else
                m_Values.Clear();

            foreach (var kvp in m_Details)
            {
                m_Keys.Add(kvp.Key);
                m_Values.Add(kvp.Value);
            }
        }

        public void OnAfterDeserialize()
        {
            if (m_Keys == null || m_Values == null)
            {
                m_Details = null;
                m_FastLookup = null;
                return;
            }

            int count = Math.Min(m_Keys.Count, m_Values.Count);
            m_Details = new Dictionary<string, BundleDetails>(count);
            m_FastLookup = new Dictionary<string, CachedBundleEntry>(count);
            for (int i = 0; i < count; i++)
            {
                string key = m_Keys[i];
                if (key == null)
                    continue;
                BundleDetails val = m_Values[i];
                m_Details[key] = val;
                m_FastLookup[key] = new CachedBundleEntry(val);
            }
        }

        public override string ToString()
        {
            var sb = new StringBuilder();
            sb.Append("ManifestFileVersion: 1\n");
            sb.Append("CompatibilityAssetBundleManifest:\n");
            if (m_Details == null || m_Details.Count == 0)
            {
                sb.Append("  AssetBundleInfos: {}\n");
                return sb.ToString();
            }

            sb.Append("  AssetBundleInfos:\n");
            int index = 0;
            foreach (var kvp in m_Details)
            {
                sb.Append("    Info_").Append(index.ToString(CultureInfo.InvariantCulture)).Append(":\n");
                sb.Append("      Name: ").Append(kvp.Key).Append('\n');
                sb.Append("      Hash: ").Append(kvp.Value.Hash.ToString()).Append('\n');
                sb.Append("      CRC: ").Append(kvp.Value.Crc.ToString(CultureInfo.InvariantCulture)).Append('\n');
                var deps = kvp.Value.Dependencies;
                if (deps == null || deps.Length == 0)
                {
                    sb.Append("      Dependencies: {}\n");
                }
                else
                {
                    sb.Append("      Dependencies:\n");
                    for (int d = 0; d < deps.Length; d++)
                    {
                        sb.Append("        Dependency_").Append(d.ToString(CultureInfo.InvariantCulture)).Append(": ").Append(deps[d]).Append('\n');
                    }
                }
                index++;
            }
            return sb.ToString();
        }

        private void RebuildFastLookup()
        {
            m_FastLookup = new Dictionary<string, CachedBundleEntry>(m_Details.Count);
            foreach (var kvp in m_Details)
                m_FastLookup[kvp.Key] = new CachedBundleEntry(kvp.Value);
        }
    }
}
