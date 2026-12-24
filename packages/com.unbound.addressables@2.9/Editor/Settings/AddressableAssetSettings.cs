#pragma warning disable 0108, 0109, 0114, 0169, 0414, 0649, 0618
using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.AddressableAssets.Build;
using UnityEditor.AddressableAssets.Build.DataBuilders;
using UnityEditor.AddressableAssets.Settings.GroupSchemas;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.ResourceProviders;
using UnityEngine.ResourceManagement.Util;
using UnityEngine.Serialization;

namespace UnityEditor.AddressableAssets.Settings
{
    [Serializable]
    public partial class AddressableAssetSettings : ScriptableObject, ISerializationCallbackReceiver
    {
        public enum ModificationEvent
        {
            GroupAdded = 0,
            GroupRemoved = 1,
            GroupRenamed = 2,
            GroupSchemaAdded = 3,
            GroupSchemaRemoved = 4,
            GroupSchemaModified = 5,
            GroupTemplateAdded = 6,
            GroupTemplateRemoved = 7,
            GroupTemplateSchemaAdded = 8,
            GroupTemplateSchemaRemoved = 9,
            EntryCreated = 10,
            EntryAdded = 11,
            EntryMoved = 12,
            EntryRemoved = 13,
            LabelAdded = 14,
            LabelRemoved = 15,
            ProfileAdded = 16,
            ProfileRemoved = 17,
            ProfileModified = 18,
            ActiveProfileSet = 19,
            EntryModified = 20,
            BuildSettingsChanged = 21,
            ActiveBuildScriptChanged = 22,
            DataBuilderAdded = 23,
            DataBuilderRemoved = 24,
            InitializationObjectAdded = 25,
            InitializationObjectRemoved = 26,
            ActivePlayModeScriptChanged = 27,
            BatchModification = 28,
            HostingServicesManagerModified = 29,
            GroupMoved = 30,
            CertificateHandlerChanged = 31,
        }

        public enum PlayerBuildOption
        {
            PreferencesValue = 0,
            BuildWithPlayer = 1,
            DoNotBuildWithPlayer = 2,
        }

        public const string DefaultLocalGroupName = "Default Local Group";
        public const string kBuildPath = "BuildPath";
        public const string kLoadPath = "LoadPath";
        public const string kLocalBuildPath = "Local.BuildPath";
        public const string kLocalBuildPathValue = "[UnityEngine.AddressableAssets.Addressables.BuildPath]/[BuildTarget]";
        public const string kLocalLoadPath = "Local.LoadPath";
        public const string kLocalLoadPathValue = "{UnityEngine.AddressableAssets.Addressables.RuntimePath}/[BuildTarget]";
        public const string kNewGroupName = "New Group";
        public const string kRemoteBuildPath = "Remote.BuildPath";
        public const string kRemoteBuildPathValue = "ServerData/[BuildTarget]";
        public const string kRemoteLoadPath = "Remote.LoadPath";
        public const string kRemoteLoadPathValue = "<undefined>";

