// Copyright (c) Unbound Contributors. Licensed under the MIT License.
using System;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.AddressableAssets.ResourceLocators;
using UnityEngine.Localization;
using UnityEngine.Localization.Components;
using UnityEngine.Localization.Metadata;
using UnityEngine.Localization.Settings;
using UnityEngine.Localization.SmartFormat.Core.Formatting;
using UnityEngine.Localization.SmartFormat.Core.Settings;
using UnityEngine.Localization.SmartFormat.PersistentVariables;
using UnityEngine.Localization.Tables;
using UnityEngine.ResourceManagement;
using UnityEngine.ResourceManagement.AsyncOperations;
using UnityEngine.ResourceManagement.ResourceLocations;
using UnityEngine.ResourceManagement.ResourceProviders;
using UnityEngine.TestTools;

namespace UnityEngine.Localization.RegressionTests
{
    public class PreloadAndLocalizeStringEventRegressionTests
    {
        private sealed class InMemoryResourceProvider : ResourceProviderBase
        {
            private readonly Dictionary<string, Object> m_Assets = new Dictionary<string, Object>(StringComparer.Ordinal);
            public override string ProviderId => "Unbound.Localization.RegressionTests.InMemoryResourceProvider";

            public void Register(string internalId, Object asset) => m_Assets[internalId] = asset;

            public override bool CanProvide(Type t, IResourceLocation location)
            {
                return location != null && string.Equals(location.ProviderId, ProviderId, StringComparison.Ordinal);
            }

            public override void Provide(ProvideHandle provideHandle)
            {
                if (provideHandle.Location != null &&
                    m_Assets.TryGetValue(provideHandle.Location.InternalId, out var asset) &&
                    (provideHandle.Type == null || provideHandle.Type.IsInstanceOfType(asset)))
                {
                    provideHandle.Complete(asset, true, null);
                }
                else
                {
                    provideHandle.Complete<Object>(null, false, new InvalidKeyException(provideHandle.Location?.PrimaryKey));
                }
            }
        }

        private sealed class MockResourceLocator : IResourceLocator
        {
            private readonly Dictionary<object, List<IResourceLocation>> m_Locations = new Dictionary<object, List<IResourceLocation>>();
            private readonly bool m_IgnoreTypeFilter;

            public string LocatorId { get; }
            public IEnumerable<object> Keys => m_Locations.Keys;
            public IEnumerable<IResourceLocation> AllLocations
            {
                get
                {
                    foreach (var kv in m_Locations)
                    {
                        for (int i = 0; i < kv.Value.Count; i++)
                            yield return kv.Value[i];
                    }
                }
            }

            public MockResourceLocator(string locatorId, bool ignoreTypeFilter = false)
            {
                LocatorId = locatorId;
                m_IgnoreTypeFilter = ignoreTypeFilter;
            }

            public void Add(object key, IResourceLocation location)
            {
                if (!m_Locations.TryGetValue(key, out var list))
                {
                    list = new List<IResourceLocation>();
                    m_Locations[key] = list;
                }
                list.Add(location);
            }

            public bool Locate(object key, Type type, out IList<IResourceLocation> locations)
            {
                locations = null;
                if (key == null || !m_Locations.TryGetValue(key, out var all) || all.Count == 0)
                    return false;

                if (m_IgnoreTypeFilter || type == null || type == typeof(Object))
                {
                    locations = new List<IResourceLocation>(all);
                    return true;
                }

                var filtered = new List<IResourceLocation>();
                for (int i = 0; i < all.Count; i++)
                {
                    var loc = all[i];
                    if (loc != null && (loc.ResourceType == null || type.IsAssignableFrom(loc.ResourceType)))
                        filtered.Add(loc);
                }

                if (filtered.Count == 0)
                    return false;

                locations = filtered;
                return true;
            }
        }

        private sealed class DeferredTableOperation<TTable> : AsyncOperationBase<TTable>
            where TTable : LocalizationTable
        {
            private readonly TTable m_PendingResult;
            private bool m_Completed;

            public DeferredTableOperation(TTable result)
            {
                m_PendingResult = result;
            }

            protected override void Execute()
            {
            }

            public void FinishNow()
            {
                if (m_Completed)
                    return;
                m_Completed = true;
                Complete(m_PendingResult, true, (Exception)null);
            }

            protected override bool InvokeWaitForCompletion()
            {
                FinishNow();
                return true;
            }
        }

        private sealed class DeferredTableProvider : ITableProvider
        {
            private readonly Dictionary<string, LocalizationTable> m_Tables = new Dictionary<string, LocalizationTable>(StringComparer.Ordinal);
            private readonly List<Action> m_PendingCompletions = new List<Action>();

            public void Register(string tableName, Locale locale, LocalizationTable table)
            {
                m_Tables[$"{tableName}_{locale.Identifier.Code}"] = table;
            }

            public int PendingCount => m_PendingCompletions.Count;

            public void CompleteAt(int index)
            {
                var action = m_PendingCompletions[index];
                action?.Invoke();
            }

            public void CompleteAll()
            {
                for (int i = 0; i < m_PendingCompletions.Count; i++)
                    m_PendingCompletions[i]?.Invoke();
                m_PendingCompletions.Clear();
            }

