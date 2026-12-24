// Clean-room Unbound implementation of Product, Catalog, and Pricing models (MIT License)

using System;
using System.Collections;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Purchasing.Extension;
using UnityEngine.Serialization;

namespace UnityEngine.Purchasing
{
    public class AppleStorefront
    {
        public string CountryCode { get; internal set; }
        public string Id { get; internal set; }

        internal AppleStorefront(string countryCode, string id)
        {
            CountryCode = countryCode;
            Id = id;
        }
    }

    public class ProductMetadata
    {
        public string localizedPriceString { get; internal set; }
        public string localizedTitle { get; internal set; }
        public string localizedDescription { get; internal set; }
        public string isoCurrencyCode { get; internal set; }
        public decimal localizedPrice { get; internal set; }

        public ProductMetadata()
        {
            localizedPriceString = string.Empty;
            localizedTitle = string.Empty;
            localizedDescription = string.Empty;
            isoCurrencyCode = string.Empty;
            localizedPrice = 0m;
        }

        public ProductMetadata(string priceString, string title, string description, string currencyCode, decimal localizedPrice)
        {
            localizedPriceString = priceString;
            localizedTitle = title;
            localizedDescription = description;
            isoCurrencyCode = currencyCode;
            this.localizedPrice = localizedPrice;
        }

        public ProductMetadata(ProductMetadata productMetadata)
        {
            if (productMetadata == null)
                return;
            localizedPriceString = productMetadata.localizedPriceString;
            localizedTitle = productMetadata.localizedTitle;
            localizedDescription = productMetadata.localizedDescription;
            isoCurrencyCode = productMetadata.isoCurrencyCode;
            localizedPrice = productMetadata.localizedPrice;
        }

        public override string ToString()
        {
            return $"ProductMetadata(title={localizedTitle}, price={localizedPriceString}, currency={isoCurrencyCode})";
        }
    }

    public class AppleProductMetadata : ProductMetadata
    {
        public bool isFamilyShareable { get; internal set; }

        internal AppleProductMetadata(string priceString, string title, string description, string currencyCode, decimal localizedPrice, bool isFamilyShareable)
            : base(priceString, title, description, currencyCode, localizedPrice)
        {
            this.isFamilyShareable = isFamilyShareable;
        }

        internal AppleProductMetadata(ProductMetadata baseMeta, bool isFamilyShareable)
            : base(baseMeta)
        {
            this.isFamilyShareable = isFamilyShareable;
        }
    }

    public class GoogleProductMetadata : ProductMetadata
    {
        public string originalJson { get; internal set; }
        public string subscriptionPeriod { get; internal set; }
        public string freeTrialPeriod { get; internal set; }
        public string introductoryPrice { get; internal set; }
        public string introductoryPricePeriod { get; internal set; }
        public int introductoryPriceCycles { get; internal set; }

        internal GoogleProductMetadata(
            string priceString,
            string title,
            string description,
            string currencyCode,
            decimal localizedPrice,
            string originalJson = null,
            string subscriptionPeriod = null,
            string freeTrialPeriod = null,
            string introductoryPrice = null,
            string introductoryPricePeriod = null,
            int introductoryPriceCycles = 0)
            : base(priceString, title, description, currencyCode, localizedPrice)
        {
            this.originalJson = originalJson;
            this.subscriptionPeriod = subscriptionPeriod;
            this.freeTrialPeriod = freeTrialPeriod;
            this.introductoryPrice = introductoryPrice;
            this.introductoryPricePeriod = introductoryPricePeriod;
            this.introductoryPriceCycles = introductoryPriceCycles;
        }
    }

    public class PurchaseLimit
    {
        public int count { get; internal set; }
        public PurchaseLimitPeriod period { get; internal set; }

        internal PurchaseLimit(int count, PurchaseLimitPeriod period)
        {
            this.count = count;
            this.period = period;
        }
    }