        [SerializeField]
        [FormerlySerializedAs("m_defaultGroup")]
        internal string m_DefaultGroup;
        [SerializeField]
        [FormerlySerializedAs("m_cachedHash")]
        internal Hash128 m_currentHash;
        [SerializeField]
        internal bool m_OptimizeCatalogSize;
        [SerializeField]
        internal bool m_BuildRemoteCatalog;
        [SerializeField]
        internal int m_CatalogRequestsTimeout;
        [SerializeField]
        internal bool m_DisableCatalogUpdateOnStart;
        [SerializeField]
        internal BundledAssetGroupSchema.AssetNamingMode m_InternalIdNamingMode;
        [SerializeField]
        internal BundledAssetGroupSchema.BundleInternalIdMode m_InternalBundleIdMode;
        [SerializeField]
        internal AssetLoadMode m_AssetLoadMode;
        [SerializeField]
        internal SerializedType m_BundledAssetProviderType;
        [SerializeField]
        internal SerializedType m_AssetBundleProviderType;
        [SerializeField]
        internal bool m_IgnoreUnsupportedFilesInBuild;
        [SerializeField]
        internal bool m_UniqueBundleIds;
        [SerializeField]
        internal bool m_EnableJsonCatalog;
        [SerializeField]
        internal bool m_NonRecursiveBuilding = true;
        [SerializeField]
        internal bool m_AllowNestedBundleFolders;
        [SerializeField]
        internal bool m_CCDEnabled;
        [SerializeField]
        internal int m_maxConcurrentWebRequests = 500;
        [SerializeField]
        internal bool m_UseUWRForLocalBundles;
        [SerializeField]
        internal int m_BundleTimeout;
        [SerializeField]
        internal int m_BundleRetryCount;
        [SerializeField]
        internal int m_BundleRedirectLimit = -1;
        [SerializeField]
        internal SharedBundleSettings m_SharedBundleSettings;
        [SerializeField]
        internal int m_SharedBundleSettingsCustomGroupIndex;
        [SerializeField]
        internal float m_simulatedLoadDelay = 0.1f;
        [SerializeField]
        internal bool m_ContiguousBundles = true;
        [SerializeField]
        internal bool m_StripUnityVersionFromBundleBuild;
        [SerializeField]
        internal bool m_DisableVisibleSubAssetRepresentations;
        [SerializeField]
        [FormerlySerializedAs("m_ShaderBundleNaming")]
        internal BuiltInBundleNaming m_BuiltInBundleNaming;
        [SerializeField]
        [FormerlySerializedAs("m_ShaderBundleCustomNaming")]
        internal string mBuiltInBundleCustomNaming;
        [SerializeField]
        internal MonoScriptBundleNaming m_MonoScriptBundleNaming;
        [SerializeField]
        internal CheckForContentUpdateRestrictionsOptions m_CheckForContentUpdateRestrictionsOption;
        [SerializeField]
        internal string m_MonoScriptBundleCustomNaming;
        [SerializeField]
        internal ProfileValueReference m_RemoteCatalogBuildPath = new ProfileValueReference();
        [SerializeField]
        internal ProfileValueReference m_RemoteCatalogLoadPath = new ProfileValueReference();
        [SerializeField]
        internal string m_ContentStateBuildPathProfileVariableName;
        [SerializeField]
        internal string m_CustomContentStateBuildPath;
        [SerializeField]
        internal string m_ContentStateBuildPath;
        [SerializeField]
        internal PlayerBuildOption m_BuildAddressablesWithPlayerBuild;
        [SerializeField]
        internal string m_overridePlayerVersion;
        [SerializeField]
        [FormerlySerializedAs("m_groupAssets")]
        internal List<AddressableAssetGroup> m_GroupAssets = new List<AddressableAssetGroup>();
        [SerializeField]
        [FormerlySerializedAs("m_buildSettings")]
        internal AddressableAssetBuildSettings m_BuildSettings = new AddressableAssetBuildSettings();
        [SerializeField]
        [FormerlySerializedAs("m_profileSettings")]
        internal AddressableAssetProfileSettings m_ProfileSettings = new AddressableAssetProfileSettings();
        [SerializeField]
        [FormerlySerializedAs("m_labelTable")]
        internal LabelTable m_LabelTable = new LabelTable();
        [SerializeField]
        [FormerlySerializedAs("m_schemaTemplates")]
        internal List<AddressableAssetGroupSchemaTemplate> m_SchemaTemplates = new List<AddressableAssetGroupSchemaTemplate>();
        [SerializeField]
        internal List<ScriptableObject> m_GroupTemplateObjects = new List<ScriptableObject>();
        [SerializeField]
        [FormerlySerializedAs("m_initializationObjects")]
        internal List<ScriptableObject> m_InitializationObjects = new List<ScriptableObject>();
        [SerializeField]
        internal SerializedType m_CertificateHandlerType;
        [SerializeField]
        [FormerlySerializedAs("m_activePlayerDataBuilderIndex")]
        internal int m_ActivePlayerDataBuilderIndex;
        [SerializeField]
        [FormerlySerializedAs("m_dataBuilders")]
        internal List<ScriptableObject> m_DataBuilders = new List<ScriptableObject>();
        [SerializeField]
        [FormerlySerializedAs("m_activeProfileId")]
        internal string m_ActiveProfileId;

        [NonSerialized]
        private int m_ActivePlayModeDataBuilderIndex;

