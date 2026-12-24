// Copyright (c) Unbound Contributors. Licensed under the MIT License.
using System;
using System.Collections.Generic;
using UnityEngine.AddressableAssets;
using UnityEngine.Localization.Pseudo;
using UnityEngine.Localization.SmartFormat;
using UnityEngine.Localization.SmartFormat.PersistentVariables;
using UnityEngine.Localization.Tables;
using UnityEngine.ResourceManagement.AsyncOperations;

namespace UnityEngine.Localization.Settings
{
    [Serializable]
    public partial class LocalizedStringDatabase : LocalizedDatabase<StringTable, StringTableEntry>
    {
        public delegate void MissingTranslation(
            string key,
            long keyId,
            TableReference tableReference,
            StringTable table,
            Locale locale,
            string noTranslationFoundMessage);

        private static readonly object[] s_DefaultNullArgs = new object[] { null };

        [SerializeField]
        private MissingTranslationBehavior m_MissingTranslationState = MissingTranslationBehavior.ShowMissingTranslationMessage;

        [SerializeField]
        private string m_NoTranslationFoundMessage = "No translation found for '{key}' in {table.TableCollectionName}";

        [SerializeField]
        [SerializeReference]
        private SmartFormatter m_SmartFormat;

        public event MissingTranslation TranslationNotFound;

        public MissingTranslationBehavior MissingTranslationState
        {
            get => m_MissingTranslationState;
            set => m_MissingTranslationState = value;
        }

        public string NoTranslationFoundMessage
        {
            get => m_NoTranslationFoundMessage;
            set => m_NoTranslationFoundMessage = value;
        }

        public SmartFormatter SmartFormatter
        {
            get
            {
                if (m_SmartFormat == null)
                    m_SmartFormat = Smart.CreateDefaultSmartFormat();
                return m_SmartFormat;
            }
            set => m_SmartFormat = value;
        }

        public LocalizedStringDatabase() { }

        internal string FormatEntry(
            StringTable table,
            StringTableEntry entry,
            TableReference tableReference,
            TableEntryReference tableEntryReference,
            Locale locale,
            IList<object> arguments,
            IVariableGroup localVariables)
        {
            if (entry == null)
                return HandleMissingTranslation(table, tableReference, tableEntryReference, locale);

            if (!entry.IsSmart)
            {
                string plain = entry.Value ?? string.Empty;
                if (locale is PseudoLocale pl)
                    return pl.GetPseudoString(plain);
                return plain;
            }

            IFormatProvider provider = locale != null ? locale.Formatter : null;
            var formatter = SmartFormatter;
            IList<object> effectiveArgs = arguments != null && arguments.Count > 0 ? arguments : s_DefaultNullArgs;
            string formatted = formatter.FormatWithLocalVariables(provider, entry.Value ?? string.Empty, effectiveArgs, localVariables);
            if (locale is PseudoLocale pseudo)
                formatted = pseudo.GetPseudoString(formatted);
            return formatted;
        }

        private string HandleMissingTranslation(
            StringTable table,
            TableReference tableReference,
            TableEntryReference tableEntryReference,
            Locale locale)
        {
            string key = tableEntryReference.ReferenceType == TableEntryReference.Type.Name
                ? tableEntryReference.Key
                : tableEntryReference.ResolveKeyName(table?.SharedData);
            long keyId = tableEntryReference.ReferenceType == TableEntryReference.Type.Id
                ? tableEntryReference.KeyId
                : (table?.SharedData != null && !string.IsNullOrEmpty(key) ? table.SharedData.GetId(key) : SharedTableData.EmptyId);

            string message = m_NoTranslationFoundMessage ?? string.Empty;
            if (!string.IsNullOrEmpty(message))
            {
                string tblName = table != null ? table.TableCollectionName : tableReference.ToString();
                string locName = locale != null ? locale.LocaleName : "null";
                message = message
                    .Replace("{key}", key ?? keyId.ToString())
                    .Replace("{keyId}", keyId.ToString())
                    .Replace("{table.TableCollectionName}", tblName)
                    .Replace("{table}", tblName)
                    .Replace("{locale}", locName);
            }

            TranslationNotFound?.Invoke(key, keyId, tableReference, table, locale, message);

            if ((m_MissingTranslationState & MissingTranslationBehavior.PrintWarning) != 0)
                Debug.LogWarning(message);

            if ((m_MissingTranslationState & MissingTranslationBehavior.ShowMissingTranslationMessage) != 0)
                return message;

            return string.Empty;
        }

        protected internal virtual string GenerateLocalizedString(
            StringTable table,
            StringTableEntry entry,
            TableReference tableReference,
            TableEntryReference tableEntryReference,
            Locale locale,
            IList<object> arguments)
        {
            return FormatEntry(table, entry, tableReference, tableEntryReference, locale, arguments, null);
        }

        public string GetLocalizedString(
            TableEntryReference tableEntryReference,
            IList<object> arguments,
            Locale locale = null,
            FallbackBehavior fallbackBehavior = FallbackBehavior.UseProjectSettings)
        {
            return GetLocalizedString(DefaultTable, tableEntryReference, arguments, locale, fallbackBehavior);
        }