    public class PaymentProviderProductMetadata : ProductMetadata
    {
        public bool hasWebshop { get; internal set; }
        public decimal? localizedWebshopPrice { get; internal set; }
        public PurchaseLimit purchaseLimit { get; internal set; }
        public string webshopPriceString { get; internal set; }

        internal PaymentProviderProductMetadata(ProductMetadata baseMeta) : base(baseMeta) { }
    }

    public static class GetAppleProductMetadataExtension
    {
        public static AppleProductMetadata GetAppleProductMetadata(this ProductMetadata productMetadata)
        {
            return productMetadata as AppleProductMetadata;
        }
    }

    public static class GetGoogleProductMetadataExtension
    {
        public static GoogleProductMetadata GetGoogleProductMetadata(this ProductMetadata productMetadata)
        {
            return productMetadata as GoogleProductMetadata;
        }
    }

    public static class GetPaymentProviderProductMetadataExtension
    {
        public static PaymentProviderProductMetadata GetPaymentProviderProductMetadata(this ProductMetadata productMetadata)
        {
            return productMetadata as PaymentProviderProductMetadata;
        }
    }

    [Serializable]
    public class PayoutDefinition
    {
        public const int MaxSubtypeLength = 64;
        public const int MaxDataLength = 1024;

        [SerializeField]
        private PayoutType m_Type = PayoutType.Other;
        [SerializeField]
        private string m_Subtype = string.Empty;
        [SerializeField]
        private double m_Quantity;
        [SerializeField]
        private string m_Data = string.Empty;

        public PayoutType type => m_Type;
        public string typeString => m_Type.ToString();
        public string subtype => m_Subtype;
        public double quantity => m_Quantity;
        public string data => m_Data;

        public PayoutDefinition() { }

        public PayoutDefinition(string subtype, double quantity)
            : this(PayoutType.Other, subtype, quantity, string.Empty) { }

        public PayoutDefinition(string subtype, double quantity, string data)
            : this(PayoutType.Other, subtype, quantity, data) { }

        public PayoutDefinition(string typeString, string subtype, double quantity)
            : this(typeString, subtype, quantity, string.Empty) { }

        public PayoutDefinition(string typeString, string subtype, double quantity, string data)
            : this(ParseType(typeString), subtype, quantity, data) { }

        public PayoutDefinition(PayoutType type, string subtype, double quantity)
            : this(type, subtype, quantity, string.Empty) { }

        public PayoutDefinition(PayoutType type, string subtype, double quantity, string data)
        {
            m_Type = type;
            m_Subtype = subtype ?? string.Empty;
            m_Quantity = quantity;
            m_Data = data ?? string.Empty;
        }

        private static PayoutType ParseType(string typeStr)
        {
            if (!string.IsNullOrEmpty(typeStr) && Enum.TryParse(typeStr, true, out PayoutType parsed))
                return parsed;
            return PayoutType.Other;
        }
    }

    public class ProductDefinition
    {
        private readonly List<PayoutDefinition> m_Payouts = new List<PayoutDefinition>();

        public string id { get; private set; }
        public string storeSpecificId { get; private set; }
        public ProductType type { get; private set; }
        public bool enabled { get; private set; }
        public string catalogListingId { get; private set; }
        public PayoutDefinition payout => m_Payouts.Count > 0 ? m_Payouts[0] : null;
        public IEnumerable<PayoutDefinition> payouts => m_Payouts;

        public ProductDefinition(string id, string storeSpecificId, ProductType type)
            : this(id, storeSpecificId, type, true, (IEnumerable<PayoutDefinition>)null) { }

        public ProductDefinition(string id, string storeSpecificId, ProductType type, bool enabled)
            : this(id, storeSpecificId, type, enabled, (IEnumerable<PayoutDefinition>)null) { }

        public ProductDefinition(string id, string storeSpecificId, ProductType type, bool enabled, IEnumerable<PayoutDefinition> payouts)
            : this(id, storeSpecificId, type, id, enabled, payouts) { }

