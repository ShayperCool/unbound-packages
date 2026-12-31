#pragma warning disable 0108, 0109, 0114, 0169, 0414, 0649, 0618
using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.AddressableAssets.Settings.GroupSchemas;
using UnityEditor.Build.Content;
using UnityEngine;
using UnityEngine.AddressableAssets.ResourceLocators;
using UnityEngine.Serialization;

namespace UnityEditor.AddressableAssets.Settings
{
    [Serializable]
    public partial class AddressableAssetEntry : IReferenceEntryData, ISerializationCallbackReceiver
    {
        public bool FlaggedDuringContentUpdateRestriction;

        [NonSerialized]
        public List<AddressableAssetEntry> SubAssets;

        [SerializeField]
        [FormerlySerializedAs("m_guid")]
        internal string m_GUID;

        [SerializeField]
        [FormerlySerializedAs("m_address")]
        internal string m_Address;

        [SerializeField]
        [FormerlySerializedAs("m_readOnly")]
        internal bool m_ReadOnly;

        [SerializeField]
        [FormerlySerializedAs("m_serializedLabels")]
        internal List<string> m_SerializedLabels = new List<string>();

        [NonSerialized]
        private HashSet<string> m_Labels;

        [NonSerialized]
        private AddressableAssetGroup m_ParentGroup;

        public string guid => m_GUID;

        public string address
        {
            get => m_Address;
            set => SetAddress(value, true);
        }

        public bool ReadOnly
        {
            get => m_ReadOnly;
            set => m_ReadOnly = value;
        }

        public AddressableAssetGroup parentGroup
        {
            get => m_ParentGroup;
            set => m_ParentGroup = value;
        }

        public HashSet<string> labels
        {
            get
            {
                if (m_Labels == null)
                    SyncLabelsFromSerialized();
                return m_Labels;
            }
        }

        public string BundleFileId { get; set; }
        public bool IsFolder { get; set; }
        public bool IsSubAsset { get; set; }
        public AddressableAssetEntry ParentEntry { get; set; }

        public string AssetPath
        {
            get
            {
                if (string.IsNullOrEmpty(m_GUID))
                    return string.Empty;
                return AssetDatabase.GUIDToAssetPath(m_GUID) ?? string.Empty;
            }
        }

        public bool IsScene => AssetPath.EndsWith(".unity", StringComparison.OrdinalIgnoreCase);

        public UnityEngine.Object MainAsset
        {
            get
            {
                string path = AssetPath;
                return string.IsNullOrEmpty(path) ? null : AssetDatabase.LoadMainAssetAtPath(path);
            }
        }

        private static readonly Dictionary<string, Type> s_YamlScriptTypeCache =
            new Dictionary<string, Type>(StringComparer.OrdinalIgnoreCase);

        public Type MainAssetType
        {
            get
            {
                string path = AssetPath;
                if (string.IsNullOrEmpty(path))
                    return null;
                var t = AssetDatabase.GetMainAssetTypeAtPath(path);
                if (t != null && t != typeof(UnityEngine.Object))
                    return t;
                var yamlScriptType = TryResolveYamlMonoBehaviourMainType(path);
                if (yamlScriptType != null)
                    return yamlScriptType;
                return AssetDatabase.LoadMainAssetAtPath(path)?.GetType() ?? t;
            }
        }