            public AsyncOperationHandle<TTable> ProvideTableAsync<TTable>(string tableCollectionName, Locale locale)
                where TTable : LocalizationTable
            {
                string key = $"{tableCollectionName}_{locale.Identifier.Code}";
                m_Tables.TryGetValue(key, out var raw);
                var op = new DeferredTableOperation<TTable>(raw as TTable);
                var handle = Addressables.ResourceManager.StartOperation(op, default);
                m_PendingCompletions.Add(() => op.FinishNow());
                return handle;
            }
        }

        private sealed class SyncMemoryTableProvider : ITableProvider
        {
            private readonly Dictionary<string, LocalizationTable> m_Tables = new Dictionary<string, LocalizationTable>(StringComparer.Ordinal);

            public void Register(string tableName, Locale locale, LocalizationTable table)
            {
                m_Tables[$"{tableName}_{locale.Identifier.Code}"] = table;
            }

            public AsyncOperationHandle<TTable> ProvideTableAsync<TTable>(string tableCollectionName, Locale locale)
                where TTable : LocalizationTable
            {
                string key = $"{tableCollectionName}_{locale.Identifier.Code}";
                if (m_Tables.TryGetValue(key, out var raw) && raw is TTable typed)
                    return Addressables.ResourceManager.CreateCompletedOperation(typed, null);
                return Addressables.ResourceManager.CreateCompletedOperation<TTable>(null, null);
            }
        }

        private readonly List<Object> m_Created = new List<Object>();
        private readonly List<LocalizedString> m_TrackedStrings = new List<LocalizedString>();
        private readonly List<IResourceLocator> m_AddedLocators = new List<IResourceLocator>();
        private readonly List<IResourceProvider> m_AddedProviders = new List<IResourceProvider>();
        private LocalizationSettings m_PrevSettings;
        private Action<AsyncOperationHandle, Exception> m_PrevExceptionHandler;

        [SetUp]
        public void SetUp()
        {
            m_PrevSettings = LocalizationSettings.GetInstanceDontCreateDefault();
            m_PrevExceptionHandler = ResourceManager.ExceptionHandler;
        }

        [TearDown]
        public void TearDown()
        {
            for (int i = m_TrackedStrings.Count - 1; i >= 0; i--)
                m_TrackedStrings[i]?.ClearChangeHandler();
            m_TrackedStrings.Clear();

            ResourceManager.ExceptionHandler = m_PrevExceptionHandler;

            for (int i = m_AddedLocators.Count - 1; i >= 0; i--)
                Addressables.RemoveResourceLocator(m_AddedLocators[i]);
            m_AddedLocators.Clear();

            for (int i = m_AddedProviders.Count - 1; i >= 0; i--)
                Addressables.ResourceManager.ResourceProviders.Remove(m_AddedProviders[i]);
            m_AddedProviders.Clear();

            var cur = LocalizationSettings.GetInstanceDontCreateDefault();
            if (cur != null && !ReferenceEquals(cur, m_PrevSettings))
                cur.ResetState();
            LocalizationSettings.Instance = m_PrevSettings;

            for (int i = m_Created.Count - 1; i >= 0; i--)
            {
                if (m_Created[i] != null)
                    Object.DestroyImmediate(m_Created[i]);
            }
            m_Created.Clear();
        }

        private LocalizedString Track(LocalizedString ls)
        {
            if (ls != null)
                m_TrackedStrings.Add(ls);
            return ls;
        }

        private T Track<T>(T obj) where T : Object
        {
            if (obj != null)
                m_Created.Add(obj);
            return obj;
        }

        private void AddLocator(IResourceLocator locator)
        {
            m_AddedLocators.Add(locator);
            Addressables.AddResourceLocator(locator);
        }

        private void AddProvider(IResourceProvider provider)
        {
            m_AddedProviders.Add(provider);
            Addressables.ResourceManager.ResourceProviders.Add(provider);
        }

        private (Locale en, Locale fr, SharedTableData shared, StringTable enTable, StringTable frTable) CreateSampleTables()
        {
            var en = Track(Locale.CreateLocale("en"));
            var fr = Track(Locale.CreateLocale("fr"));
            fr.Metadata.AddMetadata(new FallbackLocale(en));

            var shared = Track(ScriptableObject.CreateInstance<SharedTableData>());
            shared.TableCollectionName = "MainTable";
            shared.AddKey("label_hold_to_play", 162541985821L);
            shared.AddKey("label_hold_to_decorate", 162541985809L);
            shared.AddKey("label_every_day", 162550374410L);

            var enTable = Track(ScriptableObject.CreateInstance<StringTable>());
            enTable.name = "MainTable_en";
            enTable.SharedData = shared;
            enTable.LocaleIdentifier = en.Identifier;
            enTable.AddEntry(162541985821L, "HOLD TO PLAY");
            enTable.AddEntry(162541985809L, "HOLD TO<br>DECORATE");
            var smartEn = enTable.AddEntry(162550374410L, "{0} EVERY DAY!");
            smartEn.IsSmart = true;

            var frTable = Track(ScriptableObject.CreateInstance<StringTable>());
            frTable.name = "MainTable_fr";
            frTable.SharedData = shared;
            frTable.LocaleIdentifier = fr.Identifier;
            frTable.AddEntry(162541985821L, "MAINTENIR POUR JOUER");
            frTable.AddEntry(162541985809L, "MAINTENIR POUR<br>DECORER");

            return (en, fr, shared, enTable, frTable);
        }

