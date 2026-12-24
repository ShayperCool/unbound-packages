// Clean-room Unbound implementation of UnityEditor.Purchasing.Authoring (MIT License)

using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.AssetImporters;
using UnityEditor.ProjectWindowCallback;
using UnityEditor.Purchasing.Editor.Authoring.Core.Model;
using UnityEngine;

namespace UnityEditor.Purchasing.Editor.Authoring
{
    public static class PurchasingAuthoringServiceProvider
    {
        public static T GetService<T>() => default;
    }
}

namespace UnityEditor.Purchasing.Authoring
{
    [Serializable]
    internal class CatalogCsvProductEntry
    {
        public string Sku;
        public string TypeAndPrice;
    }

    [Serializable]
    internal class CatalogProductsList
    {
        public List<CatalogCsvProductEntry> Items = new List<CatalogCsvProductEntry>();
    }

    internal class CatalogCsvInspectorConfig : ScriptableObject
    {
        public CatalogProductsList Products = new CatalogProductsList();
    }

    internal class CatalogItemInspectorConfig : ScriptableObject
    {
        public string CatalogListingId;
        public string Sku;
        public UnityEngine.Purchasing.ProductType ProductType;
        public List<ProductDetails> ProductDetails = new List<ProductDetails>();
        public List<PricingDetails> PricingDetails = new List<PricingDetails>();
        public string ImageUrl;
        public PurchaseLimit PurchaseLimit;
        public bool IsWebshopAvailable;
        public List<string> Categories = new List<string>();
        public List<HdImage> HdImages = new List<HdImage>();
        public Promotion Promotion;
        public string AppleOverride;
        public string GoogleOverride;
        public string XboxStoreOverride;
        public string MacAppStoreOverride;
    }

    internal class CatalogItemAssetInspector : UnityEditor.Editor { }
}

namespace UnityEditor.Purchasing.Editor.Authoring.Import
{
    [Serializable]
    internal class ImportedCatalogEntry
    {
        public string Sku;
        public string Title;
        public string Description;
        public string Language;
        public string ProductType;
        public string CurrencyCode;
        public double Price;
        public string ImageUrl;
    }
}

namespace UnityEditor.Purchasing.Editor.Authoring.Import.UI
{
    internal class CatalogImportWindow : EditorWindow
    {
        [SerializeField]
        private int m_SelectedTab;
    }
}

namespace UnityEditor.Purchasing.Editor.Authoring.Model
{
    internal class CatalogCsvAsset : ScriptableObject { }

    internal class CatalogCsvAssetImporter : ScriptedImporter
    {
        public override void OnImportAsset(AssetImportContext ctx) { }
    }

    internal class CatalogItemAsset : ScriptableObject, ISerializationCallbackReceiver
    {
        [SerializeField]
        private CatalogEntryDeploymentItem m_CatalogEntryDeploymentItem;

        public void OnBeforeSerialize() { }
        public void OnAfterDeserialize() { }
    }

    internal class CatalogItemAssetImporter : ScriptedImporter
    {
        public override void OnImportAsset(AssetImportContext ctx) { }
    }

    internal class CatalogUserSettings : ScriptableObject
    {
        [SerializeField]
        private List<string> m_PathsShownAsEntries = new List<string>();
    }

    internal class CreateAssetAction : EndNameEditAction
    {
        public override void Action(int instanceId, string pathName, string resourceFile) { }
    }

    internal class CreateCatalogCsvAssetAction : CreateAssetAction { }
    internal class CreateCatalogItemAssetAction : CreateAssetAction { }
    internal class CreateRoutingAssetAction : CreateAssetAction { }

    internal class EditorCatalogItem : ScriptableObject { }

    internal class RoutingAsset : ScriptableObject, ISerializationCallbackReceiver
    {
        [SerializeField]
        private RoutingDeploymentItem m_RoutingDeploymentItem;

        public void OnBeforeSerialize() { }
        public void OnAfterDeserialize() { }
    }

    internal class RoutingAssetImporter : ScriptedImporter
    {
        public override void OnImportAsset(AssetImportContext ctx) { }
    }
}

namespace UnityEditor.Purchasing.Editor.Authoring.UI
{
    internal class CatalogCsvInspector : UnityEditor.Editor { }
    internal class RoutingAssetInspector : UnityEditor.Editor { }

    internal class RoutingInspectorConfig : ScriptableObject
    {
        [Serializable]
        internal class RoutingMapping
        {
            public string Tag;
            public List<string> Providers = new List<string>();
        }

        public List<RoutingMapping> Mappings = new List<RoutingMapping>();
    }
}
