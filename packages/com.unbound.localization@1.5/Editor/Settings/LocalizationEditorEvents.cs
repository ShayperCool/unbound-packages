// Copyright (c) Unbound Contributors. Licensed under the MIT License.
#pragma warning disable CS0067, CS0108, CS0109, CS0114, CS0169, CS0414, CS0618, CS0649, CS0659, CS0660, CS0661, CS1591
namespace UnityEditor.Localization
{
    public partial class LocalizationEditorEvents
    {
        public event global::System.Action<global::UnityEditor.Localization.AssetTableCollection, global::UnityEngine.Localization.Tables.AssetTable, global::UnityEngine.Localization.Tables.AssetTableEntry> AssetTableEntryAdded { add { } remove { } }
        public event global::System.Action<global::UnityEditor.Localization.AssetTableCollection, global::UnityEngine.Localization.Tables.AssetTable, global::UnityEngine.Localization.Tables.AssetTableEntry, string> AssetTableEntryRemoved { add { } remove { } }
        public event global::System.Action<global::UnityEditor.Localization.LocalizationTableCollection> CollectionAdded { add { } remove { } }
        public event global::System.EventHandler<global::UnityEditor.Localization.LocalizationTableCollection> CollectionModified { add { } remove { } }
        public event global::System.Action<global::UnityEditor.Localization.LocalizationTableCollection> CollectionRemoved { add { } remove { } }
        public event global::System.Action<global::UnityEditor.Localization.LocalizationTableCollection, global::UnityEditor.Localization.CollectionExtension> ExtensionAddedToCollection { add { } remove { } }
        public event global::System.Action<global::UnityEditor.Localization.LocalizationTableCollection, global::UnityEditor.Localization.CollectionExtension> ExtensionRemovedFromCollection { add { } remove { } }
        public event global::System.Action<global::UnityEngine.Localization.Locale> LocaleAdded { add { } remove { } }
        public event global::System.Action<global::UnityEngine.Localization.Locale> LocaleRemoved { add { } remove { } }
        public event global::System.EventHandler<global::UnityEngine.Localization.Locale> LocaleSortOrderChanged { add { } remove { } }
        public event global::System.Action<global::UnityEditor.Localization.LocalizationTableCollection, global::UnityEngine.Localization.Tables.LocalizationTable> TableAddedToCollection { add { } remove { } }
        public event global::System.Action<global::UnityEditor.Localization.LocalizationTableCollection, global::UnityEngine.Localization.Tables.SharedTableData.SharedTableEntry> TableEntryAdded { add { } remove { } }
        public event global::System.Action<global::UnityEngine.Localization.Tables.SharedTableData.SharedTableEntry> TableEntryModified { add { } remove { } }
        public event global::System.Action<global::UnityEditor.Localization.LocalizationTableCollection, global::UnityEngine.Localization.Tables.SharedTableData.SharedTableEntry> TableEntryRemoved { add { } remove { } }
        public event global::System.Action<global::UnityEditor.Localization.LocalizationTableCollection, global::UnityEngine.Localization.Tables.LocalizationTable> TableRemovedFromCollection { add { } remove { } }
        public LocalizationEditorEvents() {}
        public virtual void RaiseCollectionModified(object sender, global::UnityEditor.Localization.LocalizationTableCollection collection) {  }
    }

}