        private LocalizationSettings CreateSettings(Locale en, Locale fr, PreloadBehavior preloadBehavior, bool sync)
        {
            var settings = Track(ScriptableObject.CreateInstance<LocalizationSettings>());
            var locales = new LocalesProvider();
            locales.AddLocale(en);
            locales.AddLocale(fr);
            settings.SetAvailableLocales(locales);
            settings.GetStartupLocaleSelectors().Clear();
            settings.GetStartupLocaleSelectors().Add(new SpecificLocaleSelector { LocaleId = en.Identifier });
            LocalizationSettings.Instance = settings;
            LocalizationSettings.ProjectLocale = en;
            LocalizationSettings.PreloadBehavior = preloadBehavior;
            LocalizationSettings.InitializeSynchronously = sync;
            return settings;
        }

        [Test]
        public void Preload_StringTableOnlyDefaultTable_DoesNotThrowInvalidKeyExceptionForAssetTable()
        {
            var (en, fr, _, enTable, frTable) = CreateSampleTables();

            var provider = new InMemoryResourceProvider();
            provider.Register("mem://MainTable_en", enTable);
            provider.Register("mem://MainTable_fr", frTable);
            AddProvider(provider);

            var locator = new MockResourceLocator("loc_string_only");
            var enLoc = new ResourceLocationBase("MainTable_en", "mem://MainTable_en", provider.ProviderId, typeof(StringTable));
            var frLoc = new ResourceLocationBase("MainTable_fr", "mem://MainTable_fr", provider.ProviderId, typeof(StringTable));
            locator.Add("MainTable_en", enLoc);
            locator.Add("Locale-en", enLoc);
            locator.Add("MainTable_fr", frLoc);
            locator.Add("Locale-fr", frLoc);
            AddLocator(locator);

            var recordedExceptions = new List<Exception>();
            ResourceManager.ExceptionHandler = (_, ex) =>
            {
                if (ex != null)
                    recordedExceptions.Add(ex);
            };

            foreach (var behavior in new[]
            {
                PreloadBehavior.PreloadSelectedLocale,
                PreloadBehavior.PreloadSelectedLocaleAndFallbacks,
                PreloadBehavior.PreloadAllLocales
            })
            {
                var settings = CreateSettings(en, fr, behavior, sync: false);
                // Mirrors real-world projects where both databases default to "MainTable"
                // even though "MainTable" only exists as a StringTable (no AssetTable).
                settings.GetStringDatabase().DefaultTable = "MainTable";
                settings.GetAssetDatabase().DefaultTable = "MainTable";

                var initOp = LocalizationSettings.InitializationOperation;
                if (!initOp.IsDone)
                    initOp.WaitForCompletion();

                Assert.AreEqual(AsyncOperationStatus.Succeeded, initOp.Status, $"Init failed for {behavior}");
                Assert.AreEqual(0, recordedExceptions.Count,
                    $"Preload ({behavior}) must not throw InvalidKeyException when DefaultTable exists only as StringTable; got: " +
                    (recordedExceptions.Count > 0 ? recordedExceptions[0].ToString() : "none"));

                Assert.IsTrue(settings.GetStringDatabase().IsTableLoaded("MainTable", en),
                    $"StringTable MainTable_en should be preloaded for {behavior}");
                Assert.AreEqual("HOLD TO PLAY",
                    settings.GetStringDatabase().GetLocalizedString("MainTable", "label_hold_to_play", en));

                Assert.IsFalse(settings.GetAssetDatabase().IsTableLoaded("MainTable", en));
                var missingAssetTable = settings.GetAssetDatabase().GetTable("MainTable", en);
                Assert.IsNull(missingAssetTable);
                Assert.AreEqual(0, recordedExceptions.Count,
                    "Direct AssetDatabase.GetTable on a StringTable-only key must not throw InvalidKeyException");

                settings.ResetState();
            }
        }

