// Copyright (c) Unbound Contributors. Licensed under the MIT License.
using System;
using System.Collections.Generic;
using UnityEngine.AddressableAssets;
using UnityEngine.Localization.Tables;
using UnityEngine.ResourceManagement.AsyncOperations;
using UnityEngine.ResourceManagement.ResourceLocations;

namespace UnityEngine.Localization.Settings
{
    [Serializable]
    public abstract partial class LocalizedDatabase<TTable, TEntry> : IDisposable, IPreloadRequired, IReset
        where TTable : DetailedLocalizationTable<TEntry>
        where TEntry : TableEntry
    {
        public partial struct TableEntryResult
        {
            private readonly TTable m_Table;
            private readonly TEntry m_Entry;

            public TTable Table => m_Table;
            public TEntry Entry => m_Entry;

            internal TableEntryResult(TTable table, TEntry entry)
            {
                m_Table = table;
                m_Entry = entry;
            }
        }

        private readonly struct TableCacheKey : IEquatable<TableCacheKey>
        {
            public readonly string TableKey;
            public readonly string LocaleCode;

            public TableCacheKey(string tableKey, string localeCode)
            {
                TableKey = tableKey ?? string.Empty;
                LocaleCode = localeCode ?? string.Empty;
            }

            public bool Equals(TableCacheKey other)
            {
                return string.Equals(TableKey, other.TableKey, StringComparison.Ordinal) &&
                       string.Equals(LocaleCode, other.LocaleCode, StringComparison.OrdinalIgnoreCase);
            }

            public override bool Equals(object obj) => obj is TableCacheKey other && Equals(other);

            public override int GetHashCode()
            {
                unchecked
                {
                    int h1 = StringComparer.Ordinal.GetHashCode(TableKey);
                    int h2 = StringComparer.OrdinalIgnoreCase.GetHashCode(LocaleCode);
                    return (h1 * 397) ^ h2;
                }
            }
        }

        private sealed class TableCacheKeyComparer : IEqualityComparer<TableCacheKey>
        {
            public static readonly TableCacheKeyComparer Instance = new TableCacheKeyComparer();
            public bool Equals(TableCacheKey x, TableCacheKey y) => x.Equals(y);
            public int GetHashCode(TableCacheKey obj) => obj.GetHashCode();
        }

        [SerializeField]
        private TableReference m_DefaultTableReference;

        [SerializeField]
        [SerializeReference]
        private ITableProvider m_CustomTableProvider;

        [SerializeField]
        [SerializeReference]
        private ITablePostprocessor m_CustomTablePostprocessor;

        [SerializeField]
        private AsynchronousBehaviour m_AsynchronousBehaviour;

        [SerializeField]
        private bool m_UseFallback = true;

        [NonSerialized]
        private Dictionary<TableCacheKey, TTable> m_TableCache;

        [NonSerialized]
        private Dictionary<TableCacheKey, AsyncOperationHandle<TTable>> m_TableHandles;

        [NonSerialized]
        private List<AsyncOperationHandle> m_AuxHandles;

        [NonSerialized]
        private int m_ResetGeneration;

        public virtual TableReference DefaultTable
        {
            get => m_DefaultTableReference;
            set => m_DefaultTableReference = value;
        }

        public ITableProvider TableProvider
        {
            get => m_CustomTableProvider;
            set => m_CustomTableProvider = value;
        }

        public ITablePostprocessor TablePostprocessor
        {
            get => m_CustomTablePostprocessor;
            set => m_CustomTablePostprocessor = value;
        }

        public AsynchronousBehaviour AsynchronousBehaviour
        {
            get => m_AsynchronousBehaviour;
            set => m_AsynchronousBehaviour = value;
        }

        public bool UseFallback
        {
            get => m_UseFallback;
            set => m_UseFallback = value;
        }

        public AsyncOperationHandle PreloadOperation =>
            DefaultTable.ReferenceType != TableReference.Type.Empty
                ? PreloadTables(DefaultTable)
                : Addressables.ResourceManager.CreateCompletedOperation<object>(null, null);

        public LocalizedDatabase() { }

        protected Locale ResolveLocale(Locale locale)
        {
            return locale != null ? locale : LocalizationSettings.SelectedLocale;
        }

        internal static Locale ResolveLocaleIfReady(Locale locale)
        {
            if (locale != null)
                return locale;
            var inst = LocalizationSettings.GetInstanceDontCreateDefault();
            return inst != null ? inst.GetSelectedLocaleIfReady() : null;
        }

        private static string GetTableCacheKeyString(TableReference tableReference)
        {
            switch (tableReference.ReferenceType)
            {
                case TableReference.Type.Name:
                    return tableReference.TableCollectionName ?? string.Empty;
                case TableReference.Type.Guid:
                    return tableReference.TableCollectionNameGuid.ToString("N");
                default:
                    return string.Empty;
            }
        }

        private static string GetLocaleCodeKey(Locale locale)
        {
            return locale != null && locale.Identifier.Code != null
                ? locale.Identifier.Code
                : string.Empty;
        }

        public virtual bool IsTableLoaded(TableReference tableReference, Locale locale = null)
        {
            locale = ResolveLocale(locale);
            if (locale == null || tableReference.ReferenceType == TableReference.Type.Empty || m_TableCache == null)
                return false;
            return m_TableCache.ContainsKey(new TableCacheKey(GetTableCacheKeyString(tableReference), GetLocaleCodeKey(locale)));
        }

        public AsyncOperationHandle<TTable> GetDefaultTableAsync()
        {
            return GetTableAsync(DefaultTable);
        }

        public virtual AsyncOperationHandle<TTable> GetTableAsync(TableReference tableReference, Locale locale = null)
        {
            if (tableReference.ReferenceType == TableReference.Type.Empty)
                tableReference = DefaultTable;
            tableReference.Validate();

            if (locale == null)
            {
                locale = ResolveLocaleIfReady(null);
                if (locale == null)
                {
                    var localeOp = LocalizationSettings.SelectedLocaleAsync;
                    if (localeOp.IsValid() && !localeOp.IsDone)
                    {
                        var capturedTableRef = tableReference;
                        return Addressables.ResourceManager.CreateChainOperation(localeOp, op =>
                            op.Result != null
                                ? GetTableAsync(capturedTableRef, op.Result)
                                : Addressables.ResourceManager.CreateCompletedOperation<TTable>(null, "No locale selected."));
                    }
                    locale = localeOp.IsValid() ? localeOp.Result : null;
                }
            }
            if (locale == null)
                return Addressables.ResourceManager.CreateCompletedOperation<TTable>(null, "No locale selected.");

            var cacheKey = new TableCacheKey(GetTableCacheKeyString(tableReference), GetLocaleCodeKey(locale));
            if (m_TableCache != null && m_TableCache.TryGetValue(cacheKey, out var cached) && cached != null)
                return Addressables.ResourceManager.CreateCompletedOperation(cached, null);

            if (m_TableHandles != null && m_TableHandles.TryGetValue(cacheKey, out var inFlight) && inFlight.IsValid())
                return inFlight;

            int resetGen = m_ResetGeneration;
            AsyncOperationHandle<TTable> handle;
            if (m_CustomTableProvider != null)
            {
                string tableName = tableReference.ReferenceType == TableReference.Type.Name
                    ? tableReference.TableCollectionName
                    : tableReference.ToSerializedString();
                handle = m_CustomTableProvider.ProvideTableAsync<TTable>(tableName, locale);
            }
            else
            {
                handle = LoadTableFromAddressables(tableReference, locale, resetGen);
            }

            if (handle.IsDone)
            {
                if (resetGen == m_ResetGeneration && handle.Result != null)
                    CacheTable(cacheKey, handle.Result, handle);
            }
            else if (resetGen == m_ResetGeneration)
            {
                if (m_TableHandles == null)
                    m_TableHandles = new Dictionary<TableCacheKey, AsyncOperationHandle<TTable>>(TableCacheKeyComparer.Instance);
                m_TableHandles[cacheKey] = handle;
                handle.Completed += op =>
                {
                    if (resetGen != m_ResetGeneration)
                        return;
                    if (op.Result != null)
                        CacheTable(cacheKey, op.Result, op);
                    else
                        m_TableHandles?.Remove(cacheKey);
                };
            }
            return handle;
        }

        private static bool IsCompatibleResourceType<T>(IResourceLocation loc)
        {
            if (loc == null)
                return false;
            var resType = loc.ResourceType;
            return resType == null || typeof(T).IsAssignableFrom(resType) || resType.IsAssignableFrom(typeof(T));
        }

        private static bool TryLocateFirstLocation<T>(object key, out IResourceLocation matched)
        {
            matched = null;
            var locators = Addressables.ResourceLocators;
            if (locators == null)
                return false;
            foreach (var locator in locators)
            {
                if (locator != null && locator.Locate(key, typeof(T), out var locs) && locs != null)
                {
                    for (int i = 0; i < locs.Count; i++)
                    {
                        var loc = locs[i];
                        if (IsCompatibleResourceType<T>(loc))
                        {
                            matched = loc;
                            return true;
                        }
                    }
                }
            }
            return false;
        }

        private static bool LocationsMatch(IResourceLocation a, IResourceLocation b)
        {
            if (ReferenceEquals(a, b))
                return true;
            if (a == null || b == null)
                return false;
            return string.Equals(a.InternalId, b.InternalId, StringComparison.Ordinal) &&
                   string.Equals(a.PrimaryKey, b.PrimaryKey, StringComparison.Ordinal) &&
                   a.ResourceType == b.ResourceType;
        }

        private static bool TryCollectLocations<T>(object key, List<IResourceLocation> results)
        {
            var locators = Addressables.ResourceLocators;
            if (locators == null)
                return false;
            int startCount = results.Count;
            foreach (var locator in locators)
            {
                if (locator != null && locator.Locate(key, typeof(T), out var locs) && locs != null)
                {
                    for (int i = 0; i < locs.Count; i++)
                    {
                        var loc = locs[i];
                        if (!IsCompatibleResourceType<T>(loc))
                            continue;
                        bool dup = false;
                        for (int j = 0; j < results.Count; j++)
                        {
                            if (LocationsMatch(results[j], loc))
                            {
                                dup = true;
                                break;
                            }
                        }
                        if (!dup)
                            results.Add(loc);
                    }
                }
            }
            return results.Count > startCount;
        }

        private static List<IResourceLocation> CollectPreloadLocations(Locale locale)
        {
            if (locale == null)
                return null;
            var preloadLocs = new List<IResourceLocation>();
            if (!TryCollectLocations<TTable>("Preload", preloadLocs))
                return null;

            string localeLabel = $"Locale-{locale.Identifier.Code}";
            var localeLocs = new List<IResourceLocation>();
            if (!TryCollectLocations<TTable>(localeLabel, localeLocs))
                return null;

            List<IResourceLocation> intersected = null;
            for (int i = 0; i < preloadLocs.Count; i++)
            {
                var pLoc = preloadLocs[i];
                for (int j = 0; j < localeLocs.Count; j++)
                {
                    if (LocationsMatch(pLoc, localeLocs[j]))
                    {
                        if (intersected == null)
                            intersected = new List<IResourceLocation>();
                        intersected.Add(pLoc);
                        break;
                    }
                }
            }
            return intersected;
        }

        private static bool HasAnyResourceLocator()
        {
            var locators = Addressables.ResourceLocators;
            if (locators == null)
                return false;
            foreach (var locator in locators)
            {
                if (locator != null)
                    return true;
            }
            return false;
        }

        private static TTable FindLoadedTableInMemory(TableReference tableReference, Locale locale)
        {
            var loadedTables = Resources.FindObjectsOfTypeAll<TTable>();
            if (loadedTables == null)
                return null;
            if (tableReference.ReferenceType == TableReference.Type.Guid)
            {
                Guid guid = tableReference.TableCollectionNameGuid;
                for (int i = 0; i < loadedTables.Length; i++)
                {
                    var t = loadedTables[i];
                    if (t != null && t.LocaleIdentifier == locale.Identifier &&
                        t.SharedData != null && t.SharedData.TableCollectionNameGuid == guid)
                        return t;
                }
            }
            else
            {
                string name = tableReference.TableCollectionName;
                for (int i = 0; i < loadedTables.Length; i++)
                {
                    var t = loadedTables[i];
                    if (t != null && t.LocaleIdentifier == locale.Identifier &&
                        string.Equals(t.TableCollectionName, name, StringComparison.Ordinal))
                        return t;
                }
            }
            return null;
        }

        private AsyncOperationHandle<TTable> LoadTableFromAddressables(TableReference tableReference, Locale locale, int resetGen)
        {
            if (HasAnyResourceLocator())
            {
                if (TryLoadFromLocators(tableReference, locale, resetGen, out var locatedOp))
                    return locatedOp;
            }

            var inMemory = FindLoadedTableInMemory(tableReference, locale);
            if (inMemory != null)
                return Addressables.ResourceManager.CreateCompletedOperation(inMemory, null);

            if (!HasAnyResourceLocator())
            {
                var initOp = Addressables.InitializeAsync();
                if (initOp.IsDone)
                {
                    if (resetGen != m_ResetGeneration)
                        return Addressables.ResourceManager.CreateCompletedOperation<TTable>(null, null);
                    if (TryLoadFromLocators(tableReference, locale, resetGen, out var postInitOp))
                        return postInitOp;
                    return Addressables.ResourceManager.CreateCompletedOperation<TTable>(null, null);
                }

                return Addressables.ResourceManager.CreateChainOperation(initOp, _ =>
                {
                    if (resetGen != m_ResetGeneration)
                        return Addressables.ResourceManager.CreateCompletedOperation<TTable>(null, null);
                    if (TryLoadFromLocators(tableReference, locale, resetGen, out var chainedOp))
                        return chainedOp;
                    var postInMemory = FindLoadedTableInMemory(tableReference, locale);
                    return Addressables.ResourceManager.CreateCompletedOperation(postInMemory, null);
                });
            }

            return Addressables.ResourceManager.CreateCompletedOperation<TTable>(null, null);
        }

        private bool TryLoadFromLocators(TableReference tableReference, Locale locale, int resetGen, out AsyncOperationHandle<TTable> handle)
        {
            string code = locale.Identifier.Code;
            if (tableReference.ReferenceType == TableReference.Type.Guid)
            {
                Guid guid = tableReference.TableCollectionNameGuid;
                string guidHex = guid.ToString("N");
                string guidAddr = $"{guidHex}_{code}";
                if (TryLocateFirstLocation<TTable>(guidAddr, out var guidLoc))
                {
                    handle = Addressables.LoadAssetAsync<TTable>(guidLoc);
                    return true;
                }

                string prefixedAddr = $"GUID:{guidHex}_{code}";
                if (TryLocateFirstLocation<TTable>(prefixedAddr, out var prefixedLoc))
                {
                    handle = Addressables.LoadAssetAsync<TTable>(prefixedLoc);
                    return true;
                }

                var loadedShared = Resources.FindObjectsOfTypeAll<SharedTableData>();
                if (loadedShared != null)
                {
                    for (int i = 0; i < loadedShared.Length; i++)
                    {
                        var sd = loadedShared[i];
                        if (sd != null && sd.TableCollectionNameGuid == guid && !string.IsNullOrEmpty(sd.TableCollectionName))
                        {
                            string namedAddr = $"{sd.TableCollectionName}_{code}";
                            if (TryLocateFirstLocation<TTable>(namedAddr, out var namedLoc))
                            {
                                handle = Addressables.LoadAssetAsync<TTable>(namedLoc);
                                return true;
                            }
                            break;
                        }
                    }
                }

                if (TryLocateFirstLocation<SharedTableData>(guidHex, out var sharedLoc))
                {
                    var sharedOp = Addressables.LoadAssetAsync<SharedTableData>(sharedLoc);
                    TrackAuxHandle(sharedOp);
                    if (sharedOp.IsDone)
                    {
                        if (resetGen != m_ResetGeneration)
                        {
                            handle = Addressables.ResourceManager.CreateCompletedOperation<TTable>(null, null);
                            return true;
                        }
                        var sd = sharedOp.Result;
                        if (sd != null && !string.IsNullOrEmpty(sd.TableCollectionName))
                        {
                            string namedAddr = $"{sd.TableCollectionName}_{code}";
                            if (TryLocateFirstLocation<TTable>(namedAddr, out var namedLoc))
                            {
                                handle = Addressables.LoadAssetAsync<TTable>(namedLoc);
                                return true;
                            }
                        }
                    }
                    else
                    {
                        handle = Addressables.ResourceManager.CreateChainOperation(sharedOp, op =>
                        {
                            if (resetGen != m_ResetGeneration)
                                return Addressables.ResourceManager.CreateCompletedOperation<TTable>(null, null);
                            var sd = op.Result;
                            if (sd != null && !string.IsNullOrEmpty(sd.TableCollectionName))
                            {
                                string namedAddr = $"{sd.TableCollectionName}_{code}";
                                if (TryLocateFirstLocation<TTable>(namedAddr, out var namedLoc))
                                    return Addressables.LoadAssetAsync<TTable>(namedLoc);
                            }
                            return Addressables.ResourceManager.CreateCompletedOperation<TTable>(null, null);
                        });
                        return true;
                    }
                }

                string localeLabel = $"Locale-{code}";
                var labelLocs = new List<IResourceLocation>();
                if (TryCollectLocations<TTable>(localeLabel, labelLocs))
                {
                    handle = LoadTableViaLocaleLocations(labelLocs, tableReference, locale, resetGen);
                    return true;
                }

                handle = default;
                return false;
            }

            string name = tableReference.TableCollectionName;
            string nameAddr = $"{name}_{code}";
            if (TryLocateFirstLocation<TTable>(nameAddr, out var directLoc))
            {
                handle = Addressables.LoadAssetAsync<TTable>(directLoc);
                return true;
            }

            string nameLocaleLabel = $"Locale-{code}";
            var nameLabelLocs = new List<IResourceLocation>();
            if (TryCollectLocations<TTable>(nameLocaleLabel, nameLabelLocs))
            {
                handle = LoadTableViaLocaleLocations(nameLabelLocs, tableReference, locale, resetGen);
                return true;
            }

            handle = default;
            return false;
        }

        private void TrackAuxHandle(AsyncOperationHandle handle)
        {
            if (!handle.IsValid())
                return;
            if (m_AuxHandles == null)
                m_AuxHandles = new List<AsyncOperationHandle>();
            m_AuxHandles.Add(handle);
        }

        private AsyncOperationHandle<TTable> LoadTableViaLocaleLocations(IList<IResourceLocation> locations, TableReference tableReference, Locale locale, int resetGen)
        {
            var groupOp = Addressables.LoadAssetsAsync<TTable>(locations, null);
            TrackAuxHandle(groupOp);
            if (groupOp.IsDone)
            {
                if (resetGen != m_ResetGeneration)
                    return Addressables.ResourceManager.CreateCompletedOperation<TTable>(null, null);
                return Addressables.ResourceManager.CreateCompletedOperation(MatchAndCacheLabelTables(groupOp.Result, tableReference, locale), null);
            }

            return Addressables.ResourceManager.CreateChainOperation(groupOp, op =>
            {
                if (resetGen != m_ResetGeneration)
                    return Addressables.ResourceManager.CreateCompletedOperation<TTable>(null, null);
                return Addressables.ResourceManager.CreateCompletedOperation(MatchAndCacheLabelTables(op.Result, tableReference, locale), null);
            });
        }

        private TTable MatchAndCacheLabelTables(IList<TTable> tables, TableReference tableReference, Locale locale)
        {
            if (tables == null)
                return null;
            string code = GetLocaleCodeKey(locale);
            TTable matched = null;
            for (int i = 0; i < tables.Count; i++)
            {
                var t = tables[i];
                if (t == null)
                    continue;
                PostprocessAndAliasTable(t, code);
                if (matched == null)
                {
                    if (tableReference.ReferenceType == TableReference.Type.Guid)
                    {
                        if (t.SharedData != null && t.SharedData.TableCollectionNameGuid == tableReference.TableCollectionNameGuid)
                            matched = t;
                    }
                    else if (string.Equals(t.TableCollectionName, tableReference.TableCollectionName, StringComparison.Ordinal))
                    {
                        matched = t;
                    }
                }
            }
            return matched;
        }

        private void PostprocessAndAliasTable(TTable table, string localeCode)
        {
            if (table == null)
                return;
            bool alreadyCached = IsTableAlreadyCached(table, localeCode);
            if (!alreadyCached && m_CustomTablePostprocessor != null)
                m_CustomTablePostprocessor.PostprocessTable(table);
            AliasTableInCache(table, localeCode);
        }

        private void AliasTableInCache(TTable table, string localeCode)
        {
            if (table == null)
                return;
            if (m_TableCache == null)
                m_TableCache = new Dictionary<TableCacheKey, TTable>(TableCacheKeyComparer.Instance);
            if (!string.IsNullOrEmpty(table.TableCollectionName))
                m_TableCache[new TableCacheKey(table.TableCollectionName, localeCode)] = table;
            if (table.SharedData != null && table.SharedData.TableCollectionNameGuid != Guid.Empty)
                m_TableCache[new TableCacheKey(table.SharedData.TableCollectionNameGuid.ToString("N"), localeCode)] = table;
        }

        private bool IsTableAlreadyCached(TTable table, string localeCode)
        {
            if (m_TableCache == null || table == null)
                return false;
            if (!string.IsNullOrEmpty(table.TableCollectionName) &&
                m_TableCache.ContainsKey(new TableCacheKey(table.TableCollectionName, localeCode)))
                return true;
            if (table.SharedData != null && table.SharedData.TableCollectionNameGuid != Guid.Empty &&
                m_TableCache.ContainsKey(new TableCacheKey(table.SharedData.TableCollectionNameGuid.ToString("N"), localeCode)))
                return true;
            return false;
        }

        private void CacheTable(TableCacheKey key, TTable table, AsyncOperationHandle<TTable> handle)
        {
            bool alreadyCached = (m_TableCache != null && m_TableCache.ContainsKey(key)) ||
                                 IsTableAlreadyCached(table, key.LocaleCode);
            if (!alreadyCached && m_CustomTablePostprocessor != null)
                m_CustomTablePostprocessor.PostprocessTable(table);
            if (m_TableCache == null)
                m_TableCache = new Dictionary<TableCacheKey, TTable>(TableCacheKeyComparer.Instance);
            if (m_TableHandles == null)
                m_TableHandles = new Dictionary<TableCacheKey, AsyncOperationHandle<TTable>>(TableCacheKeyComparer.Instance);
            m_TableCache[key] = table;
            AliasTableInCache(table, key.LocaleCode);
            m_TableHandles[key] = handle;
        }

        public virtual TTable GetTable(TableReference tableReference, Locale locale = null)
        {
            var handle = GetTableAsync(tableReference, locale);
            return handle.IsDone ? handle.Result : handle.WaitForCompletion();
        }

        public virtual AsyncOperationHandle<IList<TTable>> GetAllTables(Locale locale = null)
        {
            locale = ResolveLocale(locale);
            var list = new List<TTable>();
            if (m_TableCache != null && locale != null)
            {
                string code = GetLocaleCodeKey(locale);
                foreach (var kv in m_TableCache)
                {
                    if (string.Equals(kv.Key.LocaleCode, code, StringComparison.OrdinalIgnoreCase) &&
                        kv.Value != null && !list.Contains(kv.Value))
                        list.Add(kv.Value);
                }
            }
            return Addressables.ResourceManager.CreateCompletedOperation<IList<TTable>>(list, null);
        }

        protected bool ShouldUseFallback(FallbackBehavior fallbackBehavior)
        {
            switch (fallbackBehavior)
            {
                case FallbackBehavior.UseFallback:
                    return true;
                case FallbackBehavior.DontUseFallback:
                    return false;
                default:
                    return m_UseFallback;
            }
        }

        private static List<Locale> BuildFallbackChain(Locale primaryLocale)
        {
            var chain = new List<Locale>();
            if (primaryLocale == null)
                return chain;

            var visited = new HashSet<Locale> { primaryLocale };
            var queue = new Queue<Locale>();
            EnqueueFallbacks(primaryLocale, visited, queue);

            while (queue.Count > 0)
            {
                var fb = queue.Dequeue();
                chain.Add(fb);
                EnqueueFallbacks(fb, visited, queue);
            }

            var projLocale = LocalizationSettings.ProjectLocale;
            if (projLocale != null && visited.Add(projLocale))
                chain.Add(projLocale);

            return chain;
        }

        public virtual TableEntryResult GetTableEntry(
            TableReference tableReference,
            TableEntryReference tableEntryReference,
            Locale locale = null,
            FallbackBehavior fallbackBehavior = FallbackBehavior.UseProjectSettings)
        {
            if (tableReference.ReferenceType == TableReference.Type.Empty)
                tableReference = DefaultTable;
            tableReference.Validate();
            tableEntryReference.Validate();

            locale = ResolveLocale(locale);
            TTable primaryTable = locale != null ? GetTable(tableReference, locale) : null;
            TEntry entry = primaryTable != null ? primaryTable.GetEntryFromReference(tableEntryReference) : null;

            if (IsValidEntry(entry))
                return new TableEntryResult(primaryTable, entry);

            if (ShouldUseFallback(fallbackBehavior) && locale != null)
            {
                var chain = BuildFallbackChain(locale);
                for (int i = 0; i < chain.Count; i++)
                {
                    var fbTable = GetTable(tableReference, chain[i]);
                    var fbEntry = fbTable != null ? fbTable.GetEntryFromReference(tableEntryReference) : null;
                    if (IsValidEntry(fbEntry))
                        return new TableEntryResult(fbTable, fbEntry);
                }
            }

            return new TableEntryResult(primaryTable, entry);
        }

        private static void EnqueueFallbacks(Locale locale, HashSet<Locale> visited, Queue<Locale> queue)
        {
            foreach (var fb in locale.GetFallbacks())
            {
                if (fb != null && visited.Add(fb))
                    queue.Enqueue(fb);
            }
        }

        private static bool IsValidEntry(TEntry entry)
        {
            return entry != null && !string.IsNullOrEmpty(entry.LocalizedValue);
        }

        public virtual AsyncOperationHandle<TableEntryResult> GetTableEntryAsync(
            TableReference tableReference,
            TableEntryReference tableEntryReference,
            Locale locale = null,
            FallbackBehavior fallbackBehavior = FallbackBehavior.UseProjectSettings)
        {
            if (tableReference.ReferenceType == TableReference.Type.Empty)
                tableReference = DefaultTable;
            tableReference.Validate();
            tableEntryReference.Validate();

            if (locale == null)
            {
                locale = ResolveLocaleIfReady(null);
                if (locale == null)
                {
                    var localeOp = LocalizationSettings.SelectedLocaleAsync;
                    if (localeOp.IsValid() && !localeOp.IsDone)
                    {
                        var capturedTable = tableReference;
                        var capturedEntry = tableEntryReference;
                        return Addressables.ResourceManager.CreateChainOperation(localeOp, op =>
                            op.Result != null
                                ? GetTableEntryAsync(capturedTable, capturedEntry, op.Result, fallbackBehavior)
                                : Addressables.ResourceManager.CreateCompletedOperation(new TableEntryResult(null, null), null));
                    }
                    locale = localeOp.IsValid() ? localeOp.Result : null;
                }
            }
            if (locale == null)
                return Addressables.ResourceManager.CreateCompletedOperation(new TableEntryResult(null, null), null);

            var primaryOp = GetTableAsync(tableReference, locale);
            if (primaryOp.IsDone)
            {
                return ResolveEntryAfterPrimaryAsync(primaryOp.Result, tableReference, tableEntryReference, locale, fallbackBehavior);
            }

            return Addressables.ResourceManager.CreateChainOperation(primaryOp, h =>
                ResolveEntryAfterPrimaryAsync(h.Result, tableReference, tableEntryReference, locale, fallbackBehavior));
        }

        private AsyncOperationHandle<TableEntryResult> ResolveEntryAfterPrimaryAsync(
            TTable primaryTable,
            TableReference tableReference,
            TableEntryReference tableEntryReference,
            Locale primaryLocale,
            FallbackBehavior fallbackBehavior)
        {
            TEntry entry = primaryTable != null ? primaryTable.GetEntryFromReference(tableEntryReference) : null;
            if (IsValidEntry(entry) || !ShouldUseFallback(fallbackBehavior))
                return Addressables.ResourceManager.CreateCompletedOperation(new TableEntryResult(primaryTable, entry), null);

            var chain = BuildFallbackChain(primaryLocale);
            return ResolveFallbackChainAsync(primaryTable, entry, tableReference, tableEntryReference, chain, 0);
        }

        private AsyncOperationHandle<TableEntryResult> ResolveFallbackChainAsync(
            TTable primaryTable,
            TEntry primaryEntry,
            TableReference tableReference,
            TableEntryReference tableEntryReference,
            List<Locale> chain,
            int index)
        {
            while (index < chain.Count)
            {
                var fbOp = GetTableAsync(tableReference, chain[index]);
                if (fbOp.IsDone)
                {
                    var fbTable = fbOp.Result;
                    var fbEntry = fbTable != null ? fbTable.GetEntryFromReference(tableEntryReference) : null;
                    if (IsValidEntry(fbEntry))
                        return Addressables.ResourceManager.CreateCompletedOperation(new TableEntryResult(fbTable, fbEntry), null);
                    index++;
                }
                else
                {
                    int nextIdx = index + 1;
                    return Addressables.ResourceManager.CreateChainOperation(fbOp, h =>
                    {
                        var fbTable = h.Result;
                        var fbEntry = fbTable != null ? fbTable.GetEntryFromReference(tableEntryReference) : null;
                        if (IsValidEntry(fbEntry))
                            return Addressables.ResourceManager.CreateCompletedOperation(new TableEntryResult(fbTable, fbEntry), null);
                        return ResolveFallbackChainAsync(primaryTable, primaryEntry, tableReference, tableEntryReference, chain, nextIdx);
                    });
                }
            }

            return Addressables.ResourceManager.CreateCompletedOperation(new TableEntryResult(primaryTable, primaryEntry), null);
        }

        public AsyncOperationHandle PreloadTables(TableReference tableReference, Locale locale = null)
        {
            return GetTableAsync(tableReference, locale);
        }

        internal AsyncOperationHandle PreloadLocaleTables(Locale locale)
        {
            if (locale == null)
                return default;

            List<AsyncOperationHandle> pending = null;

            if (DefaultTable.ReferenceType != TableReference.Type.Empty)
            {
                var defOp = GetTableAsync(DefaultTable, locale);
                if (defOp.IsValid() && !defOp.IsDone)
                {
                    pending = new List<AsyncOperationHandle> { defOp };
                }
            }

            if (m_CustomTableProvider == null)
            {
                var labelOp = PreloadLabeledLocaleTables(locale);
                if (labelOp.IsValid() && !labelOp.IsDone)
                {
                    if (pending == null)
                        pending = new List<AsyncOperationHandle>();
                    pending.Add(labelOp);
                }
            }

            if (pending == null || pending.Count == 0)
                return default;
            if (pending.Count == 1)
                return pending[0];
            return Addressables.ResourceManager.CreateGenericGroupOperation(pending);
        }

        private AsyncOperationHandle PreloadLabeledLocaleTables(Locale locale)
        {
            int resetGen = m_ResetGeneration;
            if (!HasAnyResourceLocator())
            {
                var initOp = Addressables.InitializeAsync();
                if (!initOp.IsDone)
                {
                    var capturedLocale = locale;
                    return Addressables.ResourceManager.CreateChainOperation(initOp, _ =>
                        resetGen != m_ResetGeneration
                            ? Addressables.ResourceManager.CreateCompletedOperation<IList<TTable>>(null, null)
                            : StartPreloadLabeledLocaleTables(capturedLocale, resetGen));
                }
            }
            return StartPreloadLabeledLocaleTables(locale, resetGen);
        }

        private AsyncOperationHandle<IList<TTable>> StartPreloadLabeledLocaleTables(Locale locale, int resetGen)
        {
            if (resetGen != m_ResetGeneration)
                return Addressables.ResourceManager.CreateCompletedOperation<IList<TTable>>(null, null);

            var preloadLocs = CollectPreloadLocations(locale);
            if (preloadLocs == null || preloadLocs.Count == 0)
                return Addressables.ResourceManager.CreateCompletedOperation<IList<TTable>>(null, null);

            var groupOp = Addressables.LoadAssetsAsync<TTable>(preloadLocs, null);
            TrackAuxHandle(groupOp);
            string code = GetLocaleCodeKey(locale);
            if (groupOp.IsDone)
            {
                if (resetGen == m_ResetGeneration)
                    CachePreloadedTables(groupOp.Result, code);
            }
            else
            {
                groupOp.Completed += op =>
                {
                    if (resetGen != m_ResetGeneration)
                        return;
                    CachePreloadedTables(op.Result, code);
                };
            }
            return groupOp;
        }

        private void CachePreloadedTables(IList<TTable> tables, string localeCode)
        {
            if (tables == null)
                return;
            for (int i = 0; i < tables.Count; i++)
                PostprocessAndAliasTable(tables[i], localeCode);
        }

        public AsyncOperationHandle PreloadTables(IList<TableReference> tableReferences, Locale locale = null)
        {
            if (tableReferences == null || tableReferences.Count == 0)
                return Addressables.ResourceManager.CreateCompletedOperation<object>(null, null);

            List<AsyncOperationHandle> pending = null;
            for (int i = 0; i < tableReferences.Count; i++)
            {
                if (tableReferences[i].ReferenceType == TableReference.Type.Empty)
                    continue;
                var op = GetTableAsync(tableReferences[i], locale);
                if (op.IsValid() && !op.IsDone)
                {
                    if (pending == null)
                        pending = new List<AsyncOperationHandle>();
                    pending.Add(op);
                }
            }

            if (pending != null && pending.Count > 0)
                return Addressables.ResourceManager.CreateGenericGroupOperation(pending);

            return Addressables.ResourceManager.CreateCompletedOperation<object>(null, null);
        }

        public virtual void OnLocaleChanged(Locale locale) { }

        public void ReleaseTable(TableReference tableReference, Locale locale = null)
        {
            if (m_TableCache == null && m_TableHandles == null)
                return;
            locale = ResolveLocale(locale);
            string localeCode = GetLocaleCodeKey(locale);
            var key = new TableCacheKey(GetTableCacheKeyString(tableReference), localeCode);
            if (m_TableCache != null && m_TableCache.TryGetValue(key, out var cachedTable))
            {
                m_TableCache.Remove(key);
                if (cachedTable != null)
                {
                    if (!string.IsNullOrEmpty(cachedTable.TableCollectionName))
                        m_TableCache.Remove(new TableCacheKey(cachedTable.TableCollectionName, localeCode));
                    if (cachedTable.SharedData != null && cachedTable.SharedData.TableCollectionNameGuid != Guid.Empty)
                        m_TableCache.Remove(new TableCacheKey(cachedTable.SharedData.TableCollectionNameGuid.ToString("N"), localeCode));
                }
            }
            if (m_TableHandles != null && m_TableHandles.TryGetValue(key, out var handle))
            {
                m_TableHandles.Remove(key);
                if (handle.IsValid())
                    Addressables.Release(handle);
            }
        }

        public void ReleaseAllTables(Locale locale = null)
        {
            if (locale == null)
            {
                m_ResetGeneration++;
                if (m_TableCache == null && m_TableHandles == null && m_AuxHandles == null)
                    return;
                if (m_TableHandles != null)
                {
                    foreach (var kv in m_TableHandles)
                    {
                        if (kv.Value.IsValid())
                            Addressables.Release(kv.Value);
                    }
                    m_TableHandles.Clear();
                }
                if (m_AuxHandles != null)
                {
                    for (int i = 0; i < m_AuxHandles.Count; i++)
                    {
                        if (m_AuxHandles[i].IsValid())
                            Addressables.Release(m_AuxHandles[i]);
                    }
                    m_AuxHandles.Clear();
                }
                m_TableCache?.Clear();
                return;
            }

            if (m_TableCache == null && m_TableHandles == null)
                return;

            string code = GetLocaleCodeKey(locale);
            var toRemove = new List<TableCacheKey>();
            if (m_TableCache != null)
            {
                foreach (var kv in m_TableCache)
                {
                    if (string.Equals(kv.Key.LocaleCode, code, StringComparison.OrdinalIgnoreCase))
                        toRemove.Add(kv.Key);
                }
            }
            if (m_TableHandles != null)
            {
                foreach (var kv in m_TableHandles)
                {
                    if (string.Equals(kv.Key.LocaleCode, code, StringComparison.OrdinalIgnoreCase) && !toRemove.Contains(kv.Key))
                        toRemove.Add(kv.Key);
                }
            }
            for (int i = 0; i < toRemove.Count; i++)
            {
                var k = toRemove[i];
                m_TableCache?.Remove(k);
                if (m_TableHandles != null && m_TableHandles.TryGetValue(k, out var handle))
                {
                    m_TableHandles.Remove(k);
                    if (handle.IsValid())
                        Addressables.Release(handle);
                }
            }
        }

        public void ResetState()
        {
            ReleaseAllTables();
        }

        void IDisposable.Dispose()
        {
            ResetState();
        }
    }
}