        private static readonly Dictionary<string, Action<IEnumerable<AddressableAssetEntry>>> s_CustomEntryCommands = new Dictionary<string, Action<IEnumerable<AddressableAssetEntry>>>();
        private static readonly Dictionary<string, Action<IEnumerable<AddressableAssetGroup>>> s_CustomGroupCommands = new Dictionary<string, Action<IEnumerable<AddressableAssetGroup>>>();

        public static event Action<AddressableAssetSettings, ModificationEvent, object> OnModificationGlobal;
        public Action<AddressableAssetSettings, IDataBuilder, IDataBuilderResult> OnDataBuilderComplete { get; set; }
        public Action<AddressableAssetSettings, ModificationEvent, object> OnModification { get; set; }

        public IDataBuilder ActivePlayModeDataBuilder => GetDataBuilder(m_ActivePlayModeDataBuilderIndex);
        public int ActivePlayModeDataBuilderIndex { get => m_ActivePlayModeDataBuilderIndex; set => m_ActivePlayModeDataBuilderIndex = value; }
        public IDataBuilder ActivePlayerDataBuilder => GetDataBuilder(m_ActivePlayerDataBuilderIndex);
        public int ActivePlayerDataBuilderIndex { get => m_ActivePlayerDataBuilderIndex; set => m_ActivePlayerDataBuilderIndex = value; }
        public bool AllowNestedBundleFolders { get => m_AllowNestedBundleFolders; set => m_AllowNestedBundleFolders = value; }
        public SerializedType AssetBundleProviderType { get => m_AssetBundleProviderType; set => m_AssetBundleProviderType = value; }
        public AssetLoadMode AssetLoadMode { get => m_AssetLoadMode; set => m_AssetLoadMode = value; }
        public string AssetPath => AssetDatabase.GetAssetPath(this) ?? string.Empty;
        public PlayerBuildOption BuildAddressablesWithPlayerBuild { get => m_BuildAddressablesWithPlayerBuild; set => m_BuildAddressablesWithPlayerBuild = value; }
        public bool BuildRemoteCatalog { get => m_BuildRemoteCatalog; set => m_BuildRemoteCatalog = value; }
        public string BuiltInBundleCustomNaming { get => mBuiltInBundleCustomNaming; set => mBuiltInBundleCustomNaming = value; }
        public BuiltInBundleNaming BuiltInBundleNaming { get => m_BuiltInBundleNaming; set => m_BuiltInBundleNaming = value; }
        public int BundleRedirectLimit { get => m_BundleRedirectLimit; set => m_BundleRedirectLimit = value; }
        public int BundleRetryCount { get => m_BundleRetryCount; set => m_BundleRetryCount = value; }
        public int BundleTimeout { get => m_BundleTimeout; set => m_BundleTimeout = value; }
        public SerializedType BundledAssetProviderType { get => m_BundledAssetProviderType; set => m_BundledAssetProviderType = value; }
        public bool CCDEnabled { get => m_CCDEnabled; set => m_CCDEnabled = value; }
        public int CatalogRequestsTimeout { get => m_CatalogRequestsTimeout; set => m_CatalogRequestsTimeout = value; }
        public Type CertificateHandlerType { get => m_CertificateHandlerType.Value; set => m_CertificateHandlerType.Value = value; }
        public CheckForContentUpdateRestrictionsOptions CheckForContentUpdateRestrictionsOption { get => m_CheckForContentUpdateRestrictionsOption; set => m_CheckForContentUpdateRestrictionsOption = value; }
        public string ConfigFolder => string.IsNullOrEmpty(AssetPath) ? AddressableAssetSettingsDefaultObject.kDefaultConfigFolder : System.IO.Path.GetDirectoryName(AssetPath)?.Replace('\\', '/') ?? AddressableAssetSettingsDefaultObject.kDefaultConfigFolder;
        public string ContentStateBuildPath { get => m_ContentStateBuildPath; set => m_ContentStateBuildPath = value; }
        public bool ContiguousBundles { get => m_ContiguousBundles; set => m_ContiguousBundles = value; }
        public static IEnumerable<string> CustomAssetEntryCommands => s_CustomEntryCommands.Keys;
        public static IEnumerable<string> CustomAssetGroupCommands => s_CustomGroupCommands.Keys;
        public string DataBuilderFolder => ConfigFolder + "/DataBuilders";
        public List<ScriptableObject> DataBuilders => m_DataBuilders ?? (m_DataBuilders = new List<ScriptableObject>());
        public AddressableAssetGroup DefaultGroup
        {
            get
            {
                if (m_GroupAssets == null)
                    return null;
                for (int i = 0; i < m_GroupAssets.Count; i++)
                {
                    if (m_GroupAssets[i] != null && string.Equals(m_GroupAssets[i].Guid, m_DefaultGroup, StringComparison.Ordinal))
                        return m_GroupAssets[i];
                }
                return m_GroupAssets.Count > 0 ? m_GroupAssets[0] : null;
            }
            set => m_DefaultGroup = value != null ? value.Guid : string.Empty;
        }
        public bool DisableCatalogUpdateOnStartup { get => m_DisableCatalogUpdateOnStart; set => m_DisableCatalogUpdateOnStart = value; }
        public bool DisableVisibleSubAssetRepresentations { get => m_DisableVisibleSubAssetRepresentations; set => m_DisableVisibleSubAssetRepresentations = value; }
        public bool EnableJsonCatalog { get => m_EnableJsonCatalog; set => m_EnableJsonCatalog = value; }
        public string GroupFolder => ConfigFolder + "/AssetGroups";
        public string GroupSchemaFolder => GroupFolder + "/Schemas";
        public string GroupTemplateFolder => ConfigFolder + "/AssetGroupTemplates";
        public List<ScriptableObject> GroupTemplateObjects => m_GroupTemplateObjects ?? (m_GroupTemplateObjects = new List<ScriptableObject>());
        public bool IgnoreUnsupportedFilesInBuild { get => m_IgnoreUnsupportedFilesInBuild; set => m_IgnoreUnsupportedFilesInBuild = value; }
        public List<ScriptableObject> InitializationObjects => m_InitializationObjects ?? (m_InitializationObjects = new List<ScriptableObject>());
        public BundledAssetGroupSchema.BundleInternalIdMode InternalBundleIdMode { get => m_InternalBundleIdMode; set => m_InternalBundleIdMode = value; }
        public BundledAssetGroupSchema.AssetNamingMode InternalIdNamingMode { get => m_InternalIdNamingMode; set => m_InternalIdNamingMode = value; }
        public bool IsPersisted => !string.IsNullOrEmpty(AssetPath);
        public int MaxConcurrentWebRequests { get => m_maxConcurrentWebRequests; set => m_maxConcurrentWebRequests = Math.Clamp(value, 1, 1024); }
        public string MonoScriptBundleCustomNaming { get => m_MonoScriptBundleCustomNaming; set => m_MonoScriptBundleCustomNaming = value; }
        public MonoScriptBundleNaming MonoScriptBundleNaming { get => m_MonoScriptBundleNaming; set => m_MonoScriptBundleNaming = value; }
        public bool NonRecursiveBuilding { get => m_NonRecursiveBuilding; set => m_NonRecursiveBuilding = value; }
        public bool OptimizeCatalogSize { get => m_OptimizeCatalogSize; set => m_OptimizeCatalogSize = value; }
        public string OverridePlayerVersion { get => m_overridePlayerVersion; set => m_overridePlayerVersion = value; }
        public string PlayerBuildVersion => string.IsNullOrEmpty(m_overridePlayerVersion) ? DateTime.UtcNow.ToString("yyyy.MM.dd.HH.mm.ss") : m_overridePlayerVersion;
        public ProfileValueReference RemoteCatalogBuildPath { get => m_RemoteCatalogBuildPath; set => m_RemoteCatalogBuildPath = value; }
        public ProfileValueReference RemoteCatalogLoadPath { get => m_RemoteCatalogLoadPath; set => m_RemoteCatalogLoadPath = value; }
        public SharedBundleSettings SharedBundleSettings { get => m_SharedBundleSettings; set => m_SharedBundleSettings = value; }
        public int SharedBundleSettingsCustomGroupIndex { get => m_SharedBundleSettingsCustomGroupIndex; set => m_SharedBundleSettingsCustomGroupIndex = value; }
        public float SimulatedLoadDelay { get => m_simulatedLoadDelay; set => m_simulatedLoadDelay = value; }
        public bool UniqueBundleIds { get => m_UniqueBundleIds; set => m_UniqueBundleIds = value; }
        public string activeProfileId { get => m_ActiveProfileId; set { m_ActiveProfileId = value; SetDirty(ModificationEvent.ActiveProfileSet, value, true, true); } }
        public AddressableAssetBuildSettings buildSettings => m_BuildSettings ?? (m_BuildSettings = new AddressableAssetBuildSettings());
        public Hash128 currentHash => m_currentHash;
        public List<AddressableAssetGroup> groups => m_GroupAssets ?? (m_GroupAssets = new List<AddressableAssetGroup>());
        public AddressableAssetProfileSettings profileSettings => m_ProfileSettings ?? (m_ProfileSettings = new AddressableAssetProfileSettings());

