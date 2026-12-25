// Clean-room Unbound implementation of ProductCatalog, ProductCatalogItem, Price, and related models (MIT License)

using System;
using System.Collections.Generic;

namespace UnityEngine.Purchasing
{
    [Serializable]
    public class Price : ISerializationCallbackReceiver
    {
        public decimal value;

        [SerializeField]
        private int[] data;

        [SerializeField]
        private double num;

        public Price() { }

        public void OnBeforeSerialize()
        {
            data = decimal.GetBits(value);
            num = (double)value;
        }

        public void OnAfterDeserialize()
        {
            if (data != null && data.Length == 4)
            {
                value = new decimal(data);
            }
            else
            {
                value = (decimal)num;
            }
        }
    }

    [Serializable]
    public class StoreID
    {
        public string store;
        public string id;

        public StoreID(string store_, string id_)
        {
            store = store_;
            id = id_;
        }
    }

    [Serializable]
    public class LocalizedProductDescription
    {
        public TranslationLocale googleLocale = TranslationLocale.en_US;

        [SerializeField]
        private string title;

        [SerializeField]
        private string description;

        public string Title
        {
            get => title;
            set => title = value;
        }

        public string Description
        {
            get => description;
            set => description = value;
        }

        public LocalizedProductDescription() { }

        public LocalizedProductDescription Clone()
        {
            return new LocalizedProductDescription
            {
                googleLocale = googleLocale,
                title = title,
                description = description,
            };
        }
    }

    [Serializable]
    public class ProductCatalogPayout
    {
        public const int MaxSubtypeLength = 64;
        public const int MaxDataLength = 1024;

        public enum ProductCatalogPayoutType
        {
            Other = 0,
            Currency = 1,
            Item = 2,
            Resource = 3,
        }

        [SerializeField]
        private string t = ProductCatalogPayoutType.Other.ToString();

        [SerializeField]
        private string st = string.Empty;

        [SerializeField]
        private double q;

        [SerializeField]
        private string d = string.Empty;

        public ProductCatalogPayoutType type
        {
            get => Enum.TryParse(t, out ProductCatalogPayoutType parsed) ? parsed : ProductCatalogPayoutType.Other;
            set => t = value.ToString();
        }

        public string typeString => t;

        public string subtype
        {
            get => st;
            set
            {
                if (value != null && value.Length > MaxSubtypeLength)
                    throw new ArgumentException($"Subtype exceeds max length of {MaxSubtypeLength}.", nameof(value));
                st = value ?? string.Empty;
            }
        }

        public double quantity
        {
            get => q;
            set => q = value;
        }

        public string data
        {
            get => d;
            set
            {
                if (value != null && value.Length > MaxDataLength)
                    throw new ArgumentException($"Data exceeds max length of {MaxDataLength}.", nameof(value));
                d = value ?? string.Empty;
            }
        }

        public ProductCatalogPayout() { }
    }

    [Serializable]
    public class ProductCatalogItem
    {
        public string id;
        public ProductType type;

        [SerializeField]
        private List<StoreID> storeIDs = new List<StoreID>();

        public LocalizedProductDescription defaultDescription = new LocalizedProductDescription();
        public string screenshotPath;
        public int applePriceTier;
        public Price googlePrice = new Price();
        public string pricingTemplateID;

        [SerializeField]
        private List<LocalizedProductDescription> descriptions = new List<LocalizedProductDescription>();

        public Price udpPrice = new Price();

        [SerializeField]
        private List<ProductCatalogPayout> payouts = new List<ProductCatalogPayout>();

        public IList<ProductCatalogPayout> Payouts => payouts;
        public ICollection<StoreID> allStoreIDs => storeIDs;
        public ICollection<LocalizedProductDescription> translatedDescriptions => descriptions;

        public bool HasAvailableLocale
        {
            get
            {
                var all = (TranslationLocale[])Enum.GetValues(typeof(TranslationLocale));
                for (int i = 0; i < all.Length; i++)
                {
                    if (all[i] != defaultDescription.googleLocale && GetDescription(all[i]) == null)
                        return true;
                }
                return false;
            }
        }

        public TranslationLocale NextAvailableLocale
        {
            get
            {
                var all = (TranslationLocale[])Enum.GetValues(typeof(TranslationLocale));
                for (int i = 0; i < all.Length; i++)
                {
                    if (all[i] != defaultDescription.googleLocale && GetDescription(all[i]) == null)
                        return all[i];
                }
                return TranslationLocale.en_US;
            }
        }

        public ProductCatalogItem() { }

        public ProductCatalogItem Clone()
        {
            var copy = new ProductCatalogItem
            {
                id = id,
                type = type,
                defaultDescription = defaultDescription != null ? defaultDescription.Clone() : new LocalizedProductDescription(),
                screenshotPath = screenshotPath,
                applePriceTier = applePriceTier,
                googlePrice = new Price { value = googlePrice != null ? googlePrice.value : 0m },
                pricingTemplateID = pricingTemplateID,
                udpPrice = new Price { value = udpPrice != null ? udpPrice.value : 0m },
            };

            if (storeIDs != null)
            {
                for (int i = 0; i < storeIDs.Count; i++)
                    copy.storeIDs.Add(new StoreID(storeIDs[i].store, storeIDs[i].id));
            }
            if (descriptions != null)
            {
                for (int i = 0; i < descriptions.Count; i++)
                    copy.descriptions.Add(descriptions[i].Clone());
            }
            if (payouts != null)
            {
                for (int i = 0; i < payouts.Count; i++)
                {
                    copy.payouts.Add(new ProductCatalogPayout
                    {
                        type = payouts[i].type,
                        subtype = payouts[i].subtype,
                        quantity = payouts[i].quantity,
                        data = payouts[i].data,
                    });
                }
            }

            return copy;
        }