        public ProductDefinition(string id, string storeSpecificId, ProductType type, bool enabled, PayoutDefinition payout)
            : this(id, storeSpecificId, type, id, enabled, payout != null ? new[] { payout } : null) { }

        public ProductDefinition(string id, ProductType type)
            : this(id, id, type, id, true, null) { }

        public ProductDefinition(string id, ProductType type, bool enabled, PayoutDefinition payout)
            : this(id, id, type, id, enabled, payout != null ? new[] { payout } : null) { }

        public ProductDefinition(
            string id,
            string storeSpecificId,
            ProductType type,
            string catalogListingId,
            bool enabled = true,
            IEnumerable<PayoutDefinition> payouts = null)
        {
            this.id = id;
            this.storeSpecificId = string.IsNullOrEmpty(storeSpecificId) ? id : storeSpecificId;
            this.type = type;
            this.catalogListingId = string.IsNullOrEmpty(catalogListingId) ? id : catalogListingId;
            this.enabled = enabled;
            if (payouts != null)
            {
                foreach (var p in payouts)
                {
                    if (p != null)
                        m_Payouts.Add(p);
                }
            }
        }

        public override bool Equals(object obj)
        {
            if (ReferenceEquals(this, obj))
                return true;
            if (obj is ProductDefinition other)
                return string.Equals(id, other.id, StringComparison.Ordinal);
            return false;
        }

        public override int GetHashCode()
        {
            return id != null ? StringComparer.Ordinal.GetHashCode(id) : 0;
        }

        public override string ToString()
        {
            return $"ProductDefinition(id={id}, storeSpecificId={storeSpecificId}, type={type})";
        }
    }

    public class CatalogListing
    {
        public string id { get; internal set; }
        public ProductDefinition definition { get; internal set; }
        public ProductMetadata metadata { get; internal set; }
        public bool availableToPurchase { get; internal set; }

        internal CatalogListing(string id, ProductDefinition definition, ProductMetadata metadata, bool availableToPurchase)
        {
            this.id = id;
            this.definition = definition;
            this.metadata = metadata;
            this.availableToPurchase = availableToPurchase;
        }
    }

    public class Product
    {
        private static readonly IReadOnlyDictionary<string, CatalogListing> s_EmptyListings =
            new Dictionary<string, CatalogListing>(0);

        public ProductDefinition definition { get; private set; }
        public ProductMetadata metadata { get; internal set; }
        public bool availableToPurchase { get; internal set; }
        public string transactionID { get; internal set; }
        public string appleOriginalTransactionID { get; internal set; }
        public bool appleProductIsRestored { get; internal set; }
        public bool hasReceipt => !string.IsNullOrEmpty(receipt);
        public string receipt { get; internal set; }
        public string StoreName { get; internal set; }
        public ProductType type => definition != null ? definition.type : ProductType.Unknown;
        public string uSku => definition != null ? definition.id : null;
        public IReadOnlyDictionary<string, CatalogListing> catalogListings { get; internal set; }

        internal Product(ProductDefinition definition, ProductMetadata metadata, string receipt = null, string storeName = null)
        {
            this.definition = definition;
            this.metadata = metadata ?? new ProductMetadata();
            this.receipt = receipt;
            StoreName = storeName;
            availableToPurchase = false;
            catalogListings = s_EmptyListings;
        }

        public override bool Equals(object obj)
        {
            if (ReferenceEquals(this, obj))
                return true;
            if (obj is Product other)
                return Equals(definition, other.definition);
            return false;
        }

        public override int GetHashCode()
        {
            return definition != null ? definition.GetHashCode() : 0;
        }

        public override string ToString()
        {
            return $"Product(id={definition?.id}, available={availableToPurchase}, price={metadata?.localizedPriceString})";
        }
    }

    [Obsolete("This API is deprecated. Please upgrade to the new APIs introduced in IAP v5. For more information, visit the IAP manual: https://docs.unity.com/ugs/en-us/manual/iap/manual/upgrade-to-iap-v5", false)]
    public class ProductCollection
    {
        private Dictionary<string, Product> m_IdToProduct;
        private Dictionary<string, Product> m_StoreSpecificIdToProduct;
        private Product[] m_Products;
        private HashSet<Product> m_ProductSet;