        public string GetLocalizedString(
            TableEntryReference tableEntryReference,
            Locale locale = null,
            FallbackBehavior fallbackBehavior = FallbackBehavior.UseProjectSettings,
            params object[] arguments)
        {
            return GetLocalizedString(DefaultTable, tableEntryReference, (IList<object>)arguments, locale, fallbackBehavior);
        }

        public virtual string GetLocalizedString(
            TableReference tableReference,
            TableEntryReference tableEntryReference,
            IList<object> arguments,
            Locale locale = null,
            FallbackBehavior fallbackBehavior = FallbackBehavior.UseProjectSettings)
        {
            return GetLocalizedStringInternal(tableReference, tableEntryReference, arguments, locale, fallbackBehavior, null);
        }

        public virtual string GetLocalizedString(
            TableReference tableReference,
            TableEntryReference tableEntryReference,
            Locale locale = null,
            FallbackBehavior fallbackBehavior = FallbackBehavior.UseProjectSettings,
            params object[] arguments)
        {
            return GetLocalizedStringInternal(tableReference, tableEntryReference, (IList<object>)arguments, locale, fallbackBehavior, null);
        }

        internal string GetLocalizedStringInternal(
            TableReference tableReference,
            TableEntryReference tableEntryReference,
            IList<object> arguments,
            Locale locale,
            FallbackBehavior fallbackBehavior,
            IVariableGroup localVariables)
        {
            if (tableReference.ReferenceType == TableReference.Type.Empty)
                tableReference = DefaultTable;
            tableReference.Validate();
            tableEntryReference.Validate();

            var effectiveLocale = ResolveLocale(locale);
            var res = GetTableEntry(tableReference, tableEntryReference, effectiveLocale, fallbackBehavior);
            return FormatEntry(res.Table, res.Entry, tableReference, tableEntryReference, effectiveLocale, arguments, localVariables);
        }

        public AsyncOperationHandle<string> GetLocalizedStringAsync(
            TableEntryReference tableEntryReference,
            IList<object> arguments,
            Locale locale = null,
            FallbackBehavior fallbackBehavior = FallbackBehavior.UseProjectSettings)
        {
            return GetLocalizedStringAsync(DefaultTable, tableEntryReference, arguments, locale, fallbackBehavior, null);
        }

        public AsyncOperationHandle<string> GetLocalizedStringAsync(
            TableEntryReference tableEntryReference,
            Locale locale = null,
            FallbackBehavior fallbackBehavior = FallbackBehavior.UseProjectSettings,
            params object[] arguments)
        {
            return GetLocalizedStringAsync(DefaultTable, tableEntryReference, (IList<object>)arguments, locale, fallbackBehavior, null);
        }

        public virtual AsyncOperationHandle<string> GetLocalizedStringAsync(
            TableReference tableReference,
            TableEntryReference tableEntryReference,
            IList<object> arguments,
            Locale locale = null,
            FallbackBehavior fallbackBehavior = FallbackBehavior.UseProjectSettings,
            IVariableGroup localVariables = null)
        {
            if (tableReference.ReferenceType == TableReference.Type.Empty)
                tableReference = DefaultTable;
            tableReference.Validate();
            tableEntryReference.Validate();

            var effectiveLocale = ResolveLocaleIfReady(locale);
            if (effectiveLocale == null && locale == null)
            {
                var localeOp = LocalizationSettings.SelectedLocaleAsync;
                if (localeOp.IsValid() && !localeOp.IsDone)
                {
                    var capturedTable = tableReference;
                    var capturedEntry = tableEntryReference;
                    return Addressables.ResourceManager.CreateChainOperation(localeOp, op =>
                        GetLocalizedStringAsync(capturedTable, capturedEntry, arguments, op.Result, fallbackBehavior, localVariables));
                }
                effectiveLocale = localeOp.IsValid() ? localeOp.Result : null;
            }
            var entryOp = GetTableEntryAsync(tableReference, tableEntryReference, effectiveLocale, fallbackBehavior);
            if (entryOp.IsDone)
            {
                var res = entryOp.Result;
                string value = FormatEntry(res.Table, res.Entry, tableReference, tableEntryReference, effectiveLocale, arguments, localVariables);
                return Addressables.ResourceManager.CreateCompletedOperation(value, null);
            }

            return Addressables.ResourceManager.CreateChainOperation(entryOp, h =>
            {
                var res = h.Result;
                string value = FormatEntry(res.Table, res.Entry, tableReference, tableEntryReference, effectiveLocale, arguments, localVariables);
                return Addressables.ResourceManager.CreateCompletedOperation(value, null);
            });
        }

        public virtual AsyncOperationHandle<string> GetLocalizedStringAsync(
            TableReference tableReference,
            TableEntryReference tableEntryReference,
            Locale locale = null,
            FallbackBehavior fallbackBehavior = FallbackBehavior.UseProjectSettings,
            params object[] arguments)
        {
            return GetLocalizedStringAsync(tableReference, tableEntryReference, (IList<object>)arguments, locale, fallbackBehavior, null);
        }
    }
}
