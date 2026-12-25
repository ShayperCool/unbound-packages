// Clean-room Unbound implementation of UnityEngine.Purchasing core models (MIT License)

using System;
using System.Collections;
using System.Collections.Generic;
using System.Runtime.CompilerServices;

[assembly: InternalsVisibleTo("UnityEngine.Purchasing.Stores")]
[assembly: InternalsVisibleTo("UnityEngine.Purchasing.Codeless")]
[assembly: InternalsVisibleTo("UnityEditor.Purchasing")]

namespace UnityEngine.Purchasing
{
    public enum ProductType
    {
        Consumable = 0,
        NonConsumable = 1,
        Subscription = 2,
    }

    public enum PayoutType
    {
        Other = 0,
        Currency = 1,
        Item = 2,
        Resource = 3,
    }

    public enum InitializationFailureReason
    {
        PurchasingUnavailable = 0,
        NoProductsAvailable = 1,
        AppNotKnown = 2,
    }

    public enum PurchaseFailureReason
    {
        PurchasingUnavailable = 0,
        ExistingPurchasePending = 1,
        ProductUnavailable = 2,
        SignatureInvalid = 3,
        UserCancelled = 4,
        PaymentDeclined = 5,
        DuplicateTransaction = 6,
        Unknown = 7,
    }

    public enum PurchaseProcessingResult
    {
        Complete = 0,
        Pending = 1,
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
            : this(PayoutType.Other, subtype, quantity, string.Empty)
        {
        }

        public PayoutDefinition(string subtype, double quantity, string data)
            : this(PayoutType.Other, subtype, quantity, data)
        {
        }

        public PayoutDefinition(string typeString, string subtype, double quantity)
            : this(typeString, subtype, quantity, string.Empty)
        {
        }

        public PayoutDefinition(string typeString, string subtype, double quantity, string data)
            : this(ParsePayoutType(typeString), subtype, quantity, data)
        {
        }

        public PayoutDefinition(PayoutType type, string subtype, double quantity)
            : this(type, subtype, quantity, string.Empty)
        {
        }

        public PayoutDefinition(PayoutType type, string subtype, double quantity, string data)
        {
            if (subtype != null && subtype.Length > MaxSubtypeLength)
                throw new ArgumentException($"Payout subtype length exceeds maximum of {MaxSubtypeLength} characters.", nameof(subtype));
            if (data != null && data.Length > MaxDataLength)
                throw new ArgumentException($"Payout data length exceeds maximum of {MaxDataLength} characters.", nameof(data));

            m_Type = type;
            m_Subtype = subtype ?? string.Empty;
            m_Quantity = quantity;
            m_Data = data ?? string.Empty;
        }

        private static PayoutType ParsePayoutType(string typeString)
        {
            if (!string.IsNullOrEmpty(typeString) && Enum.TryParse(typeString, true, out PayoutType parsed))
                return parsed;
            return PayoutType.Other;
        }
    }

    public class IDs : IEnumerable<KeyValuePair<string, string>>
    {
        private readonly Dictionary<string, string> m_Dic = new Dictionary<string, string>(StringComparer.Ordinal);

        public IDs() { }

        public void Add(string id, params string[] stores)
        {
            if (stores == null)
                return;
            for (int i = 0; i < stores.Length; i++)
            {
                string store = stores[i];
                if (store != null)
                    m_Dic[store] = id;
            }
        }

        public void Add(string id, params object[] stores)
        {
            if (stores == null)
                return;
            for (int i = 0; i < stores.Length; i++)
            {
                if (stores[i] != null)
                    m_Dic[stores[i].ToString()] = id;
            }
        }

        internal string SpecificIDForStore(string store, string defaultValue)
        {
            if (store == null)
                throw new ArgumentNullException(nameof(store));
            if (m_Dic.TryGetValue(store, out string mapped) && !string.IsNullOrEmpty(mapped))
                return mapped;
            return defaultValue;
        }

        public IEnumerator<KeyValuePair<string, string>> GetEnumerator()
        {
            return m_Dic.GetEnumerator();
        }

        IEnumerator IEnumerable.GetEnumerator()
        {
            return m_Dic.GetEnumerator();
        }
    }

    public class ProductDefinition
    {
        private readonly List<PayoutDefinition> m_Payouts = new List<PayoutDefinition>();

        public string id { get; private set; }
        public string storeSpecificId { get; private set; }
        public ProductType type { get; private set; }
        public bool enabled { get; private set; }
        public PayoutDefinition payout => m_Payouts.Count > 0 ? m_Payouts[0] : null;
        public IEnumerable<PayoutDefinition> payouts => m_Payouts;

        public ProductDefinition(string id, string storeSpecificId, ProductType type)
            : this(id, storeSpecificId, type, true, (IEnumerable<PayoutDefinition>)null)
        {
        }

        public ProductDefinition(string id, string storeSpecificId, ProductType type, bool enabled)
            : this(id, storeSpecificId, type, enabled, (IEnumerable<PayoutDefinition>)null)
        {
        }