        public HashSet<Product> set => m_ProductSet;
        public Product[] all => m_Products;

        public ProductCollection()
        {
            m_Products = Array.Empty<Product>();
            m_ProductSet = new HashSet<Product>();
            m_IdToProduct = new Dictionary<string, Product>(StringComparer.Ordinal);
            m_StoreSpecificIdToProduct = new Dictionary<string, Product>(StringComparer.Ordinal);
        }

        internal ProductCollection(Product[] products)
        {
            m_Products = products ?? Array.Empty<Product>();
            m_ProductSet = new HashSet<Product>(m_Products);
            m_IdToProduct = new Dictionary<string, Product>(m_Products.Length, StringComparer.Ordinal);
            m_StoreSpecificIdToProduct = new Dictionary<string, Product>(m_Products.Length, StringComparer.Ordinal);
            for (int i = 0; i < m_Products.Length; i++)
            {
                Product p = m_Products[i];
                if (p?.definition == null) continue;
                if (!string.IsNullOrEmpty(p.definition.id))
                    m_IdToProduct[p.definition.id] = p;
                if (!string.IsNullOrEmpty(p.definition.storeSpecificId))
                    m_StoreSpecificIdToProduct[p.definition.storeSpecificId] = p;
            }
        }

        internal void AddProducts(IEnumerable<Product> additional)
        {
            if (additional == null) return;
            foreach (var p in additional)
            {
                if (p?.definition == null) continue;
                m_ProductSet.Add(p);
                if (!string.IsNullOrEmpty(p.definition.id))
                    m_IdToProduct[p.definition.id] = p;
                if (!string.IsNullOrEmpty(p.definition.storeSpecificId))
                    m_StoreSpecificIdToProduct[p.definition.storeSpecificId] = p;
            }
            m_Products = new Product[m_ProductSet.Count];
            m_ProductSet.CopyTo(m_Products);
        }

        public Product WithID(string id)
        {
            if (string.IsNullOrEmpty(id))
                return null;
            return m_IdToProduct.TryGetValue(id, out Product p) ? p : null;
        }

        public Product WithStoreSpecificID(string id)
        {
            if (string.IsNullOrEmpty(id))
                return null;
            return m_StoreSpecificIdToProduct.TryGetValue(id, out Product p) ? p : null;
        }
    }

    [Obsolete("This API is deprecated. Please upgrade to the new APIs introduced in IAP v5. For more information, visit the IAP manual: https://docs.unity.com/ugs/en-us/manual/iap/manual/upgrade-to-iap-v5", false)]
    public class IDs : IEnumerable<KeyValuePair<string, string>>
    {
        private readonly Dictionary<string, string> m_Dic = new Dictionary<string, string>(StringComparer.Ordinal);

        public IDs() { }

        public void Add(string id, params string[] stores)
        {
            if (stores == null) return;
            for (int i = 0; i < stores.Length; i++)
            {
                if (!string.IsNullOrEmpty(stores[i]))
                    m_Dic[stores[i]] = id;
            }
        }

        public void Add(string id, params object[] stores)
        {
            if (stores == null) return;
            for (int i = 0; i < stores.Length; i++)
            {
                if (stores[i] != null)
                    m_Dic[stores[i].ToString()] = id;
            }
        }

        internal string SpecificIDForStore(string store, string defaultValue)
        {
            if (!string.IsNullOrEmpty(store) && m_Dic.TryGetValue(store, out string val))
                return val;
            return defaultValue;
        }

        public IEnumerator<KeyValuePair<string, string>> GetEnumerator() => m_Dic.GetEnumerator();
        IEnumerator IEnumerable.GetEnumerator() => m_Dic.GetEnumerator();
    }

