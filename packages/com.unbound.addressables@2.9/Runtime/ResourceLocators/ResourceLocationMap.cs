using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;
using UnityEngine.ResourceManagement.ResourceLocations;
using UnityEngine.ResourceManagement.Util;
using UnityEngine.Serialization;

namespace UnityEngine.AddressableAssets.ResourceLocators
{
    public interface IResourceLocator
    {
        string LocatorId { get; }
        IEnumerable<object> Keys { get; }
        IEnumerable<IResourceLocation> AllLocations { get; }
        bool Locate(object key, Type type, out IList<IResourceLocation> locations);
    }

    [Serializable]
    public class ResourceLocationData
    {
        [FormerlySerializedAs("m_keys")]
        [SerializeField]
        private string[] m_Keys;

        [FormerlySerializedAs("m_internalId")]
        [SerializeField]
        private string m_InternalId;

        [FormerlySerializedAs("m_provider")]
        [SerializeField]
        private string m_Provider;

        [FormerlySerializedAs("m_dependencies")]
        [SerializeField]
        private string[] m_Dependencies;

        [SerializeField]
        private SerializedType m_ResourceType;

        [SerializeField]
        private byte[] SerializedData;

        [NonSerialized]
        private object m_Data;

        public string[] Keys => m_Keys;
        public string InternalId => m_InternalId;
        public string Provider => m_Provider;
        public string[] Dependencies => m_Dependencies;
        public Type ResourceType => m_ResourceType.Value;

        public object Data
        {
            get => m_Data;
            set => m_Data = value;
        }

        public ResourceLocationData(string[] keys, string id, Type provider, Type t, string[] dependencies = null)
        {
            m_Keys = keys;
            m_InternalId = id;
            m_Provider = provider != null ? provider.FullName : string.Empty;
            m_Dependencies = dependencies ?? Array.Empty<string>();
            m_ResourceType = new SerializedType { Value = t };
        }
    }

    public class ResourceLocationMap : IResourceLocator
    {
        private readonly Dictionary<object, IList<IResourceLocation>> m_Locations;

        public string LocatorId { get; private set; }
        public Dictionary<object, IList<IResourceLocation>> Locations => m_Locations;
        public IEnumerable<object> Keys => m_Locations.Keys;

        public IEnumerable<IResourceLocation> AllLocations
        {
            get
            {
                var seen = new HashSet<IResourceLocation>(new ResourceLocationComparer());
                foreach (var kv in m_Locations)
                {
                    var list = kv.Value;
                    if (list == null)
                        continue;
                    for (int i = 0; i < list.Count; i++)
                    {
                        var loc = list[i];
                        if (loc != null && seen.Add(loc))
                            yield return loc;
                    }
                }
            }
        }

        public ResourceLocationMap(string id, int capacity = 0)
        {
            LocatorId = id;
            m_Locations = capacity > 0
                ? new Dictionary<object, IList<IResourceLocation>>(capacity)
                : new Dictionary<object, IList<IResourceLocation>>();
        }

        public ResourceLocationMap(string id, IList<ResourceLocationData> locations)
            : this(id, locations != null ? locations.Count * 2 : 0)
        {
            if (locations == null)
                return;

            var byKey = new Dictionary<string, ResourceLocationBase>(locations.Count);
            var created = new List<(ResourceLocationData data, ResourceLocationBase loc)>(locations.Count);

            for (int i = 0; i < locations.Count; i++)
            {
                var ld = locations[i];
                if (ld == null || ld.Keys == null || ld.Keys.Length == 0)
                    continue;
                var loc = new ResourceLocationBase(ld.Keys[0], ld.InternalId, ld.Provider, ld.ResourceType);
                loc.Data = ld.Data;
                created.Add((ld, loc));
                for (int k = 0; k < ld.Keys.Length; k++)
                {
                    if (!string.IsNullOrEmpty(ld.Keys[k]) && !byKey.ContainsKey(ld.Keys[k]))
                        byKey[ld.Keys[k]] = loc;
                }
            }

            for (int i = 0; i < created.Count; i++)
            {
                var (ld, loc) = created[i];
                if (ld.Dependencies != null && ld.Dependencies.Length > 0)
                {
                    for (int d = 0; d < ld.Dependencies.Length; d++)
                    {
                        if (ld.Dependencies[d] != null && byKey.TryGetValue(ld.Dependencies[d], out var depLoc))
                            loc.Dependencies.Add(depLoc);
                    }
                    loc.ComputeDependencyHash();
                }

                for (int k = 0; k < ld.Keys.Length; k++)
                {
                    if (!string.IsNullOrEmpty(ld.Keys[k]))
                        Add(ld.Keys[k], loc);
                }
            }
        }

