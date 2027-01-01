// Copyright (c) Unbound Contributors. Licensed under the MIT License.
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Pseudo;
using UnityEngine.Localization.Settings;
using UnityEngine.Localization.Tables;

namespace UnityEditor.Localization
{
    public partial class LocalizationEditorSettings
    {
        private static readonly LocalizationEditorEvents s_EditorEvents = new LocalizationEditorEvents();
        private static LocalizationSettings s_ActiveSettings;
        private static readonly List<Locale> s_Locales = new List<Locale>();
        private static readonly List<StringTableCollection> s_StringCollections = new List<StringTableCollection>();
        private static readonly List<AssetTableCollection> s_AssetCollections = new List<AssetTableCollection>();

        public static LocalizationSettings ActiveLocalizationSettings
        {
            // The project selection survives domain reloads. A runtime singleton can instead
            // be a default or a previously selected asset that is still loaded.
            get => s_ActiveSettings != null ? s_ActiveSettings : LocalizationSettings.ConfiguredSettings;
            set
            {
                // Only project assets can be persisted. In-memory overrides last for this domain.
                bool transient = value != null && !AssetDatabase.Contains(value);
                if (value == null)
                    EditorBuildSettings.RemoveConfigObject(LocalizationSettings.EditorConfigKey);
                else if (!transient)
                    EditorBuildSettings.AddConfigObject(LocalizationSettings.EditorConfigKey, value, true);

                s_ActiveSettings = transient ? value : null;
                LocalizationSettings.Instance = value;
            }
        }

        public static LocalizationEditorEvents EditorEvents => s_EditorEvents;
        public static TableReferenceMethod TableReferenceMethod { get; set; } = TableReferenceMethod.Guid;
        public static EntryReferenceMethod EntryReferenceMethod { get; set; } = EntryReferenceMethod.Id;
        public static bool ShowLocaleMenuInGameView { get; set; } = true;
        public static bool UseLocalizedAssetSearchPicker { get; set; }
        public static bool UseLocalizedStringSearchPicker { get; set; }

        public static void AddLocale(Locale locale, bool createUndo = false)
        {
            if (locale == null)
                return;
            if (!s_Locales.Contains(locale))
            {
                s_Locales.Add(locale);
                s_Locales.Sort();
            }
            ActiveLocalizationSettings?.GetAvailableLocales()?.AddLocale(locale);
        }

        public static void RemoveLocale(Locale locale, bool createUndo = false)
        {
            if (locale == null)
                return;
            s_Locales.Remove(locale);
            ActiveLocalizationSettings?.GetAvailableLocales()?.RemoveLocale(locale);
        }

        public static Locale GetLocale(LocaleIdentifier localeId)
        {
            for (int i = 0; i < s_Locales.Count; i++)
            {
                if (s_Locales[i] != null && s_Locales[i].Identifier == localeId)
                    return s_Locales[i];
            }
            return ActiveLocalizationSettings?.GetAvailableLocales()?.GetLocale(localeId);
        }

        public static ReadOnlyCollection<Locale> GetLocales() => s_Locales.AsReadOnly();

        public static ReadOnlyCollection<PseudoLocale> GetPseudoLocales()
        {
            var result = new List<PseudoLocale>();
            for (int i = 0; i < s_Locales.Count; i++)
            {
                if (s_Locales[i] is PseudoLocale pl)
                    result.Add(pl);
            }
            return result.AsReadOnly();
        }

        public static StringTableCollection CreateStringTableCollection(string tableName, string assetDirectory) =>
            CreateStringTableCollection(tableName, assetDirectory, GetLocales());

        public static StringTableCollection CreateStringTableCollection(string tableName, string assetDirectory, IList<Locale> selectedLocales)
        {
            var col = ScriptableObject.CreateInstance<StringTableCollection>();
            col.TableCollectionName = tableName;
            if (selectedLocales != null)
            {
                for (int i = 0; i < selectedLocales.Count; i++)
                {
                    if (selectedLocales[i] != null)
                        col.AddNewTable(selectedLocales[i].Identifier);
                }
            }
            s_StringCollections.Add(col);
            return col;
        }

        public static AssetTableCollection CreateAssetTableCollection(string tableName, string assetDirectory) =>
            CreateAssetTableCollection(tableName, assetDirectory, GetLocales());