        public AddressableAssetSettings()
        {
            m_simulatedLoadDelay = 0.1f;
            m_GroupAssets = new List<AddressableAssetGroup>();
            m_LabelTable = new LabelTable { m_LabelNames = new List<string>() };
            m_ProfileSettings = new AddressableAssetProfileSettings();
            m_BuildSettings = new AddressableAssetBuildSettings();
            m_DataBuilders = new List<ScriptableObject>();
            m_GroupTemplateObjects = new List<ScriptableObject>();
            m_InitializationObjects = new List<ScriptableObject>();
        }

        private void EnsureLabelTable()
        {
            if (m_LabelTable == null)
                m_LabelTable = new LabelTable();
            if (m_LabelTable.m_LabelNames == null)
                m_LabelTable.m_LabelNames = new List<string>();
        }

        public void AddLabel(string label, bool postEvent = true)
        {
            if (string.IsNullOrEmpty(label))
                return;
            EnsureLabelTable();
            if (!m_LabelTable.m_LabelNames.Contains(label))
            {
                m_LabelTable.m_LabelNames.Add(label);
                SetDirty(ModificationEvent.LabelAdded, label, postEvent, true);
            }
        }

        public void RemoveLabel(string label, bool postEvent = true)
        {
            if (string.IsNullOrEmpty(label))
                return;
            EnsureLabelTable();
            if (m_LabelTable.m_LabelNames.Remove(label))
                SetDirty(ModificationEvent.LabelRemoved, label, postEvent, true);
        }