        [Test]
        public void Preload_TypeMismatchedLocator_FiltersOutWrongTableTypeWithoutException()
        {
            var (en, fr, _, enTable, _) = CreateSampleTables();

            var provider = new InMemoryResourceProvider();
            provider.Register("mem://MainTable_en", enTable);
            AddProvider(provider);

            // Permissive locator that ignores the `type` argument and returns a StringTable location for AssetTable queries.
            var permissiveLocator = new MockResourceLocator("loc_permissive", ignoreTypeFilter: true);
            var enLoc = new ResourceLocationBase("MainTable_en", "mem://MainTable_en", provider.ProviderId, typeof(StringTable));
            permissiveLocator.Add("MainTable_en", enLoc);
            permissiveLocator.Add("Locale-en", enLoc);
            AddLocator(permissiveLocator);

            var recordedExceptions = new List<Exception>();
            ResourceManager.ExceptionHandler = (_, ex) =>
            {
                if (ex != null)
                    recordedExceptions.Add(ex);
            };

            var settings = CreateSettings(en, fr, PreloadBehavior.PreloadSelectedLocale, sync: true);
            settings.GetStringDatabase().DefaultTable = "MainTable";
            settings.GetAssetDatabase().DefaultTable = "MainTable";

            var initOp = LocalizationSettings.InitializationOperation;
            if (!initOp.IsDone)
                initOp.WaitForCompletion();

            Assert.AreEqual(0, recordedExceptions.Count,
                "Type-mismatched ResourceLocation must be filtered out before calling Addressables.LoadAssetAsync");
            Assert.IsTrue(settings.GetStringDatabase().IsTableLoaded("MainTable", en));
            Assert.IsNull(settings.GetAssetDatabase().GetTable("MainTable", en));
            Assert.AreEqual(0, recordedExceptions.Count);
        }

        [Test]
        public void Preload_Control_RealAssetTableAndPreloadLabelTablesStillPreloadCleanly()
        {
            var (en, fr, _, enTable, _) = CreateSampleTables();

            var iconsShared = Track(ScriptableObject.CreateInstance<SharedTableData>());
            iconsShared.TableCollectionName = "Icons";
            iconsShared.AddKey("logo", 10L);
            var iconsEn = Track(ScriptableObject.CreateInstance<AssetTable>());
            iconsEn.name = "Icons_en";
            iconsEn.SharedData = iconsShared;
            iconsEn.LocaleIdentifier = en.Identifier;

            var extraShared = Track(ScriptableObject.CreateInstance<SharedTableData>());
            extraShared.TableCollectionName = "PreloadTaggedAssets";
            extraShared.AddKey("badge", 20L);
            var extraEn = Track(ScriptableObject.CreateInstance<AssetTable>());
            extraEn.name = "PreloadTaggedAssets_en";
            extraEn.SharedData = extraShared;
            extraEn.LocaleIdentifier = en.Identifier;

            var provider = new InMemoryResourceProvider();
            provider.Register("mem://MainTable_en", enTable);
            provider.Register("mem://Icons_en", iconsEn);
            provider.Register("mem://PreloadTaggedAssets_en", extraEn);
            AddProvider(provider);

            var locator = new MockResourceLocator("loc_mixed");
            var strLoc = new ResourceLocationBase("MainTable_en", "mem://MainTable_en", provider.ProviderId, typeof(StringTable));
            var iconsLoc = new ResourceLocationBase("Icons_en", "mem://Icons_en", provider.ProviderId, typeof(AssetTable));
            var extraLoc = new ResourceLocationBase("PreloadTaggedAssets_en", "mem://PreloadTaggedAssets_en", provider.ProviderId, typeof(AssetTable));
            locator.Add("MainTable_en", strLoc);
            locator.Add("Locale-en", strLoc);
            locator.Add("Icons_en", iconsLoc);
            locator.Add("Locale-en", iconsLoc);
            locator.Add("PreloadTaggedAssets_en", extraLoc);
            locator.Add("Locale-en", extraLoc);
            locator.Add("Preload", extraLoc);
            AddLocator(locator);

            var recordedExceptions = new List<Exception>();
            ResourceManager.ExceptionHandler = (_, ex) =>
            {
                if (ex != null)
                    recordedExceptions.Add(ex);
            };

            var settings = CreateSettings(en, fr, PreloadBehavior.PreloadSelectedLocaleAndFallbacks, sync: false);
            settings.GetStringDatabase().DefaultTable = "MainTable";
            settings.GetAssetDatabase().DefaultTable = "Icons";

            var initOp = LocalizationSettings.InitializationOperation;
            if (!initOp.IsDone)
                initOp.WaitForCompletion();

            Assert.AreEqual(0, recordedExceptions.Count);
            Assert.IsTrue(settings.GetStringDatabase().IsTableLoaded("MainTable", en));
            Assert.IsTrue(settings.GetAssetDatabase().IsTableLoaded("Icons", en),
                "Control: real AssetTable default table MUST still preload");
            Assert.AreSame(iconsEn, settings.GetAssetDatabase().GetTable("Icons", en));
            Assert.IsTrue(settings.GetAssetDatabase().IsTableLoaded("PreloadTaggedAssets", en),
                "Control: AssetTable tagged with both 'Preload' and 'Locale-en' labels should preload cleanly");
            Assert.AreSame(extraEn, settings.GetAssetDatabase().GetTable("PreloadTaggedAssets", en));
        }