        internal static Type TryResolveYamlMonoBehaviourMainType(string assetPath)
        {
            if (string.IsNullOrEmpty(assetPath))
                return null;
            if (!IsScriptableObjectYamlExtension(assetPath))
                return null;
            string diskPath = ResolveAssetDiskPath(assetPath);
            if (string.IsNullOrEmpty(diskPath) || !File.Exists(diskPath))
                return null;

            long targetFileId = ReadMetaMainObjectFileId(diskPath + ".meta");
            if (!TryPeekYamlMainScriptRef(diskPath, targetFileId, out string scriptGuid, out long scriptFileId))
                return null;
            if (string.IsNullOrEmpty(scriptGuid))
                return null;

            string cacheKey = scriptGuid + ":" + scriptFileId;
            if (s_YamlScriptTypeCache.TryGetValue(cacheKey, out var cached))
                return cached;

            string scriptPath = AssetDatabase.GUIDToAssetPath(scriptGuid);
            if (string.IsNullOrEmpty(scriptPath))
                return null;

            Type resolved = null;
            if (scriptFileId == 11500000)
            {
                var ms = AssetDatabase.LoadAssetAtPath<MonoScript>(scriptPath);
                resolved = ms != null ? ms.GetClass() : null;
            }

            if (resolved != null)
                s_YamlScriptTypeCache[cacheKey] = resolved;
            return resolved;
        }

        private static bool IsScriptableObjectYamlExtension(string assetPath)
        {
            return assetPath.EndsWith(".asset", StringComparison.OrdinalIgnoreCase)
                || assetPath.EndsWith(".playable", StringComparison.OrdinalIgnoreCase)
                || assetPath.EndsWith(".signal", StringComparison.OrdinalIgnoreCase);
        }

        private static string ResolveAssetDiskPath(string assetPath)
        {
            string normalized = assetPath.Replace('\\', '/');
            string dataPath = Application.dataPath;
            if (!string.IsNullOrEmpty(dataPath))
            {
                string projectRoot = Path.GetDirectoryName(dataPath.TrimEnd('/', '\\'));
                if (!string.IsNullOrEmpty(projectRoot))
                {
                    string candidate = Path.Combine(projectRoot, normalized);
                    if (File.Exists(candidate))
                        return candidate;
                }
            }
            try
            {
                string full = Path.GetFullPath(normalized);
                if (File.Exists(full))
                    return full;
            }
            catch
            {
            }
            return null;
        }

        private static long ReadMetaMainObjectFileId(string metaPath)
        {
            if (string.IsNullOrEmpty(metaPath) || !File.Exists(metaPath))
                return 0;
            try
            {
                using var sr = new StreamReader(metaPath);
                string line;
                while ((line = sr.ReadLine()) != null)
                {
                    int idx = line.IndexOf("mainObjectFileID:", StringComparison.Ordinal);
                    if (idx >= 0)
                    {
                        string rest = line.Substring(idx + "mainObjectFileID:".Length).Trim();
                        if (long.TryParse(rest, out long id))
                            return id;
                        break;
                    }
                }
            }
            catch
            {
            }
            return 0;
        }