        public List<string> GetLabels()
        {
            EnsureLabelTable();
            return new List<string>(m_LabelTable.m_LabelNames);
        }

        public static AddressableAssetSettings Create(string configFolder, string configName, bool createDefaultGroups, bool isPersisted)
        {
            var settings = CreateInstance<AddressableAssetSettings>();
            settings.name = configName;
            if (createDefaultGroups)
                settings.CreateGroup(DefaultLocalGroupName, true, false, false, null, typeof(BundledAssetGroupSchema), typeof(ContentUpdateGroupSchema));
            return settings;
        }

        public AddressableAssetGroup CreateGroup(string groupName, bool setAsDefaultGroup, bool readOnly, bool postEvent, List<AddressableAssetGroupSchema> schemasToCopy, params Type[] types)
        {
            var group = CreateInstance<AddressableAssetGroup>();
            group.Initialize(this, groupName, System.Guid.NewGuid().ToString("N"), readOnly);
            if (schemasToCopy != null)
            {
                for (int i = 0; i < schemasToCopy.Count; i++)
                {
                    if (schemasToCopy[i] != null)
                        group.AddSchema(Instantiate(schemasToCopy[i]), false);
                }
            }
            if (types != null)
            {
                for (int i = 0; i < types.Length; i++)
                {
                    if (types[i] != null)
                        group.AddSchema(types[i], false);
                }
            }
            groups.Add(group);
            if (setAsDefaultGroup || string.IsNullOrEmpty(m_DefaultGroup))
                m_DefaultGroup = group.Guid;
            SetDirty(ModificationEvent.GroupAdded, group, postEvent, true);
            return group;
        }

        public AddressableAssetGroup FindGroup(string groupName)
        {
            return FindGroup(g => g != null && string.Equals(g.Name, groupName, StringComparison.Ordinal));
        }

        public AddressableAssetGroup FindGroup(Func<AddressableAssetGroup, bool> func)
        {
            if (func == null || m_GroupAssets == null)
                return null;
            for (int i = 0; i < m_GroupAssets.Count; i++)
            {
                if (m_GroupAssets[i] != null && func(m_GroupAssets[i]))
                    return m_GroupAssets[i];
            }
            return null;
        }