        [Test]
        public void LocalizeStringEvent_KeyAndKeyId_InactiveSetReference_Reassignment_AndLocaleSwitch()
        {
            var (en, fr, shared, enTable, frTable) = CreateSampleTables();
            var settings = CreateSettings(en, fr, PreloadBehavior.NoPreloading, sync: true);
            var tableProvider = new SyncMemoryTableProvider();
            tableProvider.Register("MainTable", en, enTable);
            tableProvider.Register("MainTable", fr, frTable);
            settings.GetStringDatabase().TableProvider = tableProvider;
            settings.SetSelectedLocale(en);

            // 1. Key-based reference deserialized with KeyId=0, Key="label_hold_to_play"
            var go = Track(new GameObject("BannerLabel"));
            go.SetActive(false);
            var lse = go.AddComponent<LocalizeStringEvent>();
            var received = new List<string>();
            lse.OnUpdateString.AddListener(s => received.Add(s));

            var keyRef = JsonUtility.FromJson<LocalizedString>(
                "{\"m_TableReference\":{\"m_TableCollectionName\":\"MainTable\"}," +
                "\"m_TableEntryReference\":{\"m_KeyId\":0,\"m_Key\":\"label_hold_to_play\"}," +
                "\"m_WaitForCompletion\":true}");
            lse.StringReference = keyRef;

            // Inactive GameObject must not push yet; enabling pushes immediately
            Assert.AreEqual(0, received.Count);
            go.SetActive(true);
            Assert.AreEqual(1, received.Count);
            Assert.AreEqual("HOLD TO PLAY", received[received.Count - 1]);

            // 2. Locale switch pushes translated value
            LocalizationSettings.SelectedLocale = fr;
            Assert.AreEqual("MAINTENIR POUR JOUER", received[received.Count - 1]);
            LocalizationSettings.SelectedLocale = en;
            Assert.AreEqual("HOLD TO PLAY", received[received.Count - 1]);

            // 3. Inactive SetReference followed by SetActive(true) (GameplayRoomUI hold_to_decorate pattern)
            go.SetActive(false);
            int beforeInactiveSet = received.Count;
            lse.StringReference.SetReference("MainTable", "label_hold_to_decorate");
            Assert.AreEqual(beforeInactiveSet, received.Count);
            go.SetActive(true);
            Assert.AreEqual("HOLD TO<br>DECORATE", received[received.Count - 1]);

            // 4. KeyId + GUID TableReference reassignment while active
            lse.StringReference = new LocalizedString((TableReference)shared.TableCollectionNameGuid, 162541985821L);
            Assert.AreEqual("HOLD TO PLAY", received[received.Count - 1]);
        }

        [Test]
        public void LocalizedString_DeferredAsyncLoad_TracksHandle_RejectsConcurrentRefresh_AndGuardsStaleCompletion()
        {
            var (en, fr, _, enTable, frTable) = CreateSampleTables();
            var settings = CreateSettings(en, fr, PreloadBehavior.NoPreloading, sync: false);
            var deferred = new DeferredTableProvider();
            deferred.Register("MainTable", en, enTable);
            deferred.Register("MainTable", fr, frTable);
            settings.GetStringDatabase().TableProvider = deferred;
            settings.SetSelectedLocale(en);

            // Async path (WaitForCompletion == false)
            var ls = Track(new LocalizedString("MainTable", "label_hold_to_play") { WaitForCompletion = false });
            var received = new List<string>();
            ls.StringChanged += s => received.Add(s);

            Assert.AreEqual(0, received.Count, "Async load with WaitForCompletion=false must not fire before table finishes loading");
            Assert.IsTrue(ls.CurrentLoadingOperationHandle.IsValid(),
                "CurrentLoadingOperationHandle must expose the in-flight async load handle");
            Assert.IsFalse(ls.CurrentLoadingOperationHandle.IsDone);

            // Unity 1.5 contract: RefreshString returns false while an async loading operation is still executing
            Assert.IsFalse(ls.RefreshString(),
                "RefreshString() must return false when CurrentLoadingOperationHandle is still executing");

            // Now complete the deferred table load -> callback fires cleanly
            deferred.CompleteAt(0);
            Assert.AreEqual(1, received.Count);
            Assert.AreEqual("HOLD TO PLAY", received[0]);
            Assert.IsTrue(ls.CurrentLoadingOperationHandle.IsDone);

            // Stale completion guard: release cache, start deferred en load (index 1), then switch locale to fr (index 2).
            // Complete fr FIRST, then complete stale en -> stale en must NOT overwrite fr.
            settings.GetStringDatabase().ReleaseAllTables();
            Assert.IsTrue(ls.RefreshString());
            int staleIndex = deferred.PendingCount - 1;
            settings.SetSelectedLocale(fr);
            int latestIndex = deferred.PendingCount - 1;
            Assert.Greater(latestIndex, staleIndex);

            deferred.CompleteAt(latestIndex);
            Assert.AreEqual("MAINTENIR POUR JOUER", received[received.Count - 1]);
            int countAfterLatest = received.Count;

            deferred.CompleteAt(staleIndex);
            Assert.AreEqual(countAfterLatest, received.Count, "Stale deferred completion must not overwrite newer locale/reference");
            Assert.AreEqual("MAINTENIR POUR JOUER", received[received.Count - 1]);

            // Control: WaitForCompletion == true completes synchronously immediately
            settings.GetStringDatabase().ReleaseAllTables();
            settings.SetSelectedLocale(en);
            var syncLs = Track(new LocalizedString("MainTable", "label_hold_to_decorate") { WaitForCompletion = true });
            string syncResult = null;
            syncLs.StringChanged += s => syncResult = s;
            Assert.AreEqual("HOLD TO<br>DECORATE", syncResult);
        }