        public void SetStoreID(string aStore, string aId)
        {
            if (string.IsNullOrEmpty(aStore))
                return;

            for (int i = 0; i < storeIDs.Count; i++)
            {
                if (string.Equals(storeIDs[i].store, aStore, StringComparison.Ordinal))
                {
                    if (string.IsNullOrEmpty(aId))
                        storeIDs.RemoveAt(i);
                    else
                        storeIDs[i].id = aId;
                    return;
                }
            }

            if (!string.IsNullOrEmpty(aId))
                storeIDs.Add(new StoreID(aStore, aId));
        }

        public string GetStoreID(string store)
        {
            if (string.IsNullOrEmpty(store) || storeIDs == null)
                return null;
            for (int i = 0; i < storeIDs.Count; i++)
            {
                if (string.Equals(storeIDs[i].store, store, StringComparison.Ordinal))
                    return storeIDs[i].id;
            }
            return null;
        }

        public void SetStoreIDs(ICollection<StoreID> storeIds)
        {
            storeIDs.Clear();
            if (storeIds == null)
                return;
            foreach (StoreID entry in storeIds)
            {
                if (entry != null && !string.IsNullOrEmpty(entry.store) && !string.IsNullOrEmpty(entry.id))
                    storeIDs.Add(new StoreID(entry.store, entry.id));
            }
        }

        public LocalizedProductDescription GetDescription(TranslationLocale locale)
        {
            if (descriptions == null)
                return null;
            for (int i = 0; i < descriptions.Count; i++)
            {
                if (descriptions[i].googleLocale == locale)
                    return descriptions[i];
            }
            return null;
        }

        public LocalizedProductDescription GetOrCreateDescription(TranslationLocale locale)
        {
            LocalizedProductDescription existing = GetDescription(locale);
            return existing ?? AddDescription(locale);
        }

        public LocalizedProductDescription AddDescription(TranslationLocale locale)
        {
            RemoveDescription(locale);
            var desc = new LocalizedProductDescription { googleLocale = locale };
            descriptions.Add(desc);
            return desc;
        }

        public void RemoveDescription(TranslationLocale locale)
        {
            for (int i = descriptions.Count - 1; i >= 0; i--)
            {
                if (descriptions[i].googleLocale == locale)
                    descriptions.RemoveAt(i);
            }
        }

        public void AddPayout()
        {
            payouts.Add(new ProductCatalogPayout());
        }

        public void RemovePayout(ProductCatalogPayout payout)
        {
            payouts.Remove(payout);
        }
    }

    public interface IProductCatalogImpl
    {
        ProductCatalog LoadDefaultCatalog();
    }

    internal sealed class ProductCatalogImpl : IProductCatalogImpl
    {
        public ProductCatalog LoadDefaultCatalog()
        {
            TextAsset asset = Resources.Load<TextAsset>("IAPProductCatalog");
            if (asset != null)
                return ProductCatalog.FromTextAsset(asset);
            return new ProductCatalog();
        }
    }

    [Serializable]
    public class ProductCatalog
    {
        public const string kCatalogPath = "Assets/Resources/IAPProductCatalog.json";
        public const string kPrevCatalogPath = "Assets/Plugins/UnityPurchasing/Resources/IAPProductCatalog.json";

        private static IProductCatalogImpl s_Instance;

        public string appleSKU;
        public string appleTeamID;
        public bool enableCodelessAutoInitialization = true;
        public bool enableUnityGamingServicesAutoInitialization;

        [SerializeField]
        private List<ProductCatalogItem> products = new List<ProductCatalogItem>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticState()
        {
            s_Instance = null;
        }

        public ProductCatalog() { }

        public ICollection<ProductCatalogItem> allProducts => products;

        public ICollection<ProductCatalogItem> allValidProducts
        {
            get
            {
                var valid = new List<ProductCatalogItem>(products.Count);
                for (int i = 0; i < products.Count; i++)
                {
                    if (products[i] != null && !string.IsNullOrEmpty(products[i].id))
                        valid.Add(products[i]);
                }
                return valid;
            }
        }

        public static void Initialize(IProductCatalogImpl productCatalogImpl)
        {
            s_Instance = productCatalogImpl;
        }

        public void Add(ProductCatalogItem item)
        {
            if (item != null)
                products.Add(item);
        }

        public void Remove(ProductCatalogItem item)
        {
            products.Remove(item);
        }

        public bool IsEmpty()
        {
            for (int i = 0; i < products.Count; i++)
            {
                if (products[i] != null && !string.IsNullOrEmpty(products[i].id))
                    return false;
            }
            return true;
        }

        public static string Serialize(ProductCatalog catalog)
        {
            return JsonUtility.ToJson(catalog ?? new ProductCatalog());
        }

        public static ProductCatalog Deserialize(string catalogJSON)
        {
            if (string.IsNullOrEmpty(catalogJSON))
                return new ProductCatalog();
            return JsonUtility.FromJson<ProductCatalog>(catalogJSON) ?? new ProductCatalog();
        }

        public static ProductCatalog FromTextAsset(TextAsset asset)
        {
            if (asset == null)
                return new ProductCatalog();
            return Deserialize(asset.text);
        }

        public static ProductCatalog LoadDefaultCatalog()
        {
            if (s_Instance == null)
                s_Instance = new ProductCatalogImpl();
            return s_Instance.LoadDefaultCatalog();
        }
    }
}