        public ProductDefinition(string id, string storeSpecificId, ProductType type, bool enabled, IEnumerable<PayoutDefinition> payouts)
        {
            this.id = id;
            this.storeSpecificId = string.IsNullOrEmpty(storeSpecificId) ? id : storeSpecificId;
            this.type = type;
            this.enabled = enabled;
            if (payouts != null)
            {
                foreach (PayoutDefinition p in payouts)
                {
                    if (p != null)
                        m_Payouts.Add(p);
                }
            }
        }

        public ProductDefinition(string id, string storeSpecificId, ProductType type, bool enabled, PayoutDefinition payout)
            : this(id, storeSpecificId, type, enabled, (IEnumerable<PayoutDefinition>)null)
        {
            if (payout != null)
                m_Payouts.Add(payout);
        }

        public ProductDefinition(string id, ProductType type)
            : this(id, id, type, true, (IEnumerable<PayoutDefinition>)null)
        {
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
    }

    public class Product
    {
        public ProductDefinition definition { get; private set; }
        public ProductMetadata metadata { get; internal set; }
        public bool availableToPurchase { get; internal set; }
        public string transactionID { get; internal set; }
        public string appleOriginalTransactionID { get; internal set; }
        public bool appleProductIsRestored { get; internal set; }
        public bool hasReceipt => !string.IsNullOrEmpty(receipt);
        public string receipt { get; internal set; }

        internal Product(ProductDefinition definition, ProductMetadata metadata, string receipt = null)
        {
            this.definition = definition;
            this.metadata = metadata ?? new ProductMetadata();
            this.receipt = receipt;
        }

        public override bool Equals(object obj)
        {
            if (ReferenceEquals(this, obj))
                return true;
            if (obj is Product other)
                return definition != null ? definition.Equals(other.definition) : other.definition == null;
            return false;
        }

        public override int GetHashCode()
        {
            return definition != null ? definition.GetHashCode() : 0;
        }
    }

    public class ProductCollection
    {
        private Dictionary<string, Product> m_IdToProduct;
        private Dictionary<string, Product> m_StoreSpecificIdToProduct;
        private Product[] m_Products;
        private HashSet<Product> m_ProductSet;

        public HashSet<Product> set => m_ProductSet;
        public Product[] all => m_Products;

        internal ProductCollection(Product[] products)
        {
            m_Products = products ?? Array.Empty<Product>();
            int count = m_Products.Length;
            m_ProductSet = new HashSet<Product>(count);
            m_IdToProduct = new Dictionary<string, Product>(count, StringComparer.Ordinal);
            m_StoreSpecificIdToProduct = new Dictionary<string, Product>(count, StringComparer.Ordinal);

            for (int i = 0; i < count; i++)
            {
                Product p = m_Products[i];
                if (p == null) continue;
                m_ProductSet.Add(p);
                if (p.definition != null)
                {
                    if (p.definition.id != null)
                        m_IdToProduct[p.definition.id] = p;
                    if (p.definition.storeSpecificId != null)
                        m_StoreSpecificIdToProduct[p.definition.storeSpecificId] = p;
                }
            }
        }

        internal void AddProducts(IEnumerable<Product> additional)
        {
            if (additional == null)
                return;

            bool changed = false;
            foreach (Product p in additional)
            {
                if (p == null) continue;
                if (m_ProductSet.Add(p))
                    changed = true;

                if (p.definition != null)
                {
                    if (p.definition.id != null)
                        m_IdToProduct[p.definition.id] = p;
                    if (p.definition.storeSpecificId != null)
                        m_StoreSpecificIdToProduct[p.definition.storeSpecificId] = p;
                }
            }

            if (changed)
            {
                var updated = new Product[m_ProductSet.Count];
                m_ProductSet.CopyTo(updated);
                m_Products = updated;
            }
        }

        public Product WithID(string id)
        {
            if (id == null)
                throw new ArgumentNullException(nameof(id));
            return m_IdToProduct.TryGetValue(id, out Product product) ? product : null;
        }

        public Product WithStoreSpecificID(string id)
        {
            if (id == null)
                return null;
            return m_StoreSpecificIdToProduct.TryGetValue(id, out Product product) ? product : null;
        }
    }

    public class PurchaseEventArgs
    {
        public Product purchasedProduct { get; private set; }

        internal PurchaseEventArgs(Product purchasedProduct)
        {
            this.purchasedProduct = purchasedProduct;
        }
    }

    public class PurchaseFailedEventArgs
    {
        public Product purchasedProduct { get; private set; }
        public PurchaseFailureReason reason { get; private set; }
        public string message { get; private set; }

        internal PurchaseFailedEventArgs(Product purchasedProduct, PurchaseFailureReason reason, string message)
        {
            this.purchasedProduct = purchasedProduct;
            this.reason = reason;
            this.message = message;
        }
    }

    [Serializable]
    public class UnifiedReceipt
    {
        public string Payload;
        public string Store;
        public string TransactionID;

        public UnifiedReceipt() { }
    }

    [Serializable]
    internal class GoogleReceipt
    {
        public string json;
        public string signature;
    }
}
