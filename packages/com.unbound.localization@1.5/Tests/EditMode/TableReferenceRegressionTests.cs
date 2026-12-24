// Copyright (c) Unbound Contributors. Licensed under the MIT License.
using System;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using Unity.Properties;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.Localization;
using UnityEngine.Localization.Metadata;
using UnityEngine.Localization.Settings;
using UnityEngine.Localization.Tables;
using UnityEngine.ResourceManagement.AsyncOperations;
using UnityEngine.UIElements;

namespace UnityEngine.Localization.RegressionTests
{
    public class TableReferenceRegressionTests
    {
        private sealed class FakeTableProvider : ITableProvider
        {
            private readonly Dictionary<string, LocalizationTable> m_Tables = new Dictionary<string, LocalizationTable>(StringComparer.Ordinal);

            public void Register(string key, LocalizationTable table) => m_Tables[key] = table;

            public AsyncOperationHandle<TTable> ProvideTableAsync<TTable>(string tableCollectionName, Locale locale)
                where TTable : LocalizationTable
            {
                string code = locale != null ? locale.Identifier.Code : string.Empty;
                if (m_Tables.TryGetValue(tableCollectionName + "_" + code, out var tbl) && tbl is TTable typed)
                    return Addressables.ResourceManager.CreateCompletedOperation(typed, null);
                return Addressables.ResourceManager.CreateCompletedOperation<TTable>(null, null);
            }
        }

        [Serializable]
        private class LocalizedHolder
        {
            public LocalizedString m_Label = new LocalizedString();
            public LocalizedSprite m_Icon = new LocalizedSprite();
            public LocalizedStringTable m_Table = new LocalizedStringTable();
        }

        [Serializable]
        private class TableRefBox
        {
            public TableReference Reference;
        }

        private readonly List<Object> m_Created = new List<Object>();
        private LocalizationSettings m_PrevSettings;

        [SetUp]
        public void SetUp()
        {
            m_PrevSettings = LocalizationSettings.GetInstanceDontCreateDefault();
        }