        public bool Locate(object key, Type type, out IList<IResourceLocation> locations)
        {
            if (key == null)
            {
                locations = null;
                return false;
            }

            if (key is IKeyEvaluator evaluator)
            {
                key = evaluator.RuntimeKey;
                if (key == null)
                {
                    locations = null;
                    return false;
                }
            }

            if (!m_Locations.TryGetValue(key, out var rawLocations) || rawLocations == null || rawLocations.Count == 0)
            {
                if (key is string strKey && strKey.IndexOf('[') > 0
                    && ResourceManagerConfig.ExtractKeyAndSubKey(strKey, out var mainKey, out var subKey)
                    && m_Locations.TryGetValue(mainKey, out var mainLocations)
                    && mainLocations != null && mainLocations.Count > 0)
                {
                    var subLocs = new List<IResourceLocation>(mainLocations.Count);
                    for (int i = 0; i < mainLocations.Count; i++)
                    {
                        var baseLoc = mainLocations[i];
                        if (baseLoc == null)
                            continue;
                        var subType = type ?? baseLoc.ResourceType;
                        IResourceLocation[] deps = null;
                        if (baseLoc.HasDependencies && baseLoc.Dependencies != null && baseLoc.Dependencies.Count > 0)
                        {
                            deps = new IResourceLocation[baseLoc.Dependencies.Count];
                            for (int d = 0; d < baseLoc.Dependencies.Count; d++)
                                deps[d] = baseLoc.Dependencies[d];
                        }
                        var subLoc = new ResourceLocationBase(strKey, $"{baseLoc.InternalId}[{subKey}]", baseLoc.ProviderId, subType, deps);
                        subLoc.Data = baseLoc.Data;
                        subLocs.Add(subLoc);
                    }
                    if (subLocs.Count > 0)
                    {
                        locations = subLocs;
                        return true;
                    }
                }
                locations = null;
                return false;
            }

            if (type == null || type == typeof(object))
            {
                locations = rawLocations;
                return true;
            }

            int count = rawLocations.Count;
            int matchCount = 0;
            for (int i = 0; i < count; i++)
            {
                var loc = rawLocations[i];
                if (loc != null && loc.ResourceType != null && type.IsAssignableFrom(loc.ResourceType))
                    matchCount++;
            }

            if (matchCount == 0)
            {
                locations = null;
                return false;
            }

            if (matchCount == count)
            {
                locations = rawLocations;
                return true;
            }

            var filtered = new List<IResourceLocation>(matchCount);
            for (int i = 0; i < count; i++)
            {
                var loc = rawLocations[i];
                if (loc != null && loc.ResourceType != null && type.IsAssignableFrom(loc.ResourceType))
                    filtered.Add(loc);
            }
            locations = filtered;
            return true;
        }

        public void Add(object key, IResourceLocation location)
        {
            if (key == null || location == null)
                return;
            if (!m_Locations.TryGetValue(key, out var list))
            {
                list = new List<IResourceLocation>(1);
                m_Locations.Add(key, list);
            }
            list.Add(location);
        }

        public void Add(object key, IList<IResourceLocation> locations)
        {
            if (key == null || locations == null)
                return;
            m_Locations[key] = locations;
        }
    }

    public class ContentCatalogDataEntry
    {
        public string InternalId { get; set; }
        public string Provider { get; private set; }
        public List<object> Keys { get; private set; }
        public List<object> Dependencies { get; private set; }
        public object Data { get; set; }
        public Type ResourceType { get; private set; }

        public ContentCatalogDataEntry(Type type, string internalId, string provider, IEnumerable<object> keys, IEnumerable<object> dependencies = null, object extraData = null)
        {
            InternalId = internalId;
            Provider = provider;
            ResourceType = type;
            Keys = keys != null ? new List<object>(keys) : new List<object>();
            Dependencies = dependencies != null ? new List<object>(dependencies) : new List<object>();
            Data = extraData;
        }
    }