    [Serializable]
    public class StoreSpecificIds : IEnumerable, ISerializationCallbackReceiver
    {
        private readonly Dictionary<string, string> m_Dic = new Dictionary<string, string>(StringComparer.Ordinal);

        [FormerlySerializedAs("m_keys")]
        [SerializeField]
        private List<string> m_storeNames = new List<string>();

        [FormerlySerializedAs("m_values")]
        [SerializeField]
        private List<string> m_productIds = new List<string>();

        public StoreSpecificIds() { }

        public void Add(string id, params string[] stores)
        {
            if (stores == null) return;
            for (int i = 0; i < stores.Length; i++)
            {
                if (!string.IsNullOrEmpty(stores[i]))
                    m_Dic[stores[i]] = id;
            }
        }

        public void Add(string id, params object[] stores)
        {
            if (stores == null) return;
            for (int i = 0; i < stores.Length; i++)
            {
                if (stores[i] != null)
                    m_Dic[stores[i].ToString()] = id;
            }
        }

        internal string SpecificIDForStore(string store, string defaultValue)
        {
            if (!string.IsNullOrEmpty(store) && m_Dic.TryGetValue(store, out string val))
                return val;
            return defaultValue;
        }

        public IEnumerator<KeyValuePair<string, string>> GetEnumerator() => m_Dic.GetEnumerator();
        IEnumerator IEnumerable.GetEnumerator() => m_Dic.GetEnumerator();

        public void OnBeforeSerialize()
        {
            if (m_storeNames == null) m_storeNames = new List<string>();
            if (m_productIds == null) m_productIds = new List<string>();
            m_storeNames.Clear();
            m_productIds.Clear();
            foreach (var kv in m_Dic)
            {
                m_storeNames.Add(kv.Key);
                m_productIds.Add(kv.Value);
            }
        }

        public void OnAfterDeserialize()
        {
            m_Dic.Clear();
            if (m_storeNames == null || m_productIds == null)
                return;
            int count = Math.Min(m_storeNames.Count, m_productIds.Count);
            for (int i = 0; i < count; i++)
            {
                if (!string.IsNullOrEmpty(m_storeNames[i]))
                    m_Dic[m_storeNames[i]] = m_productIds[i];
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
    public class Price : ISerializationCallbackReceiver
    {
        [NonSerialized]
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
                try
                {
                    value = new decimal(data);
                    return;
                }
                catch
                {
                }
            }
            value = (decimal)num;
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
            set => st = value != null && value.Length > MaxSubtypeLength ? value.Substring(0, MaxSubtypeLength) : (value ?? string.Empty);
        }

        public double quantity
        {
            get => q;
            set => q = value;
        }

        public string data
        {
            get => d;
            set => d = value != null && value.Length > MaxDataLength ? value.Substring(0, MaxDataLength) : (value ?? string.Empty);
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

        [SerializeField]
        private List<ProductCatalogPayout> payouts = new List<ProductCatalogPayout>();

        public IList<ProductCatalogPayout> Payouts => payouts;
        public ICollection<StoreID> allStoreIDs => storeIDs;
        public ICollection<LocalizedProductDescription> translatedDescriptions => descriptions;

        public bool HasAvailableLocale
        {
            get
            {
                int total = Enum.GetValues(typeof(TranslationLocale)).Length;
                return descriptions.Count + 1 < total;
            }
        }

        public TranslationLocale NextAvailableLocale
        {
            get
            {
                var values = (TranslationLocale[])Enum.GetValues(typeof(TranslationLocale));
                for (int i = 0; i < values.Length; i++)
                {
                    TranslationLocale loc = values[i];
                    if (defaultDescription != null && defaultDescription.googleLocale == loc)
                        continue;
                    if (GetDescription(loc) == null)
                        return loc;
                }
                return TranslationLocale.en_US;
            }
        }

        public ProductCatalogItem() { }

        public void AddPayout()
        {
            payouts.Add(new ProductCatalogPayout());
        }

        public void RemovePayout(ProductCatalogPayout payout)
        {
            payouts.Remove(payout);
        }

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
            };

            if (storeIDs != null)
            {
                for (int i = 0; i < storeIDs.Count; i++)
                {
                    if (storeIDs[i] != null)
                        copy.storeIDs.Add(new StoreID(storeIDs[i].store, storeIDs[i].id));
                }
            }

            if (descriptions != null)
            {
                for (int i = 0; i < descriptions.Count; i++)
                {
                    if (descriptions[i] != null)
                        copy.descriptions.Add(descriptions[i].Clone());
                }
            }

            if (payouts != null)
            {
                for (int i = 0; i < payouts.Count; i++)
                {
                    if (payouts[i] != null)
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
            }

            return copy;
        }

        public void SetStoreID(string aStore, string aId)
        {
            if (storeIDs == null) storeIDs = new List<StoreID>();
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
            if (storeIDs == null || string.IsNullOrEmpty(store))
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
            if (storeIds == null) return;
            foreach (var sid in storeIds)
            {
                if (sid != null && !string.IsNullOrEmpty(sid.id))
                    storeIDs.Add(new StoreID(sid.store, sid.id));
            }
        }

        public LocalizedProductDescription GetDescription(TranslationLocale locale)
        {
            if (descriptions == null) return null;
            for (int i = 0; i < descriptions.Count; i++)
            {
                if (descriptions[i].googleLocale == locale)
                    return descriptions[i];
            }
            return null;
        }

        public LocalizedProductDescription GetOrCreateDescription(TranslationLocale locale)
        {
            var existing = GetDescription(locale);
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
            if (descriptions == null) return;
            for (int i = descriptions.Count - 1; i >= 0; i--)
            {
                if (descriptions[i].googleLocale == locale)
                    descriptions.RemoveAt(i);
            }
        }
    }