        [TearDown]
        public void TearDown()
        {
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

        private T Track<T>(T obj) where T : Object
        {
            m_Created.Add(obj);
            return obj;
        }

        [Test]
        public void TableReference_Guid_RoundTrip_InLocalizedString_AndDoubleOnAfterDeserialize()
        {
            var tableGuid = new Guid("22222222-2222-2222-2222-222222222222");
            var holder = new LocalizedHolder
            {
                m_Label = new LocalizedString((TableReference)tableGuid, 101L),
                m_Icon = new LocalizedSprite { TableReference = tableGuid, TableEntryReference = 101L },
                m_Table = new LocalizedStringTable { TableReference = tableGuid },
            };

            string json = JsonUtility.ToJson(holder);
            Assert.IsTrue(json.Contains("GUID:22222222222222222222222222222222"),
                "Expected GUID:<32-hex> in serialized LocalizedHolder JSON: " + json);

            var restored = JsonUtility.FromJson<LocalizedHolder>(json);

            // Simulate serializer calling struct OnAfterDeserialize followed by enclosing class OnAfterDeserialize
            ((ISerializationCallbackReceiver)restored.m_Label).OnAfterDeserialize();
            ((ISerializationCallbackReceiver)restored.m_Label).OnAfterDeserialize();
            ((ISerializationCallbackReceiver)restored.m_Icon).OnAfterDeserialize();
            ((ISerializationCallbackReceiver)restored.m_Table).OnAfterDeserialize();

            Assert.AreEqual(TableReference.Type.Guid, restored.m_Label.TableReference.ReferenceType);
            Assert.AreEqual(tableGuid, restored.m_Label.TableReference.TableCollectionNameGuid);
            Assert.IsNull(restored.m_Label.TableReference.TableCollectionName);
            Assert.IsFalse(restored.m_Label.IsEmpty);
            Assert.AreEqual(101L, restored.m_Label.TableEntryReference.KeyId);

            Assert.AreEqual(TableReference.Type.Guid, restored.m_Icon.TableReference.ReferenceType);
            Assert.AreEqual(tableGuid, restored.m_Icon.TableReference.TableCollectionNameGuid);
            Assert.IsFalse(restored.m_Icon.IsEmpty);

            Assert.AreEqual(TableReference.Type.Guid, restored.m_Table.TableReference.ReferenceType);
            Assert.AreEqual(tableGuid, restored.m_Table.TableReference.TableCollectionNameGuid);
            Assert.IsFalse(restored.m_Table.IsEmpty);

            // Direct duplicate OnAfterDeserialize on struct value itself must also be idempotent
            var box = JsonUtility.FromJson<TableRefBox>("{\"Reference\":{\"m_TableCollectionName\":\"GUID:22222222222222222222222222222222\"}}");
            TableReference tr = box.Reference;
            tr.OnAfterDeserialize();
            tr.OnAfterDeserialize();
            Assert.AreEqual(TableReference.Type.Guid, tr.ReferenceType);
            Assert.AreEqual(tableGuid, tr.TableCollectionNameGuid);

            // Overwriting with empty string must still reset Guid -> Empty
            JsonUtility.FromJsonOverwrite("{\"Reference\":{\"m_TableCollectionName\":\"\"}}", box);
            Assert.AreEqual(TableReference.Type.Empty, box.Reference.ReferenceType);
            Assert.AreEqual(Guid.Empty, box.Reference.TableCollectionNameGuid);
        }

        [Test]
        public void LocalizedString_EmptyTableReference_FallsBackToDefaultTable_WithoutThrowing()
        {
            var settings = Track(ScriptableObject.CreateInstance<LocalizationSettings>());
            var en = Track(Locale.CreateLocale("en"));
            settings.GetAvailableLocales().AddLocale(en);
            LocalizationSettings.Instance = settings;
            LocalizationSettings.SelectedLocale = en;

            var shared = Track(ScriptableObject.CreateInstance<SharedTableData>());
            shared.TableCollectionName = "RegUI";
            var table = Track(ScriptableObject.CreateInstance<StringTable>());
            table.SharedData = shared;
            table.LocaleIdentifier = en.Identifier;
            var entry = table.AddEntry("level_fmt", "Level {0}");
            entry.IsSmart = true;

            var provider = new FakeTableProvider();
            provider.Register("RegUI_en", table);
            settings.GetStringDatabase().TableProvider = provider;
            settings.GetStringDatabase().DefaultTable = "RegUI";

            // Empty TableReference + valid TableEntryReference must resolve via DefaultTable without throwing
            var ls = new LocalizedString(default(TableReference), "level_fmt");
            Assert.AreEqual(TableReference.Type.Empty, ls.TableReference.ReferenceType);
            Assert.AreEqual("Level 3", ls.GetLocalizedString(3));

            var asyncOp = ls.GetLocalizedStringAsync(7);
            Assert.IsTrue(asyncOp.IsDone);
            Assert.AreEqual("Level 7", asyncOp.Result);

            // When DefaultTable is also empty, matches Unity 6000.0.71f1 oracle (throws ArgumentException)
            settings.GetStringDatabase().DefaultTable = default;
            Assert.Throws<ArgumentException>(() => new LocalizedString().GetLocalizedString());
        }

        private sealed class SampleLevelSO : ScriptableObject
        {
            [SerializeField]
            private LocalizedString m_LevelNumber = new LocalizedString();

            public LocalizedString LevelNumber => m_LevelNumber;
        }

        [Test]
        public void LocalizedString_GuidTableReference_ResolvesLoadedStringTable_WithoutCustomProvider()
        {
            var settings = Track(ScriptableObject.CreateInstance<LocalizationSettings>());
            var en = Track(Locale.CreateLocale("en"));
            settings.GetAvailableLocales().AddLocale(en);
            LocalizationSettings.Instance = settings;
            LocalizationSettings.SelectedLocale = en;

            var tableGuid = new Guid("77777777-7777-7777-7777-777777777777");
            var shared = Track(ScriptableObject.CreateInstance<SharedTableData>());
            JsonUtility.FromJsonOverwrite(
                "{\"m_TableCollectionName\":\"RegGuidUI\",\"m_TableCollectionNameGuidString\":\"77777777777777777777777777777777\"}",
                shared);
            shared.AddKey("level_num", 9001L);

            var table = Track(ScriptableObject.CreateInstance<StringTable>());
            table.SharedData = shared;
            table.LocaleIdentifier = en.Identifier;
            var entry = table.AddEntry(9001L, "Stage {0}");
            entry.IsSmart = true;

            settings.GetStringDatabase().TableProvider = null;

            // Exercise ScriptableObject + JsonUtility + Object.Instantiate serialization round-trip
            var levelSo = Track(ScriptableObject.CreateInstance<SampleLevelSO>());
            JsonUtility.FromJsonOverwrite(
                "{\"m_LevelNumber\":{\"m_TableReference\":{\"m_TableCollectionName\":\"GUID:77777777777777777777777777777777\"},\"m_TableEntryReference\":{\"m_KeyId\":9001,\"m_Key\":\"\"}}}",
                levelSo);
            ((ISerializationCallbackReceiver)levelSo.LevelNumber).OnAfterDeserialize();

            Assert.AreEqual(TableReference.Type.Guid, levelSo.LevelNumber.TableReference.ReferenceType);
            Assert.AreEqual(tableGuid, levelSo.LevelNumber.TableReference.TableCollectionNameGuid);
            Assert.AreEqual("Stage 4", levelSo.LevelNumber.GetLocalizedString(4));

            var cloned = Track(Object.Instantiate(levelSo));
            Assert.AreEqual(TableReference.Type.Guid, cloned.LevelNumber.TableReference.ReferenceType);
            Assert.AreEqual(tableGuid, cloned.LevelNumber.TableReference.TableCollectionNameGuid);
            Assert.AreEqual("Stage 9", cloned.LevelNumber.GetLocalizedString(9));
        }

        [Test]
        public void LocalizedString_CustomBinding_UpdatesUIElementsTarget_AndHasUxmlAttributes()
        {
            // Verify UXML attribute metadata required for UXML <Bindings> deserialization
            var tableField = typeof(LocalizedReference).GetField("m_TableReference", BindingFlags.Instance | BindingFlags.NonPublic);
            var entryField = typeof(LocalizedReference).GetField("m_TableEntryReference", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(tableField);
            Assert.IsNotNull(entryField);
            Assert.AreEqual("table", tableField.GetCustomAttribute<UxmlAttributeAttribute>()?.name);
            Assert.AreEqual("entry", entryField.GetCustomAttribute<UxmlAttributeAttribute>()?.name);

            var settings = Track(ScriptableObject.CreateInstance<LocalizationSettings>());
            var en = Track(Locale.CreateLocale("en"));
            var fr = Track(Locale.CreateLocale("fr"));
            settings.GetAvailableLocales().AddLocale(en);
            settings.GetAvailableLocales().AddLocale(fr);
            LocalizationSettings.Instance = settings;
            LocalizationSettings.SelectedLocale = en;

            var shared = Track(ScriptableObject.CreateInstance<SharedTableData>());
            shared.TableCollectionName = "BindUI";
            var enTable = Track(ScriptableObject.CreateInstance<StringTable>());
            enTable.SharedData = shared;
            enTable.LocaleIdentifier = en.Identifier;
            enTable.AddEntry("play_btn", "Play");

            var frTable = Track(ScriptableObject.CreateInstance<StringTable>());
            frTable.SharedData = shared;
            frTable.LocaleIdentifier = fr.Identifier;
            frTable.AddEntry("play_btn", "Jouer");

            var provider = new FakeTableProvider();
            provider.Register("BindUI_en", enTable);
            provider.Register("BindUI_fr", frTable);
            settings.GetStringDatabase().TableProvider = provider;

            var label = new Label("PLAY");
            var ls = new LocalizedString("BindUI", "play_btn");
            Assert.AreEqual(BindingUpdateTrigger.WhenDirty, ls.updateTrigger);

            var bindingId = new BindingId("text");
            var onActivated = typeof(LocalizedReference).GetMethod("OnActivated", BindingFlags.Instance | BindingFlags.NonPublic);
            var onDeactivated = typeof(LocalizedReference).GetMethod("OnDeactivated", BindingFlags.Instance | BindingFlags.NonPublic);
            var updateMethod = typeof(LocalizedString).GetMethod("Update", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(onActivated);
            Assert.IsNotNull(onDeactivated);
            Assert.IsNotNull(updateMethod);

            var actCtx = (BindingActivationContext)Activator.CreateInstance(
                typeof(BindingActivationContext),
                BindingFlags.Instance | BindingFlags.NonPublic,
                null,
                new object[] { label, bindingId },
                null);
            var bindCtx = (BindingContext)Activator.CreateInstance(
                typeof(BindingContext),
                BindingFlags.Instance | BindingFlags.NonPublic,
                null,
                new object[] { label, bindingId, default(PropertyPath), null },
                null);

            onActivated.Invoke(ls, new object[] { actCtx });
            var resEn = (BindingResult)updateMethod.Invoke(ls, new object[] { bindCtx });
            Assert.AreEqual(BindingStatus.Success, resEn.status);
            Assert.AreEqual("Play", label.text);

            // Switching locale marks CustomBinding dirty and updates target text
            LocalizationSettings.SelectedLocale = fr;
            Assert.IsTrue(ls.isDirty);
            var resFr = (BindingResult)updateMethod.Invoke(ls, new object[] { bindCtx });
            Assert.AreEqual(BindingStatus.Success, resFr.status);
            Assert.AreEqual("Jouer", label.text);

            onDeactivated.Invoke(ls, new object[] { actCtx });
        }

        [Test]
        public void LocalizationSettings_SelectedLocale_InitializesSynchronously_EvenWhenInitializeSynchronouslyIsFalse()
        {
            var settings = Track(ScriptableObject.CreateInstance<LocalizationSettings>());
            var en = Track(Locale.CreateLocale("en"));
            settings.GetAvailableLocales().AddLocale(en);
            LocalizationSettings.Instance = settings;
            LocalizationSettings.InitializeSynchronously = false;

            var shared = Track(ScriptableObject.CreateInstance<SharedTableData>());
            shared.TableCollectionName = "SettingsTable";
            var enTable = Track(ScriptableObject.CreateInstance<StringTable>());
            enTable.SharedData = shared;
            enTable.LocaleIdentifier = en.Identifier;
            enTable.AddEntry("PopUp.WelcomeMessage", "Welcome {0}!");

            var provider = new FakeTableProvider();
            provider.Register("SettingsTable_en", enTable);
            settings.GetStringDatabase().TableProvider = provider;

            // Even with InitializeSynchronously=false, synchronous SelectedLocale & GetLocalizedString must complete init
            Assert.AreSame(en, LocalizationSettings.SelectedLocale);
            string msg = LocalizationSettings.StringDatabase.GetLocalizedString("SettingsTable", "PopUp.WelcomeMessage");
            Assert.AreEqual("Welcome {0}!", msg);
        }

        [Test]
        public void AssetTypeMetadata_ImplementsIMetadata()
        {
            var t = typeof(IMetadata).Assembly.GetType("UnityEngine.Localization.Metadata.AssetTypeMetadata");
            Assert.IsNotNull(t);
            Assert.IsTrue(typeof(IMetadata).IsAssignableFrom(t), "AssetTypeMetadata must implement IMetadata for MetadataCollection deserialization");
        }
    }
}