        public static AssetTableCollection CreateAssetTableCollection(string tableName, string assetDirectory, IList<Locale> selectedLocales)
        {
            var col = ScriptableObject.CreateInstance<AssetTableCollection>();
            col.TableCollectionName = tableName;
            if (selectedLocales != null)
            {
                for (int i = 0; i < selectedLocales.Count; i++)
                {
                    if (selectedLocales[i] != null)
                        col.AddNewTable(selectedLocales[i].Identifier);
                }
            }
            s_AssetCollections.Add(col);
            return col;
        }

        public static LocalizationTableCollection CreateCollectionFromLooseTables(IList<LocalizationTable> looseTables, string path)
        {
            if (looseTables == null || looseTables.Count == 0)
                return null;
            LocalizationTableCollection col = looseTables[0] is StringTable
                ? (LocalizationTableCollection)ScriptableObject.CreateInstance<StringTableCollection>()
                : ScriptableObject.CreateInstance<AssetTableCollection>();
            for (int i = 0; i < looseTables.Count; i++)
            {
                if (looseTables[i] != null)
                    col.AddTable(looseTables[i]);
            }
            return col;
        }

        public static ReadOnlyCollection<StringTableCollection> GetStringTableCollections() => s_StringCollections.AsReadOnly();
        public static ReadOnlyCollection<AssetTableCollection> GetAssetTableCollections() => s_AssetCollections.AsReadOnly();

        public static StringTableCollection GetStringTableCollection(TableReference tableNameOrGuid)
        {
            for (int i = 0; i < s_StringCollections.Count; i++)
            {
                var c = s_StringCollections[i];
                if (c != null && MatchesTableRef(c, tableNameOrGuid))
                    return c;
            }
            return null;
        }

        public static AssetTableCollection GetAssetTableCollection(TableReference tableNameOrGuid)
        {
            for (int i = 0; i < s_AssetCollections.Count; i++)
            {
                var c = s_AssetCollections[i];
                if (c != null && MatchesTableRef(c, tableNameOrGuid))
                    return c;
            }
            return null;
        }

        private static bool MatchesTableRef(LocalizationTableCollection col, TableReference tr)
        {
            if (tr.ReferenceType == TableReference.Type.Guid)
                return col.SharedData != null && col.SharedData.TableCollectionNameGuid == tr.TableCollectionNameGuid;
            if (tr.ReferenceType == TableReference.Type.Name)
                return string.Equals(col.TableCollectionName, tr.TableCollectionName, StringComparison.Ordinal);
            return false;
        }

        public static LocalizationTableCollection GetCollectionForSharedTableData(SharedTableData sharedTableData)
        {
            if (sharedTableData == null)
                return null;
            for (int i = 0; i < s_StringCollections.Count; i++)
                if (ReferenceEquals(s_StringCollections[i]?.SharedData, sharedTableData))
                    return s_StringCollections[i];
            for (int i = 0; i < s_AssetCollections.Count; i++)
                if (ReferenceEquals(s_AssetCollections[i]?.SharedData, sharedTableData))
                    return s_AssetCollections[i];
            return null;
        }

        public static LocalizationTableCollection GetCollectionFromTable(LocalizationTable table)
        {
            if (table == null)
                return null;
            return GetCollectionForSharedTableData(table.SharedData);
        }

        public static void FindLooseStringTablesUsingSharedTableData(SharedTableData sharedTableData, IList<LocalizationTable> foundTables) { }

        public static (StringTableCollection, SharedTableData.SharedTableEntry, int) FindSimilarKey(string keyName)
        {
            StringTableCollection bestCol = null;
            SharedTableData.SharedTableEntry bestEntry = null;
            int bestDist = int.MaxValue;
            for (int i = 0; i < s_StringCollections.Count; i++)
            {
                var col = s_StringCollections[i];
                if (col?.SharedData == null)
                    continue;
                var entry = col.SharedData.FindSimilarKey(keyName, out int d);
                if (entry != null && d < bestDist)
                {
                    bestDist = d;
                    bestCol = col;
                    bestEntry = entry;
                }
            }
            return (bestCol, bestEntry, bestDist);
        }

        public static bool GetPreloadTableFlag(LocalizationTable table) => false;
        public static void SetPreloadTableFlag(LocalizationTable table, bool preload, bool createUndo = false) { }
    }
}