    public interface IProductCatalogImpl
    {
        ProductCatalog LoadDefaultCatalog();
    }

    internal sealed class DefaultProductCatalogImpl : IProductCatalogImpl
    {
        public ProductCatalog LoadDefaultCatalog()
        {
            var asset = Resources.Load<TextAsset>("IAPProductCatalog");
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
        public bool enableCodelessAutoInitialization;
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

        public bool IsEmpty()
        {
            if (products == null)
                return true;
            for (int i = 0; i < products.Count; i++)
            {
                if (products[i] != null && !string.IsNullOrEmpty(products[i].id))
                    return false;
            }
            return true;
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

        public static string Serialize(ProductCatalog catalog)
        {
            return catalog == null ? string.Empty : JsonUtility.ToJson(catalog);
        }

        public static ProductCatalog Deserialize(string catalogJSON)
        {
            if (string.IsNullOrEmpty(catalogJSON))
                return new ProductCatalog();
            var catalog = JsonUtility.FromJson<ProductCatalog>(catalogJSON);
            return catalog ?? new ProductCatalog();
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
                s_Instance = new DefaultProductCatalogImpl();
            return s_Instance.LoadDefaultCatalog();
        }
    }

    public class CatalogProvider : ICatalogProvider
    {
        private readonly Dictionary<string, ProductDefinition> m_Products = new Dictionary<string, ProductDefinition>(StringComparer.Ordinal);
        private readonly Dictionary<string, StoreSpecificIds> m_StoreIds = new Dictionary<string, StoreSpecificIds>(StringComparer.Ordinal);
        private readonly List<string> m_Order = new List<string>();

        public CatalogProvider() { }

        public void AddProduct(string id, ProductType type)
        {
            AddProduct(id, type, null, (IEnumerable<PayoutDefinition>)null);
        }

        public void AddProduct(string id, ProductType type, StoreSpecificIds storeIDs)
        {
            AddProduct(id, type, storeIDs, (IEnumerable<PayoutDefinition>)null);
        }

        public void AddProduct(string id, ProductType type, StoreSpecificIds storeIDs, PayoutDefinition payout)
        {
            AddProduct(id, type, storeIDs, payout != null ? new[] { payout } : null);
        }

        public void AddProduct(string id, ProductType type, StoreSpecificIds storeIDs, IEnumerable<PayoutDefinition> payouts)
        {
            if (string.IsNullOrEmpty(id))
                return;
            if (!m_Products.ContainsKey(id))
                m_Order.Add(id);
            m_Products[id] = new ProductDefinition(id, id, type, id, true, payouts);
            if (storeIDs != null)
                m_StoreIds[id] = storeIDs;
        }

        public void AddProducts(IEnumerable<ProductDefinition> productsDefinitions, Dictionary<string, StoreSpecificIds> storeIDsByProductId)
        {
            if (productsDefinitions == null)
                return;
            foreach (var def in productsDefinitions)
            {
                if (def == null || string.IsNullOrEmpty(def.id))
                    continue;
                if (!m_Products.ContainsKey(def.id))
                    m_Order.Add(def.id);
                m_Products[def.id] = def;
                if (storeIDsByProductId != null && storeIDsByProductId.TryGetValue(def.id, out StoreSpecificIds ids) && ids != null)
                    m_StoreIds[def.id] = ids;
            }
        }

        public List<ProductDefinition> GetProducts(string storeName = null)
        {
            string resolvedStore = string.IsNullOrEmpty(storeName) ? DefaultStoreHelper.GetDefaultStoreName() : storeName;
            var result = new List<ProductDefinition>(m_Order.Count);
            for (int i = 0; i < m_Order.Count; i++)
            {
                string id = m_Order[i];
                ProductDefinition baseDef = m_Products[id];
                string storeSpecificId = baseDef.storeSpecificId;
                if (m_StoreIds.TryGetValue(id, out StoreSpecificIds sids) && sids != null)
                {
                    storeSpecificId = sids.SpecificIDForStore(resolvedStore, baseDef.storeSpecificId);
                }
                result.Add(new ProductDefinition(baseDef.id, storeSpecificId, baseDef.type, baseDef.catalogListingId, baseDef.enabled, baseDef.payouts));
            }
            return result;
        }

        public void FetchProducts(Action<List<ProductDefinition>> callback)
        {
            FetchProducts(callback, null);
        }

        public void FetchProducts(Action<List<ProductDefinition>> callback, string storeName)
        {
            callback?.Invoke(GetProducts(storeName));
        }
    }

    public class SimpleCatalogProvider : IBaseCatalogProvider
    {
        private readonly Action<Action<List<ProductDefinition>>> m_Func;

        public SimpleCatalogProvider(Action<Action<List<ProductDefinition>>> func)
        {
            m_Func = func;
        }

        public void FetchProducts(Action<List<ProductDefinition>> callback)
        {
            m_Func?.Invoke(callback);
        }
    }

    public sealed class FetchRemoteCatalogResult
    {
        public bool Success;
        public Exception Exception;

        public FetchRemoteCatalogResult() { }
    }

    public class RemoteCatalogProvider : IRemoteCatalogProvider
    {
        private readonly List<ProductDefinition> m_CachedProducts = new List<ProductDefinition>();

        public RemoteCatalogProvider() { }

        public Task<FetchRemoteCatalogResult> FetchRemoteCatalog()
        {
            return Task.FromResult(new FetchRemoteCatalogResult
            {
                Success = false,
                Exception = new InvalidOperationException("Remote catalog service is unavailable offline.")
            });
        }

        public List<ProductDefinition> GetProducts(string storeName = null)
        {
            return new List<ProductDefinition>(m_CachedProducts);
        }

        public void FetchProducts(Action<List<ProductDefinition>> callback)
        {
            FetchProducts(callback, null);
        }

        public void FetchProducts(Action<List<ProductDefinition>> callback, string storeName)
        {
            callback?.Invoke(GetProducts(storeName));
        }
    }

    public sealed class CheckoutResult
    {
        public CheckoutCloseReason CloseReason { get; }
        public string FinalUrl { get; }
        public string Error { get; }

        public CheckoutResult(CheckoutCloseReason closeReason, string finalUrl = null, string error = null)
        {
            CloseReason = closeReason;
            FinalUrl = finalUrl;
            Error = error;
        }
    }

    public class EligiblePaymentProviders
    {
        public IReadOnlyList<string> Providers { get; }
        public bool PaymentOptionPopupEnabled { get; }

        public EligiblePaymentProviders(IReadOnlyList<string> providers, bool paymentOptionPopupEnabled = true)
        {
            Providers = providers ?? Array.Empty<string>();
            PaymentOptionPopupEnabled = paymentOptionPopupEnabled;
        }
    }

    public class PaymentProviderComplianceContext
    {
        public ICart Cart { get; internal set; }

        internal PaymentProviderComplianceContext(ICart cart)
        {
            Cart = cart;
        }
    }

    public class PurchaseEligibility
    {
        public string CatalogListingId { get; internal set; }
        public bool Eligible { get; internal set; }
        public string FailureMessage { get; internal set; }
        public PurchaseEligibilityFailureReason? FailureReason { get; internal set; }
        public DateTime? NextEligibleAt { get; internal set; }
        public int? Remaining { get; internal set; }
    }

    public readonly struct PurchaseOption
    {
        public string StoreName { get; }
        public string CatalogListingId { get; }
        public string Badge { get; }

        public PurchaseOption(string storeName, string catalogListingId, string badge = null)
        {
            StoreName = storeName;
            CatalogListingId = catalogListingId;
            Badge = badge;
        }
    }
}

namespace UnityEngine.Purchasing.Extension
{
    public interface IBaseCatalogProvider
    {
        void FetchProducts(Action<List<ProductDefinition>> callback);
    }

