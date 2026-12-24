// Copyright (c) Unbound Contributors. Licensed under the MIT License.
#pragma warning disable CS0067, CS0108, CS0109, CS0114, CS0169, CS0414, CS0618, CS0649, CS0659, CS0660, CS0661, CS1591
namespace UnityEngine.Localization.Settings
{
    public enum AsynchronousBehaviour
    {
        Default = 0,
        ForceSynchronous = 1,
    }

    public enum FallbackBehavior
    {
        UseProjectSettings = 0,
        DontUseFallback = 1,
        UseFallback = 2,
    }

    public partial interface ITablePostprocessor
    {
        void PostprocessTable(global::UnityEngine.Localization.Tables.LocalizationTable table);
    }

    public partial interface ITableProvider
    {
        global::UnityEngine.ResourceManagement.AsyncOperations.AsyncOperationHandle<TTable> ProvideTableAsync<TTable>(string tableCollectionName, global::UnityEngine.Localization.Locale locale) where TTable : global::UnityEngine.Localization.Tables.LocalizationTable;
    }

    [global::System.Flags]
    public enum MissingTranslationBehavior
    {
        ShowMissingTranslationMessage = 1,
        PrintWarning = 2,
    }

}