        public void RemoveGroup(AddressableAssetGroup g)
        {
            if (g == null || m_GroupAssets == null)
                return;
            if (m_GroupAssets.Remove(g))
                SetDirty(ModificationEvent.GroupRemoved, g, true, true);
        }

        public AddressableAssetEntry FindAssetEntry(string guid)
        {
            return FindAssetEntry(guid, false);
        }

        public AddressableAssetEntry FindAssetEntry(string guid, bool includeImplicit)
        {
            if (string.IsNullOrEmpty(guid) || m_GroupAssets == null)
                return null;
            for (int i = 0; i < m_GroupAssets.Count; i++)
            {
                var e = m_GroupAssets[i]?.GetAssetEntry(guid, includeImplicit);
                if (e != null)
                    return e;
            }
            return null;
        }

        public AddressableAssetEntry CreateOrMoveEntry(string guid, AddressableAssetGroup targetParent, bool readOnly = false, bool postEvent = true)
        {
            if (string.IsNullOrEmpty(guid) || targetParent == null)
                return null;
            var existing = FindAssetEntry(guid);
            if (existing != null)
            {
                MoveEntry(existing, targetParent, readOnly, postEvent);
                return existing;
            }
            string path = AssetDatabase.GUIDToAssetPath(guid);
            string addr = string.IsNullOrEmpty(path) ? guid : path;
            var entry = new AddressableAssetEntry(guid, addr, targetParent, readOnly);
            targetParent.AddAssetEntry(entry, postEvent);
            SetDirty(ModificationEvent.EntryCreated, entry, postEvent, true);
            return entry;
        }

        public void MoveEntry(AddressableAssetEntry entry, AddressableAssetGroup targetParent, bool readOnly = false, bool postEvent = true)
        {
            if (entry == null || targetParent == null)
                return;
            if (entry.parentGroup != null && entry.parentGroup != targetParent)
                entry.parentGroup.RemoveAssetEntry(entry, false);
            entry.ReadOnly = readOnly;
            targetParent.AddAssetEntry(entry, false);
            SetDirty(ModificationEvent.EntryMoved, entry, postEvent, true);
        }

        public void MoveEntries(List<AddressableAssetEntry> entries, AddressableAssetGroup targetParent, bool readOnly = false, bool postEvent = true)
        {
            if (entries == null || targetParent == null)
                return;
            for (int i = 0; i < entries.Count; i++)
                MoveEntry(entries[i], targetParent, readOnly, postEvent);
        }

        public bool RemoveAssetEntry(string guid, bool postEvent = true)
        {
            var e = FindAssetEntry(guid);
            return e != null && RemoveAssetEntry(e, postEvent);
        }

        public bool RemoveAssetEntry(AddressableAssetEntry entry, bool postEvent = true)
        {
            if (entry == null || entry.parentGroup == null)
                return false;
            entry.parentGroup.RemoveAssetEntry(entry, postEvent);
            return true;
        }

        public void GetAllAssets(List<AddressableAssetEntry> assets, bool includeSubObjects, Func<AddressableAssetGroup, bool> groupFilter = null, Func<AddressableAssetEntry, bool> entryFilter = null)
        {
            if (assets == null || m_GroupAssets == null)
                return;
            for (int i = 0; i < m_GroupAssets.Count; i++)
            {
                var g = m_GroupAssets[i];
                if (g != null && (groupFilter == null || groupFilter(g)))
                    g.GatherAllAssets(assets, true, true, includeSubObjects, entryFilter);
            }
        }

        public AssetReference CreateAssetReference(string guid)
        {
            return new AssetReference(guid);
        }

        public bool AddDataBuilder(IDataBuilder builder, bool postEvent = true)
        {
            if (!(builder is ScriptableObject so))
                return false;
            DataBuilders.Add(so);
            SetDirty(ModificationEvent.DataBuilderAdded, so, postEvent, true);
            return true;
        }

        public IDataBuilder GetDataBuilder(int index)
        {
            if (m_DataBuilders == null || index < 0 || index >= m_DataBuilders.Count)
                return null;
            return m_DataBuilders[index] as IDataBuilder;
        }