        [Test]
        public void LocalizedString_SmartStringMissingSelector_SetReferenceDoesNotAbortCaller_WhileDirectGetThrows()
        {
            var (en, fr, _, enTable, _) = CreateSampleTables();
            var namedMissing = enTable.AddEntry("label_named_missing", "{missing_var} EVERY DAY!");
            namedMissing.IsSmart = true;

            var settings = CreateSettings(en, fr, PreloadBehavior.NoPreloading, sync: true);
            var tableProvider = new SyncMemoryTableProvider();
            tableProvider.Register("MainTable", en, enTable);
            settings.GetStringDatabase().TableProvider = tableProvider;
            settings.GetStringDatabase().SmartFormatter.Settings.FormatErrorAction = ErrorAction.ThrowError;
            settings.SetSelectedLocale(en);

            // Control 1: positional {0} Smart String with no arguments/local vars evaluates index 0 to empty string
            // (matching Unity Localization 1.5), allowing OnUpdateString listeners to bind local variable "0" and refresh.
            var lsPositional = Track(new LocalizedString());
            string positionalLatest = null;
            bool boundParam = false;
            lsPositional.StringChanged += s =>
            {
                positionalLatest = s;
                if (!boundParam)
                {
                    boundParam = true;
                    lsPositional.Add("0", new IntVariable { Value = 500 });
                    lsPositional.RefreshString();
                }
            };
            Assert.DoesNotThrow(() => lsPositional.SetReference("MainTable", "label_every_day"));
            Assert.AreEqual("500 EVERY DAY!", positionalLatest);

            // Control 2: direct GetLocalizedString with unknown named selector MUST still throw FormattingException
            // when FormatErrorAction == ThrowError.
            var direct = new LocalizedString("MainTable", "label_named_missing");
            Assert.Throws<FormattingException>(() => direct.GetLocalizedString());

            // Control 3: SetReference on a subscribed LocalizedString with unknown named selector logs FormattingException
            // without aborting the caller synchronously; once local variable is added and refreshed, it formats cleanly.
            var ls = Track(new LocalizedString());
            string latest = null;
            ls.StringChanged += s => latest = s;

            LogAssert.Expect(LogType.Exception, new System.Text.RegularExpressions.Regex("FormattingException"));
            bool reachedAfterSetReference = false;
            Assert.DoesNotThrow(() =>
            {
                ls.SetReference("MainTable", "label_named_missing");
                reachedAfterSetReference = true;
            });
            Assert.IsTrue(reachedAfterSetReference);
            Assert.IsNull(latest);

            ls.Add("missing_var", new IntVariable { Value = 500 });
            Assert.IsTrue(ls.RefreshString());
            Assert.AreEqual("500 EVERY DAY!", latest);
        }

        private sealed class CountingPostprocessor : ITablePostprocessor
        {
            public int CallCount;
            public void PostprocessTable(LocalizationTable table)
            {
                if (table != null)
                    CallCount++;
            }
        }

        private sealed class DeferredResourceProvider : ResourceProviderBase
        {
            private readonly Dictionary<string, Object> m_Assets = new Dictionary<string, Object>(StringComparer.Ordinal);
            private readonly List<Action> m_Pending = new List<Action>();

            public void Register(string internalId, Object asset) => m_Assets[internalId] = asset;
            public int PendingCount => m_Pending.Count;

            public void CompleteAt(int index)
            {
                var act = m_Pending[index];
                act?.Invoke();
            }

            public override bool CanProvide(Type t, IResourceLocation location)
            {
                return location != null && location.ProviderId == ProviderId;
            }

            public override void Provide(ProvideHandle provideHandle)
            {
                string id = provideHandle.Location?.InternalId ?? string.Empty;
                m_Assets.TryGetValue(id, out var asset);
                m_Pending.Add(() => provideHandle.Complete(asset, asset != null, null));
            }
        }

        [Test]
        public void Preload_EmptyDefaultTable_ReleaseAllTablesClearsAuxHandlesAndGuardsAsyncReset()
        {
            var (en, fr, _, enTable, _) = CreateSampleTables();
            var deferredProvider = new DeferredResourceProvider();
            AddProvider(deferredProvider);
            deferredProvider.Register("mem://PreloadOnly_en", enTable);

            var loc = new ResourceLocationBase("PreloadOnly_en", "mem://PreloadOnly_en", deferredProvider.ProviderId, typeof(StringTable));
            var locator = new MockResourceLocator("empty-default-aux-locator");
            locator.Add("Preload", loc);
            locator.Add("Locale-en", loc);
            AddLocator(locator);

            var settings = CreateSettings(en, fr, PreloadBehavior.PreloadSelectedLocale, sync: false);
            settings.GetStringDatabase().DefaultTable = default;
            settings.GetAssetDatabase().DefaultTable = default;

            var initOp = settings.GetInitializationOperation();
            Assert.Greater(deferredProvider.PendingCount, 0, "Deferred labeled preload should be pending");

            // Reset/ReleaseAllTables while m_TableCache and m_TableHandles are still null
            settings.GetStringDatabase().ReleaseAllTables();

            // Completing the stale deferred load must NOT repopulate cache after reset
            for (int i = 0; i < deferredProvider.PendingCount; i++)
                deferredProvider.CompleteAt(i);

            var cachedAfterReset = settings.GetStringDatabase().GetAllTables(en).WaitForCompletion();
            Assert.AreEqual(0, cachedAfterReset.Count, "Stale async preload must not repopulate cache after ReleaseAllTables()");
            Assert.IsTrue(initOp.IsDone || initOp.IsValid());
        }