    [Serializable]
    public class ContentCatalogData
    {
        private static readonly byte[] s_BinaryMagic = { (byte)'U', (byte)'B', (byte)'C', (byte)'C' };
        private const int kBinaryFormatVersion = 1;

        [SerializeField]
        private string m_LocatorId;

        [SerializeField]
        private string m_BuildResultHash;

        [SerializeField]
        private ObjectInitializationData m_InstanceProviderData;

        [SerializeField]
        private ObjectInitializationData m_SceneProviderData;

        [SerializeField]
        private List<ObjectInitializationData> m_ResourceProviderData = new List<ObjectInitializationData>();

        [NonSerialized]
        public string LocalHash;

        [NonSerialized]
        private List<ContentCatalogDataEntry> m_Entries = new List<ContentCatalogDataEntry>();

        public string ProviderId
        {
            get => m_LocatorId;
            internal set => m_LocatorId = value;
        }

        public string BuildResultHash
        {
            get => m_BuildResultHash;
            set => m_BuildResultHash = value;
        }

        public ObjectInitializationData InstanceProviderData
        {
            get => m_InstanceProviderData;
            set => m_InstanceProviderData = value;
        }

        public ObjectInitializationData SceneProviderData
        {
            get => m_SceneProviderData;
            set => m_SceneProviderData = value;
        }

        public List<ObjectInitializationData> ResourceProviderData
        {
            get => m_ResourceProviderData;
            set => m_ResourceProviderData = value;
        }

        internal IList<ContentCatalogDataEntry> Entries => m_Entries;

        public ContentCatalogData()
        {
            m_ResourceProviderData = new List<ObjectInitializationData>();
            m_Entries = new List<ContentCatalogDataEntry>();
        }

        public ContentCatalogData(string id) : this()
        {
            m_LocatorId = id;
        }

        public ContentCatalogData(IList<ContentCatalogDataEntry> entries, string id = null) : this(id)
        {
            SetData(entries);
        }

        public void SetData(IList<ContentCatalogDataEntry> entries)
        {
            m_Entries = entries != null ? new List<ContentCatalogDataEntry>(entries) : new List<ContentCatalogDataEntry>();
        }

        public static ContentCatalogData CreateOptimizedCopy(ContentCatalogData original)
        {
            if (original == null)
                return null;
            var copy = new ContentCatalogData(original.m_LocatorId)
            {
                m_BuildResultHash = original.m_BuildResultHash,
                m_InstanceProviderData = original.m_InstanceProviderData,
                m_SceneProviderData = original.m_SceneProviderData,
                m_ResourceProviderData = original.m_ResourceProviderData != null
                    ? new List<ObjectInitializationData>(original.m_ResourceProviderData)
                    : new List<ObjectInitializationData>(),
                LocalHash = original.LocalHash
            };
            if (original.m_Entries != null)
            {
                var dedup = new List<ContentCatalogDataEntry>(original.m_Entries.Count);
                for (int i = 0; i < original.m_Entries.Count; i++)
                {
                    var e = original.m_Entries[i];
                    if (e != null)
                        dedup.Add(new ContentCatalogDataEntry(e.ResourceType, e.InternalId, e.Provider, e.Keys, e.Dependencies, e.Data));
                }
                copy.SetData(dedup);
            }
            return copy;
        }

