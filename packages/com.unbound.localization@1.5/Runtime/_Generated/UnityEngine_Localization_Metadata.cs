// Copyright (c) Unbound Contributors. Licensed under the MIT License.
#pragma warning disable CS0067, CS0108, CS0109, CS0114, CS0169, CS0414, CS0618, CS0649, CS0659, CS0660, CS0661, CS1591
namespace UnityEngine.Localization.Metadata
{
    public enum EntryOverrideType
    {
        None = 0,
        Table = 1,
        Entry = 2,
        TableAndEntry = 3,
    }

    public partial interface IEntryOverride : global::UnityEngine.Localization.Metadata.IMetadata
    {
        global::UnityEngine.Localization.Metadata.EntryOverrideType GetOverride(out global::UnityEngine.Localization.Tables.TableReference tableReference, out global::UnityEngine.Localization.Tables.TableEntryReference tableEntryReference);
    }

    public partial interface IMetadataCollection
    {
        global::System.Collections.Generic.IList<global::UnityEngine.Localization.Metadata.IMetadata> MetadataEntries { get; }
        void AddMetadata(global::UnityEngine.Localization.Metadata.IMetadata md);
        bool Contains(global::UnityEngine.Localization.Metadata.IMetadata md);
        TObject GetMetadata<TObject>() where TObject : global::UnityEngine.Localization.Metadata.IMetadata;
        global::System.Collections.Generic.IList<TObject> GetMetadatas<TObject>() where TObject : global::UnityEngine.Localization.Metadata.IMetadata;
        void GetMetadatas<TObject>(global::System.Collections.Generic.IList<TObject> foundItems) where TObject : global::UnityEngine.Localization.Metadata.IMetadata;
        bool RemoveMetadata(global::UnityEngine.Localization.Metadata.IMetadata md);
    }

    [global::System.Flags]
    public enum MetadataType
    {
        Locale = 1,
        SharedTableData = 2,
        StringTable = 4,
        AssetTable = 8,
        StringTableEntry = 16,
        AssetTableEntry = 32,
        SharedStringTableEntry = 64,
        SharedAssetTableEntry = 128,
        LocalizationSettings = 256,
        AllTables = 12,
        AllTableEntries = 48,
        AllSharedTableEntries = 192,
        All = 511,
    }

}