        public bool RemoveDataBuilder(int index, bool postEvent = true)
        {
            if (m_DataBuilders == null || index < 0 || index >= m_DataBuilders.Count)
                return false;
            var obj = m_DataBuilders[index];
            m_DataBuilders.RemoveAt(index);
            SetDirty(ModificationEvent.DataBuilderRemoved, obj, postEvent, true);
            return true;
        }

        public bool SetDataBuilderAtIndex(int index, IDataBuilder builder, bool postEvent = true)
        {
            if (!(builder is ScriptableObject so) || m_DataBuilders == null || index < 0 || index >= m_DataBuilders.Count)
                return false;
            m_DataBuilders[index] = so;
            SetDirty(ModificationEvent.DataBuilderAdded, so, postEvent, true);
            return true;
        }

        public bool AddGroupTemplateObject(IGroupTemplate templateObject, bool postEvent = true)
        {
            if (!(templateObject is ScriptableObject so))
                return false;
            GroupTemplateObjects.Add(so);
            SetDirty(ModificationEvent.GroupTemplateAdded, so, postEvent, true);
            return true;
        }

        public IGroupTemplate GetGroupTemplateObject(int index)
        {
            if (m_GroupTemplateObjects == null || index < 0 || index >= m_GroupTemplateObjects.Count)
                return null;
            return m_GroupTemplateObjects[index] as IGroupTemplate;
        }

        public bool RemoveGroupTemplateObject(int index, bool postEvent = true)
        {
            if (m_GroupTemplateObjects == null || index < 0 || index >= m_GroupTemplateObjects.Count)
                return false;
            var obj = m_GroupTemplateObjects[index];
            m_GroupTemplateObjects.RemoveAt(index);
            SetDirty(ModificationEvent.GroupTemplateRemoved, obj, postEvent, true);
            return true;
        }

        public bool SetGroupTemplateObjectAtIndex(int index, IGroupTemplate templateObject, bool postEvent = true)
        {
            if (!(templateObject is ScriptableObject so) || m_GroupTemplateObjects == null || index < 0 || index >= m_GroupTemplateObjects.Count)
                return false;
            m_GroupTemplateObjects[index] = so;
            return true;
        }

        public bool CreateAndAddGroupTemplate(string displayName, string description, params Type[] types)
        {
            var tmpl = CreateInstance<AddressableAssetGroupTemplate>();
            tmpl.name = displayName;
            tmpl.Description = description;
            if (types != null)
            {
                for (int i = 0; i < types.Length; i++)
                    tmpl.AddSchema(types[i], false);
            }
            return AddGroupTemplateObject(tmpl, true);
        }

        public bool AddInitializationObject(IObjectInitializationDataProvider initObject, bool postEvent = true)
        {
            if (!(initObject is ScriptableObject so))
                return false;
            InitializationObjects.Add(so);
            SetDirty(ModificationEvent.InitializationObjectAdded, so, postEvent, true);
            return true;
        }

        public IObjectInitializationDataProvider GetInitializationObject(int index)
        {
            if (m_InitializationObjects == null || index < 0 || index >= m_InitializationObjects.Count)
                return null;
            return m_InitializationObjects[index] as IObjectInitializationDataProvider;
        }

        public bool RemoveInitializationObject(int index, bool postEvent = true)
        {
            if (m_InitializationObjects == null || index < 0 || index >= m_InitializationObjects.Count)
                return false;
            var obj = m_InitializationObjects[index];
            m_InitializationObjects.RemoveAt(index);
            SetDirty(ModificationEvent.InitializationObjectRemoved, obj, postEvent, true);
            return true;
        }

        public bool SetInitializationObjectAtIndex(int index, IObjectInitializationDataProvider initObject, bool postEvent = true)
        {
            if (!(initObject is ScriptableObject so) || m_InitializationObjects == null || index < 0 || index >= m_InitializationObjects.Count)
                return false;
            m_InitializationObjects[index] = so;
            return true;
        }

        public AddressableAssetGroup GetSharedBundleGroup()
        {
            if (m_GroupAssets == null || m_SharedBundleSettingsCustomGroupIndex < 0 || m_SharedBundleSettingsCustomGroupIndex >= m_GroupAssets.Count)
                return null;
            return m_GroupAssets[m_SharedBundleSettingsCustomGroupIndex];
        }