        [Test]
        public void Preload_AsyncDefaultAndLabeledOverlap_PostprocessesTableOnlyOnce()
        {
            var (en, fr, _, enTable, _) = CreateSampleTables();
            var deferredProvider = new DeferredResourceProvider();
            AddProvider(deferredProvider);
            deferredProvider.Register("mem://MainTable_en_default", enTable);
            deferredProvider.Register("mem://MainTable_en_label", enTable);

            var locDefault = new ResourceLocationBase("MainTable_en", "mem://MainTable_en_default", deferredProvider.ProviderId, typeof(StringTable));
            var locLabel = new ResourceLocationBase("MainTable_en_preload", "mem://MainTable_en_label", deferredProvider.ProviderId, typeof(StringTable));
            var locator = new MockResourceLocator("overlap-postprocess-locator");
            locator.Add("MainTable_en", locDefault);
            locator.Add("Preload", locLabel);
            locator.Add("Locale-en", locLabel);
            AddLocator(locator);

            var settings = CreateSettings(en, fr, PreloadBehavior.PreloadSelectedLocale, sync: false);
            settings.GetStringDatabase().DefaultTable = (TableReference)"MainTable";
            settings.GetAssetDatabase().DefaultTable = default;
            var postprocessor = new CountingPostprocessor();
            settings.GetStringDatabase().TablePostprocessor = postprocessor;

            var initOp = settings.GetInitializationOperation();
            Assert.AreEqual(2, deferredProvider.PendingCount,
                "Expected both DefaultTable and labeled preload operations pending asynchronously");

            // Complete labeled preload FIRST (index 1), then DefaultTable (index 0)
            deferredProvider.CompleteAt(1);
            deferredProvider.CompleteAt(0);

            Assert.AreEqual(1, postprocessor.CallCount,
                "ITablePostprocessor.PostprocessTable must be called exactly once even when DefaultTable and Preload-labeled loads overlap asynchronously");
            Assert.IsTrue(initOp.IsDone);
        }

        [Test]
        public void LocalizedString_MultiSubscriberCatchUp_DoesNotInvokeUnsubscribed_DoesNotStarveThird_AndDoesNotBlockRefresh()
        {
            var (en, fr, _, enTable, _) = CreateSampleTables();
            var settings = CreateSettings(en, fr, PreloadBehavior.NoPreloading, sync: false);
            var deferred = new DeferredTableProvider();
            deferred.Register("MainTable", en, enTable);
            settings.GetStringDatabase().TableProvider = deferred;
            settings.SetSelectedLocale(en);

            var ls = Track(new LocalizedString("MainTable", "label_hold_to_play") { WaitForCompletion = false });
            int h1Count = 0;
            LocalizedString.ChangeHandler h1 = _ => h1Count++;
            ls.StringChanged += h1;
            deferred.CompleteAt(0);
            Assert.AreEqual(1, h1Count);

            // Clear table cache so catch-up loads are deferred
            settings.GetStringDatabase().ReleaseAllTables();

            int h2Count = 0;
            int h3Count = 0;
            LocalizedString.ChangeHandler h2 = _ => h2Count++;
            LocalizedString.ChangeHandler h3 = _ => h3Count++;

            ls.StringChanged += h2;
            int pendingIdx = deferred.PendingCount - 1;

            // Adding h3 while h2's catch-up is pending must NOT starve h3 (reuses in-flight table handle cleanly)
            ls.StringChanged += h3;

            // Unsubscribing h2 before catch-up finishes must prevent h2 from being invoked while h3 still receives value
            ls.StringChanged -= h2;
            deferred.CompleteAt(pendingIdx);
            Assert.AreEqual(0, h2Count, "Unsubscribed catch-up handler must NOT be invoked when deferred load finishes");
            Assert.AreEqual(1, h3Count, "3rd subscriber must receive its catch-up value rather than being starved");
            Assert.AreEqual(1, h1Count, "1st subscriber must not be double-invoked by catch-up loads");

            // RefreshString() must NOT be blocked by a pending catch-up load
            settings.GetStringDatabase().ReleaseAllTables();
            int h4Count = 0;
            LocalizedString.ChangeHandler h4 = _ => h4Count++;
            ls.StringChanged += h4;
            int refreshPendingIdx = deferred.PendingCount - 1;
            Assert.IsTrue(ls.RefreshString(), "RefreshString() must not be blocked by an in-flight catch-up load");
            deferred.CompleteAt(refreshPendingIdx);
            Assert.AreEqual(2, h1Count, "Full RefreshString() must notify h1");
            Assert.AreEqual(2, h3Count, "Full RefreshString() must notify h3");
            Assert.AreEqual(1, h4Count, "Superseded catch-up must not double-invoke h4 after full RefreshString()");
        }