        internal IResourceLocator CreateLocator(string providerSuffix = null)
        {
            var map = new ResourceLocationMap(string.IsNullOrEmpty(m_LocatorId) ? "AddressablesMainContentCatalog" : m_LocatorId, m_Entries.Count * 2);
            var entryLocs = new List<(ContentCatalogDataEntry entry, ResourceLocationBase loc)>(m_Entries.Count);
            var keyToLoc = new Dictionary<object, ResourceLocationBase>(m_Entries.Count);

            for (int i = 0; i < m_Entries.Count; i++)
            {
                var e = m_Entries[i];
                if (e == null)
                    continue;
                string primaryKey = (e.Keys != null && e.Keys.Count > 0 && e.Keys[0] != null) ? e.Keys[0].ToString() : e.InternalId;
                string provider = e.Provider;
                if (!string.IsNullOrEmpty(providerSuffix) && !string.IsNullOrEmpty(provider))
                    provider += providerSuffix;
                string internalId = e.InternalId;
                if (!string.IsNullOrEmpty(internalId) && internalId.IndexOf('{') >= 0)
                    internalId = Addressables.ResolveInternalId(internalId);
                var loc = new ResourceLocationBase(primaryKey, internalId, provider, e.ResourceType);
                loc.Data = e.Data;
                entryLocs.Add((e, loc));
                if (e.Keys != null)
                {
                    for (int k = 0; k < e.Keys.Count; k++)
                    {
                        var keyObj = e.Keys[k];
                        if (keyObj != null && !keyToLoc.ContainsKey(keyObj))
                            keyToLoc[keyObj] = loc;
                    }
                }
            }

            for (int i = 0; i < entryLocs.Count; i++)
            {
                var (e, loc) = entryLocs[i];
                if (e.Dependencies != null && e.Dependencies.Count > 0)
                {
                    for (int d = 0; d < e.Dependencies.Count; d++)
                    {
                        var depKey = e.Dependencies[d];
                        if (depKey != null && keyToLoc.TryGetValue(depKey, out var depLoc))
                            loc.Dependencies.Add(depLoc);
                    }
                    loc.ComputeDependencyHash();
                }

                if (e.Keys != null)
                {
                    for (int k = 0; k < e.Keys.Count; k++)
                    {
                        if (e.Keys[k] != null)
                            map.Add(e.Keys[k], loc);
                    }
                }
            }

            return map;
        }

        public byte[] SerializeToByteArray()
        {
            using (var ms = new MemoryStream(512))
            using (var bw = new BinaryWriter(ms, Encoding.UTF8, true))
            {
                bw.Write(s_BinaryMagic);
                bw.Write(kBinaryFormatVersion);
                WriteNullableString(bw, m_LocatorId);
                WriteNullableString(bw, m_BuildResultHash);
                WriteInitData(bw, m_InstanceProviderData);
                WriteInitData(bw, m_SceneProviderData);

                int provCount = m_ResourceProviderData != null ? m_ResourceProviderData.Count : 0;
                bw.Write(provCount);
                for (int i = 0; i < provCount; i++)
                    WriteInitData(bw, m_ResourceProviderData[i]);

                int entryCount = m_Entries != null ? m_Entries.Count : 0;
                bw.Write(entryCount);
                for (int i = 0; i < entryCount; i++)
                {
                    var e = m_Entries[i];
                    WriteNullableString(bw, e.InternalId);
                    WriteNullableString(bw, e.Provider);
                    WriteNullableString(bw, e.ResourceType?.Assembly.FullName);
                    WriteNullableString(bw, e.ResourceType?.FullName);

                    int kCount = e.Keys != null ? e.Keys.Count : 0;
                    bw.Write(kCount);
                    for (int k = 0; k < kCount; k++)
                        WriteKeyObject(bw, e.Keys[k]);

                    int dCount = e.Dependencies != null ? e.Dependencies.Count : 0;
                    bw.Write(dCount);
                    for (int d = 0; d < dCount; d++)
                        WriteKeyObject(bw, e.Dependencies[d]);

                    if (e.Data == null)
                    {
                        bw.Write((byte)0);
                    }
                    else
                    {
                        bw.Write((byte)1);
                        var dt = e.Data.GetType();
                        WriteNullableString(bw, dt.Assembly.FullName);
                        WriteNullableString(bw, dt.FullName);
                        WriteNullableString(bw, e.Data is string ds ? ds : JsonUtility.ToJson(e.Data));
                    }
                }

                bw.Flush();
                return ms.ToArray();
            }
        }

        internal static bool IsBinaryCatalog(byte[] bytes)
        {
            return bytes != null
                && bytes.Length >= 8
                && bytes[0] == s_BinaryMagic[0]
                && bytes[1] == s_BinaryMagic[1]
                && bytes[2] == s_BinaryMagic[2]
                && bytes[3] == s_BinaryMagic[3];
        }

