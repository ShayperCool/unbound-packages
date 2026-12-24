// Copyright (c) Unbound Contributors. Licensed under the MIT License.
using System;
using UnityEngine.AddressableAssets;
using UnityEngine.Localization.Tables;
using UnityEngine.ResourceManagement.AsyncOperations;

namespace UnityEngine.Localization.Settings
{
    [Serializable]
    public partial class LocalizedAssetDatabase : LocalizedDatabase<AssetTable, AssetTableEntry>
    {
        public LocalizedAssetDatabase() { }

        protected virtual AsyncOperationHandle<TObject> GetLocalizedAssetAsyncInternal<TObject>(
            TableReference tableReference,
            TableEntryReference tableEntryReference,
            Locale locale,
            FallbackBehavior fallbackBehavior = FallbackBehavior.UseProjectSettings)
            where TObject : Object
        {
            if (tableReference.ReferenceType == TableReference.Type.Empty)
                tableReference = DefaultTable;
            tableReference.Validate();
            tableEntryReference.Validate();

            var entryOp = GetTableEntryAsync(tableReference, tableEntryReference, locale, fallbackBehavior);
            if (entryOp.IsDone)
            {
                var res = entryOp.Result;
                if (res.Table == null || res.Entry == null)
                    return Addressables.ResourceManager.CreateCompletedOperation<TObject>(null, null);
                return res.Table.GetAssetAsync<TObject>(tableEntryReference);
            }

            return Addressables.ResourceManager.CreateChainOperation(entryOp, op =>
            {
                var res = op.Result;
                if (res.Table == null || res.Entry == null)
                    return Addressables.ResourceManager.CreateCompletedOperation<TObject>(null, null);
                return res.Table.GetAssetAsync<TObject>(tableEntryReference);
            });
        }

        public AsyncOperationHandle<TObject> GetLocalizedAssetAsync<TObject>(
            TableEntryReference tableEntryReference,
            Locale locale = null,
            FallbackBehavior fallbackBehavior = FallbackBehavior.UseProjectSettings)
            where TObject : Object
        {
            return GetLocalizedAssetAsync<TObject>(DefaultTable, tableEntryReference, locale, fallbackBehavior);
        }

        public virtual AsyncOperationHandle<TObject> GetLocalizedAssetAsync<TObject>(
            TableReference tableReference,
            TableEntryReference tableEntryReference,
            Locale locale = null,
            FallbackBehavior fallbackBehavior = FallbackBehavior.UseProjectSettings)
            where TObject : Object
        {
            return GetLocalizedAssetAsyncInternal<TObject>(tableReference, tableEntryReference, locale, fallbackBehavior);
        }

        public TObject GetLocalizedAsset<TObject>(
            TableEntryReference tableEntryReference,
            Locale locale = null)
            where TObject : Object
        {
            return GetLocalizedAsset<TObject>(DefaultTable, tableEntryReference, locale);
        }

        public virtual TObject GetLocalizedAsset<TObject>(
            TableReference tableReference,
            TableEntryReference tableEntryReference,
            Locale locale = null)
            where TObject : Object
        {
            var handle = GetLocalizedAssetAsync<TObject>(tableReference, tableEntryReference, locale);
            return handle.IsDone ? handle.Result : handle.WaitForCompletion();
        }
    }
}