        [Test]
        public void LocalizedString_FirstSubscribeBeforeSettingsInit_InvokesHandlerExactlyOnce()
        {
            var (en, fr, _, enTable, _) = CreateSampleTables();
            var settings = CreateSettings(en, fr, PreloadBehavior.NoPreloading, sync: true);
            var tableProvider = new SyncMemoryTableProvider();
            tableProvider.Register("MainTable", en, enTable);
            settings.GetStringDatabase().TableProvider = tableProvider;
            // Deliberately do NOT call settings.SetSelectedLocale(en) yet so StringChanged += triggers initial sync locale selection

            var ls = Track(new LocalizedString("MainTable", "label_hold_to_play") { WaitForCompletion = true });
            var received = new List<string>();
            ls.StringChanged += s => received.Add(s);

            Assert.AreEqual(1, received.Count,
                "First StringChanged += before LocalizationSettings initialization must invoke handler exactly once (no re-entrant double delivery)");
            Assert.AreEqual("HOLD TO PLAY", received[0]);
        }

        [Test]
        public void GetTableAsync_LocaleLabelFallback_PostprocessesTableExactlyOnce()
        {
            var (en, fr, _, enTable, _) = CreateSampleTables();
            var deferredProvider = new DeferredResourceProvider();
            AddProvider(deferredProvider);
            deferredProvider.Register("mem://LocaleLabelOnly_en", enTable);

            // Register ONLY under "Locale-en" (no direct "MainTable_en" key) so GetTableAsync takes LoadTableViaLocaleLocations
            var loc = new ResourceLocationBase("LocaleLabelOnly_en", "mem://LocaleLabelOnly_en", deferredProvider.ProviderId, typeof(StringTable));
            var locator = new MockResourceLocator("locale-label-postprocess-locator");
            locator.Add("Locale-en", loc);
            AddLocator(locator);

            var settings = CreateSettings(en, fr, PreloadBehavior.NoPreloading, sync: false);
            settings.SetSelectedLocale(en);
            var postprocessor = new CountingPostprocessor();
            settings.GetStringDatabase().TablePostprocessor = postprocessor;

            var handle = settings.GetStringDatabase().GetTableAsync("MainTable", en);
            Assert.AreEqual(1, deferredProvider.PendingCount);
            deferredProvider.CompleteAt(0);

            Assert.AreSame(enTable, handle.Result);
            Assert.AreEqual(1, postprocessor.CallCount,
                "ITablePostprocessor.PostprocessTable must be called exactly once on the Locale-<code> label fallback path");

            // Subsequent fetch from cache must not re-run postprocessor
            var cached = settings.GetStringDatabase().GetTableAsync("MainTable", en);
            Assert.AreSame(enTable, cached.Result);
            Assert.AreEqual(1, postprocessor.CallCount);
        }

        [Test]
        public void GetTableAsync_DeferredLocaleLabelFallback_ReleaseAllTablesGuardsStaleCompletion()
        {
            var (en, fr, _, enTable, _) = CreateSampleTables();
            var deferredProvider = new DeferredResourceProvider();
            AddProvider(deferredProvider);
            deferredProvider.Register("mem://LocaleLabelReset_en", enTable);

            var loc = new ResourceLocationBase("LocaleLabelReset_en", "mem://LocaleLabelReset_en", deferredProvider.ProviderId, typeof(StringTable));
            var locator = new MockResourceLocator("locale-label-reset-locator");
            locator.Add("Locale-en", loc);
            AddLocator(locator);

            var settings = CreateSettings(en, fr, PreloadBehavior.NoPreloading, sync: false);
            settings.SetSelectedLocale(en);
            var postprocessor = new CountingPostprocessor();
            settings.GetStringDatabase().TablePostprocessor = postprocessor;

            // Caller acquires/retains the returned handle so the chain and underlying ProvideHandle
            // remain alive across ReleaseAllTables(), exercising the resetGen guard on completion.
            var rawHandle = settings.GetStringDatabase().GetTableAsync("MainTable", en);
            var retainedHandle = Addressables.ResourceManager.Acquire(rawHandle);
            try
            {
                Assert.AreEqual(1, deferredProvider.PendingCount);
                Assert.IsFalse(retainedHandle.IsDone);

                settings.GetStringDatabase().ReleaseAllTables();

                // Complete the stale deferred load after ReleaseAllTables()
                deferredProvider.CompleteAt(0);

                var cachedAfterReset = settings.GetStringDatabase().GetAllTables(en).WaitForCompletion();
                Assert.AreEqual(0, cachedAfterReset.Count,
                    "Stale Locale-<code> fallback completion must not repopulate m_TableCache after ReleaseAllTables()");
                Assert.AreEqual(0, postprocessor.CallCount,
                    "Stale Locale-<code> fallback completion must not invoke ITablePostprocessor after ReleaseAllTables()");
                Assert.IsNull(retainedHandle.Result,
                    "Retained handle from pre-reset Locale-<code> load should resolve to null after reset");
            }
            finally
            {
                if (retainedHandle.IsValid())
                    Addressables.Release(retainedHandle);
            }
        }
    }
}