        internal static ContentCatalogData DeserializeFromByteArray(byte[] bytes)
        {
            if (!IsBinaryCatalog(bytes))
                throw new InvalidDataException("Invalid binary content catalog header.");

            using (var ms = new MemoryStream(bytes, false))
            using (var br = new BinaryReader(ms, Encoding.UTF8, true))
            {
                br.ReadBytes(4); // magic
                int version = br.ReadInt32();
                if (version != kBinaryFormatVersion)
                    throw new InvalidDataException($"Unsupported binary content catalog version: {version}");

                var cat = new ContentCatalogData();
                cat.m_LocatorId = ReadNullableString(br);
                cat.m_BuildResultHash = ReadNullableString(br);
                cat.m_InstanceProviderData = ReadInitData(br);
                cat.m_SceneProviderData = ReadInitData(br);

                int provCount = br.ReadInt32();
                cat.m_ResourceProviderData = new List<ObjectInitializationData>(provCount);
                for (int i = 0; i < provCount; i++)
                    cat.m_ResourceProviderData.Add(ReadInitData(br));

                int entryCount = br.ReadInt32();
                var entries = new List<ContentCatalogDataEntry>(entryCount);
                for (int i = 0; i < entryCount; i++)
                {
                    string internalId = ReadNullableString(br);
                    string provider = ReadNullableString(br);
                    string typeAsm = ReadNullableString(br);
                    string typeName = ReadNullableString(br);
                    Type resType = SerializedType.ResolveType(typeAsm, typeName) ?? typeof(object);

                    int kCount = br.ReadInt32();
                    var keys = new List<object>(kCount);
                    for (int k = 0; k < kCount; k++)
                        keys.Add(ReadKeyObject(br));

                    int dCount = br.ReadInt32();
                    var deps = new List<object>(dCount);
                    for (int d = 0; d < dCount; d++)
                        deps.Add(ReadKeyObject(br));

                    object extraData = null;
                    byte hasData = br.ReadByte();
                    if (hasData != 0)
                    {
                        string dataAsm = ReadNullableString(br);
                        string dataClass = ReadNullableString(br);
                        string dataJson = ReadNullableString(br);
                        Type dataType = SerializedType.ResolveType(dataAsm, dataClass);
                        if (dataType == typeof(string))
                            extraData = dataJson;
                        else if (dataType != null && !string.IsNullOrEmpty(dataJson))
                            extraData = JsonUtility.FromJson(dataJson, dataType);
                    }

                    entries.Add(new ContentCatalogDataEntry(resType, internalId, provider, keys, deps, extraData));
                }
                cat.SetData(entries);
                return cat;
            }
        }

        [Serializable]
        private struct JsonCatalogEntryDto
        {
            public string InternalId;
            public string Provider;
            public string ResourceTypeAssembly;
            public string ResourceType;
            public string[] Keys;
            public string[] Dependencies;
            public string ExtraDataAssembly;
            public string ExtraDataType;
            public string ExtraDataJson;
        }

        [Serializable]
        private class JsonCatalogWrapperDto
        {
            public string m_LocatorId;
            public string m_BuildResultHash;
            public ObjectInitializationData m_InstanceProviderData;
            public ObjectInitializationData m_SceneProviderData;
            public List<ObjectInitializationData> m_ResourceProviderData;
            public List<JsonCatalogEntryDto> m_Entries;
            public string[] m_ProviderIds;
            public string[] m_InternalIds;
            public SerializedType[] m_ResourceTypes;
        }

        internal string SerializeToJson()
        {
            var wrapper = new JsonCatalogWrapperDto
            {
                m_LocatorId = m_LocatorId,
                m_BuildResultHash = m_BuildResultHash,
                m_InstanceProviderData = m_InstanceProviderData,
                m_SceneProviderData = m_SceneProviderData,
                m_ResourceProviderData = m_ResourceProviderData ?? new List<ObjectInitializationData>(),
                m_Entries = new List<JsonCatalogEntryDto>(m_Entries != null ? m_Entries.Count : 0)
            };

            if (m_Entries != null)
            {
                for (int i = 0; i < m_Entries.Count; i++)
                {
                    var e = m_Entries[i];
                    if (e == null) continue;
                    string[] keys = e.Keys != null ? new string[e.Keys.Count] : Array.Empty<string>();
                    for (int k = 0; k < keys.Length; k++)
                        keys[k] = e.Keys[k]?.ToString() ?? string.Empty;
                    string[] deps = e.Dependencies != null ? new string[e.Dependencies.Count] : Array.Empty<string>();
                    for (int d = 0; d < deps.Length; d++)
                        deps[d] = e.Dependencies[d]?.ToString() ?? string.Empty;

                    string dataAsm = null;
                    string dataType = null;
                    string dataJson = null;
                    if (e.Data != null)
                    {
                        var dt = e.Data.GetType();
                        dataAsm = dt.Assembly.FullName;
                        dataType = dt.FullName;
                        dataJson = e.Data is string ds ? ds : JsonUtility.ToJson(e.Data);
                    }

                    wrapper.m_Entries.Add(new JsonCatalogEntryDto
                    {
                        InternalId = e.InternalId,
                        Provider = e.Provider,
                        ResourceTypeAssembly = e.ResourceType?.Assembly.FullName,
                        ResourceType = e.ResourceType?.FullName,
                        Keys = keys,
                        Dependencies = deps,
                        ExtraDataAssembly = dataAsm,
                        ExtraDataType = dataType,
                        ExtraDataJson = dataJson
                    });
                }
            }

            return JsonUtility.ToJson(wrapper);
        }