        private static bool TryPeekYamlMainScriptRef(string diskPath, long targetFileId, out string scriptGuid, out long scriptFileId)
        {
            scriptGuid = null;
            scriptFileId = 0;
            try
            {
                using var fs = new FileStream(diskPath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
                byte[] head = new byte[16];
                int n = fs.Read(head, 0, head.Length);
                if (n < 4)
                    return false;
                int offset = (n >= 3 && head[0] == 0xEF && head[1] == 0xBB && head[2] == 0xBF) ? 3 : 0;
                bool looksYaml =
                    (n - offset >= 5 && head[offset] == (byte)'%' && head[offset + 1] == (byte)'Y' && head[offset + 2] == (byte)'A' && head[offset + 3] == (byte)'M' && head[offset + 4] == (byte)'L')
                    || (n - offset >= 4 && head[offset] == (byte)'-' && head[offset + 1] == (byte)'-' && head[offset + 2] == (byte)'-' && head[offset + 3] == (byte)' ');
                if (!looksYaml)
                    return false;

                fs.Position = 0;
                using var sr = new StreamReader(fs);
                bool inTargetMonoBehaviour = false;
                int docIndex = 0;

                string line;
                while ((line = sr.ReadLine()) != null)
                {
                    if (line.StartsWith("--- !u!", StringComparison.Ordinal))
                    {
                        inTargetMonoBehaviour = false;
                        int ampIdx = line.IndexOf('&');
                        if (ampIdx > 7)
                        {
                            string classStr = line.Substring(7, ampIdx - 7).Trim();
                            int endIdx = ampIdx + 1;
                            while (endIdx < line.Length && (line[endIdx] == '-' || (line[endIdx] >= '0' && line[endIdx] <= '9')))
                                endIdx++;
                            bool parsedFileId = long.TryParse(line.Substring(ampIdx + 1, endIdx - ampIdx - 1), out long docFileId);

                            if (targetFileId != 0)
                            {
                                if (parsedFileId && docFileId == targetFileId)
                                {
                                    if (classStr != "114")
                                        return false;
                                    inTargetMonoBehaviour = true;
                                }
                            }
                            else if (classStr == "114" && (docIndex == 0 || (parsedFileId && docFileId == 11400000)))
                            {
                                inTargetMonoBehaviour = true;
                            }
                        }
                        docIndex++;
                        continue;
                    }

                    if (!inTargetMonoBehaviour)
                        continue;

                    int scriptIdx = line.IndexOf("m_Script:", StringComparison.Ordinal);
                    if (scriptIdx >= 0)
                    {
                        if (TryParseScriptRefLine(line, out string g, out long fid))
                        {
                            scriptGuid = g;
                            scriptFileId = fid;
                            return true;
                        }
                        return false;
                    }
                }
            }
            catch
            {
            }
            return false;
        }

        private static bool TryParseScriptRefLine(string line, out string guid, out long fileId)
        {
            guid = null;
            fileId = 0;
            int gIdx = line.IndexOf("guid:", StringComparison.Ordinal);
            if (gIdx < 0)
                return false;
            int gStart = gIdx + 5;
            while (gStart < line.Length && line[gStart] == ' ')
                gStart++;
            int gEnd = gStart;
            while (gEnd < line.Length && line[gEnd] != ',' && line[gEnd] != '}' && line[gEnd] != ' ')
                gEnd++;
            if (gEnd - gStart < 16)
                return false;
            guid = line.Substring(gStart, gEnd - gStart);

            int fIdx = line.IndexOf("fileID:", StringComparison.Ordinal);
            if (fIdx >= 0)
            {
                int fStart = fIdx + 7;
                while (fStart < line.Length && line[fStart] == ' ')
                    fStart++;
                int fEnd = fStart;
                while (fEnd < line.Length && (line[fEnd] == '-' || (line[fEnd] >= '0' && line[fEnd] <= '9')))
                    fEnd++;
                long.TryParse(line.Substring(fStart, fEnd - fStart), out fileId);
            }
            return true;
        }

        public UnityEngine.Object TargetAsset => MainAsset;

        internal AddressableAssetEntry() { }

        internal AddressableAssetEntry(string guid, string address, AddressableAssetGroup parent, bool readOnly)
        {
            m_GUID = guid;
            m_Address = address;
            m_ParentGroup = parent;
            m_ReadOnly = readOnly;
            m_SerializedLabels = new List<string>();
            m_Labels = new HashSet<string>();
        }

        internal void EnsureLabelsSynced()
        {
            if (m_Labels == null || (m_Labels.Count == 0 && m_SerializedLabels != null && m_SerializedLabels.Count > 0))
                SyncLabelsFromSerialized();
        }

        private void SyncLabelsFromSerialized()
        {
            m_Labels = new HashSet<string>();
            if (m_SerializedLabels != null)
            {
                for (int i = 0; i < m_SerializedLabels.Count; i++)
                {
                    if (!string.IsNullOrEmpty(m_SerializedLabels[i]))
                        m_Labels.Add(m_SerializedLabels[i]);
                }
            }
        }

        public void OnBeforeSerialize()
        {
            if (m_Labels != null)
            {
                if (m_SerializedLabels == null)
                    m_SerializedLabels = new List<string>(m_Labels.Count);
                else
                    m_SerializedLabels.Clear();
                foreach (var l in m_Labels)
                    m_SerializedLabels.Add(l);
            }
        }

        public void OnAfterDeserialize()
        {
            SyncLabelsFromSerialized();
        }

        public void SetAddress(string addr, bool postEvent = true)
        {
            m_Address = addr;
            if (m_ParentGroup != null)
                m_ParentGroup.SetDirty(AddressableAssetSettings.ModificationEvent.EntryModified, this, postEvent, false);
        }

        public bool SetLabel(string label, bool enable, bool force = false, bool postEvent = true)
        {
            if (string.IsNullOrEmpty(label))
                return false;
            var set = labels;
            bool changed = enable ? set.Add(label) : set.Remove(label);
            if (changed)
            {
                OnBeforeSerialize();
                if (m_ParentGroup != null)
                {
                    if (enable && force && m_ParentGroup.Settings != null)
                        m_ParentGroup.Settings.AddLabel(label, postEvent);
                    m_ParentGroup.SetDirty(AddressableAssetSettings.ModificationEvent.EntryModified, this, postEvent, false);
                }
            }
            return changed;
        }

        public List<object> CreateKeyList()
        {
            var keys = new List<object>();
            if (!string.IsNullOrEmpty(m_Address))
                keys.Add(m_Address);
            if (!string.IsNullOrEmpty(m_GUID) && !string.Equals(m_GUID, m_Address, StringComparison.Ordinal))
                keys.Add(m_GUID);
            foreach (var l in labels)
                keys.Add(l);
            return keys;
        }

        public void CreateCatalogEntries(List<ContentCatalogDataEntry> entries, bool isBundled, string providerType, IEnumerable<object> dependencies, object extraData, Dictionary<GUID, AssetLoadInfo> depInfo, HashSet<Type> providerTypes, bool includeAddress, bool includeGUID, bool includeLabels, HashSet<string> assetsInBundle)
        {
            if (entries == null)
                return;
            var keys = new List<object>();
            if (includeAddress && !string.IsNullOrEmpty(m_Address))
                keys.Add(m_Address);
            if (includeGUID && !string.IsNullOrEmpty(m_GUID) && !keys.Contains(m_GUID))
                keys.Add(m_GUID);
            if (includeLabels)
            {
                foreach (var l in labels)
                {
                    if (!string.IsNullOrEmpty(l) && !keys.Contains(l))
                        keys.Add(l);
                }
            }

            string assetPath = AssetPath;
            string loadPath = GetAssetLoadPath(isBundled, assetsInBundle);
            bool isScene = IsScene;
            Type mainType = isScene
                ? typeof(UnityEngine.ResourceManagement.ResourceProviders.SceneInstance)
                : (MainAssetType ?? typeof(UnityEngine.Object));
            string actualProvider = isScene
                ? typeof(UnityEngine.ResourceManagement.ResourceProviders.SceneProvider).FullName
                : providerType;

            entries.Add(new ContentCatalogDataEntry(mainType, loadPath, actualProvider, keys, dependencies, extraData));

            // Emit Sprite / Sprite[] sub-asset entries for Sprite-imported textures so
            // LoadAssetAsync<Sprite> and LoadAssetAsync<Sprite[]> match in catalog lookups.
            // For SpriteAtlas assets, only emit Sprite[] on the bare key (matching Unity's
            // catalog): individual sub-sprites are resolved via `key[subName]` synthesis in
            // ResourceLocationMap, so bare-key Locate(atlasGuid, typeof(Sprite)) returns false.
            if (!isScene && mainType == typeof(Texture2D) && !string.IsNullOrEmpty(assetPath))
            {
                if (AssetImporter.GetAtPath(assetPath) is TextureImporter ti && ti.textureType == TextureImporterType.Sprite)
                {
                    entries.Add(new ContentCatalogDataEntry(typeof(Sprite), loadPath, actualProvider, keys, dependencies, extraData));
                    entries.Add(new ContentCatalogDataEntry(typeof(Sprite[]), loadPath, actualProvider, keys, dependencies, extraData));
                }
            }
            else if (!isScene && mainType == typeof(UnityEngine.U2D.SpriteAtlas))
            {
                entries.Add(new ContentCatalogDataEntry(typeof(Sprite[]), loadPath, actualProvider, keys, dependencies, extraData));
            }
        }

        public void CreateCatalogEntries(List<ContentCatalogDataEntry> entries, bool isBundled, string providerType, IEnumerable<object> dependencies, object extraData, HashSet<Type> providerTypes)
        {
            CreateCatalogEntries(entries, isBundled, providerType, dependencies, extraData, null, providerTypes, true, true, true, null);
        }

        public void GatherAllAssets(List<AddressableAssetEntry> assets, bool includeSelf, bool recurseAll, bool includeSubObjects, Func<AddressableAssetEntry, bool> entryFilter = null)
        {
            GatherAllAssets(assets, includeSelf, recurseAll, includeSubObjects, entryFilter, null);
        }

        internal void GatherAllAssets(
            List<AddressableAssetEntry> assets,
            bool includeSelf,
            bool recurseAll,
            bool includeSubObjects,
            Func<AddressableAssetEntry, bool> entryFilter,
            Dictionary<string, AddressableAssetGroup> explicitEntryOwners)
        {
            if (assets == null)
                return;

            string path = AssetPath;
            bool isFolder = !string.IsNullOrEmpty(path) && AssetDatabase.IsValidFolder(path);
            IsFolder = isFolder;

            if (isFolder)
            {
                if (includeSelf && (entryFilter == null || entryFilter(this)))
                    assets.Add(this);
                if (recurseAll)
                {
                    string[] childGuids = AssetDatabase.FindAssets(string.Empty, new[] { path });
                    if (childGuids != null)
                    {
                        string normalizedPath = path.Replace('\\', '/').TrimEnd('/');
                        string folderPrefix = normalizedPath + "/";
                        string addrPrefix = string.IsNullOrEmpty(m_Address) ? normalizedPath : m_Address.TrimEnd('/');
                        explicitEntryOwners = explicitEntryOwners ?? BuildExplicitEntryOwnerMap(m_ParentGroup?.Settings);
                        var dirOwnedByCloserFolder = explicitEntryOwners != null
                            ? new Dictionary<string, bool>(StringComparer.Ordinal)
                            : null;
                        var walkedDirs = explicitEntryOwners != null ? new List<string>(8) : null;
                        var seen = new HashSet<string>(StringComparer.Ordinal);
                        for (int i = 0; i < childGuids.Length; i++)
                        {
                            string cGuid = childGuids[i];
                            if (string.IsNullOrEmpty(cGuid) || !seen.Add(cGuid))
                                continue;
                            string cPath = AssetDatabase.GUIDToAssetPath(cGuid);
                            if (string.IsNullOrEmpty(cPath) || AssetDatabase.IsValidFolder(cPath))
                                continue;
                            string normalizedChildPath = cPath.Replace('\\', '/');
                            if (explicitEntryOwners != null)
                            {
                                // An asset explicitly registered in another Addressables group is owned by
                                // that group rather than duplicated into this folder's group/bundle.
                                // Same-group overlaps stay eligible so PrepGroupBundlePacking can merge labels.
                                if (explicitEntryOwners.TryGetValue(cGuid, out var existingGroup) && existingGroup != m_ParentGroup)
                                    continue;
                                if (IsOwnedByCloserExplicitFolder(normalizedChildPath, normalizedPath, folderPrefix, explicitEntryOwners, m_ParentGroup, dirOwnedByCloserFolder, walkedDirs))
                                    continue;
                            }
                            string rel = normalizedChildPath.StartsWith(folderPrefix, StringComparison.Ordinal)
                                ? normalizedChildPath.Substring(folderPrefix.Length)
                                : normalizedChildPath;
                            var subEntry = new AddressableAssetEntry(cGuid, addrPrefix + "/" + rel, m_ParentGroup, true)
                            {
                                ParentEntry = this,
                                IsSubAsset = true
                            };
                            foreach (var l in labels)
                                subEntry.labels.Add(l);
                            if (entryFilter == null || entryFilter(subEntry))
                                assets.Add(subEntry);
                        }
                    }
                }
                return;
            }

            if (includeSelf && (entryFilter == null || entryFilter(this)))
                assets.Add(this);
            if (includeSubObjects && SubAssets != null)
            {
                for (int i = 0; i < SubAssets.Count; i++)
                {
                    if (SubAssets[i] != null && (entryFilter == null || entryFilter(SubAssets[i])))
                        assets.Add(SubAssets[i]);
                }
            }
        }

        internal static Dictionary<string, AddressableAssetGroup> BuildExplicitEntryOwnerMap(AddressableAssetSettings settings)
        {
            if (settings?.groups == null)
                return null;
            var map = new Dictionary<string, AddressableAssetGroup>(StringComparer.Ordinal);
            var groups = settings.groups;
            for (int g = 0; g < groups.Count; g++)
            {
                var group = groups[g];
                if (group == null)
                    continue;
                foreach (var entry in group.entries)
                {
                    if (entry != null && !string.IsNullOrEmpty(entry.guid) && !map.ContainsKey(entry.guid))
                        map[entry.guid] = group;
                }
            }
            return map;
        }

        private static bool IsOwnedByCloserExplicitFolder(
            string normalizedChildPath,
            string rootFolderPath,
            string rootFolderPrefix,
            Dictionary<string, AddressableAssetGroup> explicitEntryOwners,
            AddressableAssetGroup ownerGroup,
            Dictionary<string, bool> cache,
            List<string> walkedDirs)
        {
            int slash = normalizedChildPath.LastIndexOf('/');
            if (slash <= rootFolderPath.Length)
                return false;

            string dir = normalizedChildPath.Substring(0, slash);
            if (cache.TryGetValue(dir, out bool cached))
                return cached;

            walkedDirs.Clear();
            bool owned = false;
            string cur = dir;
            while (cur.Length > rootFolderPath.Length && cur.StartsWith(rootFolderPrefix, StringComparison.Ordinal))
            {
                if (cache.TryGetValue(cur, out bool curOwned))
                {
                    owned = curOwned;
                    break;
                }
                walkedDirs.Add(cur);
                string dirGuid = AssetDatabase.AssetPathToGUID(cur);
                if (!string.IsNullOrEmpty(dirGuid)
                    && explicitEntryOwners.TryGetValue(dirGuid, out var closerGroup)
                    && closerGroup != ownerGroup)
                {
                    owned = true;
                    break;
                }
                int nextSlash = cur.LastIndexOf('/');
                if (nextSlash <= rootFolderPath.Length)
                    break;
                cur = cur.Substring(0, nextSlash);
            }

            for (int i = 0; i < walkedDirs.Count; i++)
                cache[walkedDirs[i]] = owned;
            return owned;
        }

        public string GetAssetLoadPath(bool isBundled)
        {
            return GetAssetLoadPath(isBundled, null);
        }

        public string GetAssetLoadPath(bool isBundled, HashSet<string> otherLoadPaths)
        {
            if (isBundled && m_ParentGroup != null)
            {
                var schema = m_ParentGroup.GetSchema<BundledAssetGroupSchema>();
                if (schema != null)
                    return schema.GetAssetLoadPath(this, otherLoadPaths);
                if (m_ParentGroup.Settings != null)
                    return BundledAssetGroupSchema.GetAssetLoadPath(m_ParentGroup.Settings.InternalIdNamingMode, this, otherLoadPaths);
            }

            string path = AssetPath;
            string result = !string.IsNullOrEmpty(path) ? path : (m_Address ?? m_GUID ?? string.Empty);
            otherLoadPaths?.Add(result);
            return result;
        }

        public override string ToString()
        {
            return $"{m_Address} ({m_GUID})";
        }
    }
}