        public static void BuildPlayerContent()
        {
            BuildPlayerContent(out _);
        }

        public static void BuildPlayerContent(out AddressablesPlayerBuildResult result)
        {
            var settings = AddressableAssetSettingsDefaultObject.Settings;
            var input = new AddressablesDataBuilderInput(settings);
            BuildPlayerContent(out result, input);
        }

        public static void BuildPlayerContent(out AddressablesPlayerBuildResult result, AddressablesDataBuilderInput input)
        {
            var settings = input?.AddressableSettings ?? AddressableAssetSettingsDefaultObject.Settings;
            if (input == null)
                input = new AddressablesDataBuilderInput(settings);
            var builder = settings?.ActivePlayerDataBuilder;
            if (builder == null && settings?.DataBuilders != null)
            {
                for (int i = 0; i < settings.DataBuilders.Count; i++)
                {
                    if (settings.DataBuilders[i] is IDataBuilder candidate && candidate.CanBuildData<AddressablesPlayerBuildResult>())
                    {
                        builder = candidate;
                        break;
                    }
                }
            }
            if (builder != null)
            {
                result = builder.BuildData<AddressablesPlayerBuildResult>(input);
                if (result == null)
                    result = new AddressablesPlayerBuildResult { Error = $"Data builder '{builder.Name}' returned null result." };
                settings?.OnDataBuilderComplete?.Invoke(settings, builder, result);
            }
            else
            {
                string err = settings == null
                    ? "Addressables settings asset not found (AddressableAssetSettingsDefaultObject.Settings is null)."
                    : "No active Addressables player data builder found.";
                Debug.LogError(err);
                result = new AddressablesPlayerBuildResult { Error = err };
            }
        }

        public static void CleanPlayerContent(IDataBuilder builder = null)
        {
            builder?.ClearCachedData();
        }

        public static bool RegisterCustomAssetEntryCommand(string cmdId, Action<IEnumerable<AddressableAssetEntry>> cmdFunc)
        {
            if (string.IsNullOrEmpty(cmdId) || cmdFunc == null)
                return false;
            s_CustomEntryCommands[cmdId] = cmdFunc;
            return true;
        }

        public static bool UnregisterCustomAssetEntryCommand(string cmdId) => !string.IsNullOrEmpty(cmdId) && s_CustomEntryCommands.Remove(cmdId);

        public static bool InvokeAssetEntryCommand(string cmdId, IEnumerable<AddressableAssetEntry> entries)
        {
            if (string.IsNullOrEmpty(cmdId) || !s_CustomEntryCommands.TryGetValue(cmdId, out var fn))
                return false;
            fn(entries);
            return true;
        }

        public static bool RegisterCustomAssetGroupCommand(string cmdId, Action<IEnumerable<AddressableAssetGroup>> cmdFunc)
        {
            if (string.IsNullOrEmpty(cmdId) || cmdFunc == null)
                return false;
            s_CustomGroupCommands[cmdId] = cmdFunc;
            return true;
        }

        public static bool UnregisterCustomAssetGroupCommand(string cmdId) => !string.IsNullOrEmpty(cmdId) && s_CustomGroupCommands.Remove(cmdId);

        public static bool InvokeAssetGroupCommand(string cmdId, IEnumerable<AddressableAssetGroup> groups)
        {
            if (string.IsNullOrEmpty(cmdId) || !s_CustomGroupCommands.TryGetValue(cmdId, out var fn))
                return false;
            fn(groups);
            return true;
        }

        public void SetDirty(ModificationEvent modificationEvent, object eventData, bool postEvent, bool settingsModified = false)
        {
            if (postEvent)
            {
                OnModification?.Invoke(this, modificationEvent, eventData);
                OnModificationGlobal?.Invoke(this, modificationEvent, eventData);
            }
        }

        public void OnBeforeSerialize() { }

        public void OnAfterDeserialize()
        {
            EnsureLabelTable();
            if (m_GroupAssets != null)
            {
                for (int i = 0; i < m_GroupAssets.Count; i++)
                {
                    if (m_GroupAssets[i] != null)
                        m_GroupAssets[i].Settings = this;
                }
            }
        }
    }
}