        internal static ContentCatalogData DeserializeFromJson(string json)
        {
            if (string.IsNullOrEmpty(json))
                return null;
            var wrapper = JsonUtility.FromJson<JsonCatalogWrapperDto>(json);
            if (wrapper == null)
                return null;
            var cat = new ContentCatalogData(wrapper.m_LocatorId)
            {
                m_BuildResultHash = wrapper.m_BuildResultHash,
                m_InstanceProviderData = wrapper.m_InstanceProviderData,
                m_SceneProviderData = wrapper.m_SceneProviderData,
                m_ResourceProviderData = wrapper.m_ResourceProviderData ?? new List<ObjectInitializationData>()
            };
            var entries = new List<ContentCatalogDataEntry>();
            if (wrapper.m_Entries != null && wrapper.m_Entries.Count > 0)
            {
                for (int i = 0; i < wrapper.m_Entries.Count; i++)
                {
                    var dto = wrapper.m_Entries[i];
                    var resType = SerializedType.ResolveType(dto.ResourceTypeAssembly, dto.ResourceType) ?? typeof(object);
                    object extraData = null;
                    if (!string.IsNullOrEmpty(dto.ExtraDataType))
                    {
                        var dt = SerializedType.ResolveType(dto.ExtraDataAssembly, dto.ExtraDataType);
                        if (dt == typeof(string))
                            extraData = dto.ExtraDataJson;
                        else if (dt != null && !string.IsNullOrEmpty(dto.ExtraDataJson))
                            extraData = JsonUtility.FromJson(dto.ExtraDataJson, dt);
                    }
                    entries.Add(new ContentCatalogDataEntry(resType, dto.InternalId, dto.Provider, dto.Keys, dto.Dependencies, extraData));
                }
            }
            else if (wrapper.m_InternalIds != null && wrapper.m_InternalIds.Length > 0)
            {
                string defaultProvider = (wrapper.m_ProviderIds != null && wrapper.m_ProviderIds.Length > 0) ? wrapper.m_ProviderIds[0] : string.Empty;
                for (int i = 0; i < wrapper.m_InternalIds.Length; i++)
                {
                    string id = wrapper.m_InternalIds[i];
                    Type resType = (wrapper.m_ResourceTypes != null && i < wrapper.m_ResourceTypes.Length && wrapper.m_ResourceTypes[i].Value != null)
                        ? wrapper.m_ResourceTypes[i].Value
                        : typeof(object);
                    entries.Add(new ContentCatalogDataEntry(resType, id, defaultProvider, new object[] { id }, null, null));
                }
            }
            cat.SetData(entries);
            return cat;
        }

        public static void ExtractBinaryCatalog(string binaryCatalogPath, string extractedPath)
        {
            if (string.IsNullOrEmpty(binaryCatalogPath) || !File.Exists(binaryCatalogPath))
                throw new FileNotFoundException($"Binary catalog not found: {binaryCatalogPath}", binaryCatalogPath);

            byte[] bytes = File.ReadAllBytes(binaryCatalogPath);
            var catalog = DeserializeFromByteArray(bytes);

            var sb = new StringBuilder(1024);
            sb.Append("{\n");
            sb.Append("  \"m_LocatorId\": ").Append(JsonString(catalog.m_LocatorId)).Append(",\n");
            sb.Append("  \"m_BuildResultHash\": ").Append(JsonString(catalog.m_BuildResultHash)).Append(",\n");
            sb.Append("  \"m_Entries\": [\n");
            for (int i = 0; i < catalog.m_Entries.Count; i++)
            {
                var e = catalog.m_Entries[i];
                sb.Append("    {\n");
                sb.Append("      \"InternalId\": ").Append(JsonString(e.InternalId)).Append(",\n");
                sb.Append("      \"Provider\": ").Append(JsonString(e.Provider)).Append(",\n");
                sb.Append("      \"ResourceType\": ").Append(JsonString(e.ResourceType?.FullName)).Append(",\n");
                sb.Append("      \"Keys\": [");
                if (e.Keys != null)
                {
                    for (int k = 0; k < e.Keys.Count; k++)
                    {
                        if (k > 0) sb.Append(", ");
                        sb.Append(JsonString(e.Keys[k]?.ToString()));
                    }
                }
                sb.Append("]\n");
                sb.Append("    }");
                if (i + 1 < catalog.m_Entries.Count)
                    sb.Append(",");
                sb.Append("\n");
            }
            sb.Append("  ]\n");
            sb.Append("}\n");

            string dir = Path.GetDirectoryName(extractedPath);
            if (!string.IsNullOrEmpty(dir))
                Directory.CreateDirectory(dir);
            File.WriteAllText(extractedPath, sb.ToString(), new UTF8Encoding(false));
        }