    public interface ICatalogProvider : IBaseCatalogProvider
    {
        void AddProduct(string id, ProductType type);
        void AddProduct(string id, ProductType type, StoreSpecificIds storeIDs);
        void AddProduct(string id, ProductType type, StoreSpecificIds storeIDs, IEnumerable<PayoutDefinition> payouts);
        void AddProduct(string id, ProductType type, StoreSpecificIds storeIDs, PayoutDefinition payout);
        void AddProducts(IEnumerable<ProductDefinition> products, Dictionary<string, StoreSpecificIds> storeIDsByProductId = null);
        void FetchProducts(Action<List<ProductDefinition>> callback, string storeName);
        List<ProductDefinition> GetProducts(string storeName = null);
    }

    public interface IRemoteCatalogProvider : IBaseCatalogProvider
    {
        Task<FetchRemoteCatalogResult> FetchRemoteCatalog();
        void FetchProducts(Action<List<ProductDefinition>> callback, string storeName);
        List<ProductDefinition> GetProducts(string storeName = null);
    }

    public class ProductDescription
    {
        public string storeSpecificId { get; private set; }
        public ProductType type;
        public ProductMetadata metadata { get; private set; }
        public string receipt { get; private set; }
        public string transactionId { get; set; }
        public string catalogListingId { get; private set; }

        public ProductDescription(string id, ProductMetadata metadata)
            : this(id, metadata, null, null, ProductType.Consumable) { }

        public ProductDescription(string id, ProductMetadata metadata, string catalogListingId)
            : this(id, metadata, null, null, ProductType.Consumable)
        {
            this.catalogListingId = catalogListingId;
        }

        public ProductDescription(string id, ProductMetadata metadata, string receipt, string transactionId)
            : this(id, metadata, receipt, transactionId, ProductType.Consumable) { }

        public ProductDescription(string id, ProductMetadata metadata, string receipt, string transactionId, ProductType type)
        {
            storeSpecificId = id;
            this.metadata = metadata;
            this.receipt = receipt;
            this.transactionId = transactionId;
            this.type = type;
            catalogListingId = id;
        }

        public override string ToString()
        {
            return $"ProductDescription(storeSpecificId={storeSpecificId}, type={type})";
        }
    }
}