        private static string JsonString(string s)
        {
            if (s == null)
                return "null";
            var sb = new StringBuilder(s.Length + 2);
            sb.Append('"');
            for (int i = 0; i < s.Length; i++)
            {
                char c = s[i];
                switch (c)
                {
                    case '"': sb.Append("\\\""); break;
                    case '\\': sb.Append("\\\\"); break;
                    case '\b': sb.Append("\\b"); break;
                    case '\f': sb.Append("\\f"); break;
                    case '\n': sb.Append("\\n"); break;
                    case '\r': sb.Append("\\r"); break;
                    case '\t': sb.Append("\\t"); break;
                    default:
                        if (c < 0x20)
                            sb.Append("\\u").Append(((int)c).ToString("x4"));
                        else
                            sb.Append(c);
                        break;
                }
            }
            sb.Append('"');
            return sb.ToString();
        }

        private static void WriteNullableString(BinaryWriter bw, string s)
        {
            if (s == null)
            {
                bw.Write(-1);
                return;
            }
            byte[] utf8 = Encoding.UTF8.GetBytes(s);
            bw.Write(utf8.Length);
            bw.Write(utf8);
        }

        private static string ReadNullableString(BinaryReader br)
        {
            int len = br.ReadInt32();
            if (len < 0)
                return null;
            if (len == 0)
                return string.Empty;
            byte[] utf8 = br.ReadBytes(len);
            return Encoding.UTF8.GetString(utf8);
        }

        private static void WriteInitData(BinaryWriter bw, ObjectInitializationData data)
        {
            WriteNullableString(bw, data.Id);
            WriteNullableString(bw, data.ObjectType.AssemblyName);
            WriteNullableString(bw, data.ObjectType.ClassName);
            WriteNullableString(bw, data.Data);
        }

        private static ObjectInitializationData ReadInitData(BinaryReader br)
        {
            string id = ReadNullableString(br);
            string asm = ReadNullableString(br);
            string cls = ReadNullableString(br);
            string data = ReadNullableString(br);
            Type t = SerializedType.ResolveType(asm, cls);
            return t != null
                ? ObjectInitializationData.CreateSerializedInitializationData(t, id, data)
                : default;
        }

        private static void WriteKeyObject(BinaryWriter bw, object key)
        {
            if (key == null)
            {
                bw.Write((byte)0);
            }
            else if (key is string s)
            {
                bw.Write((byte)1);
                WriteNullableString(bw, s);
            }
            else if (key is int iv)
            {
                bw.Write((byte)2);
                bw.Write(iv);
            }
            else if (key is long lv)
            {
                bw.Write((byte)3);
                bw.Write(lv);
            }
            else if (key is Hash128 h)
            {
                bw.Write((byte)4);
                WriteNullableString(bw, h.ToString());
            }
            else
            {
                bw.Write((byte)1);
                WriteNullableString(bw, key.ToString());
            }
        }

        private static object ReadKeyObject(BinaryReader br)
        {
            byte tag = br.ReadByte();
            switch (tag)
            {
                case 0: return null;
                case 1: return ReadNullableString(br);
                case 2: return br.ReadInt32();
                case 3: return br.ReadInt64();
                case 4: return Hash128.Parse(ReadNullableString(br));
                default: return ReadNullableString(br);
            }
        }
    }
}
