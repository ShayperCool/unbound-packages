// Clean-room Unbound implementation of StoreController, Services, and FakeStore core (MIT License)

using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Threading;
using System.Threading.Tasks;
using Purchasing.Utilities;
using UnityEngine;
using UnityEngine.Purchasing.Extension;
using UnityEngine.Purchasing.PaymentProviders;
using UnityEngine.Purchasing.Security;

namespace UnityEngine.Purchasing.Extension
{
    public interface IReadOnlyProductCache
    {
        ReadOnlyObservableCollection<Product> GetProducts();
        Product Find(string uSku);
        Product FindOrDefault(string uSku);
        Product FindByStoreSpecificId(string storeSpecificId);
        Product FindByCatalogListingId(string catalogListingId);
    }

    public interface IStoreProductsCallback
    {
        void OnProductsFetched(IReadOnlyList<ProductDescription> products);
        void OnProductsFetchFailed(ProductFetchFailureDescription failureDescription);
    }

    internal interface IStore
    {
        void Connect();
        void FetchProducts(IReadOnlyCollection<ProductDefinition> products);
        void Purchase(ICart cart);
        void FinishTransaction(PendingOrder pendingOrder);
        void FetchPurchases();
        void CheckEntitlement(ProductDefinition product);
    }

    public abstract class Store : IStore
    {
        public IStoreConnectCallback ConnectCallback;
        public IStoreProductsCallback ProductsCallback;
        public IStorePurchaseCallback PurchaseCallback;
        public IStorePurchaseConfirmCallback ConfirmCallback;
        public IStorePurchaseFetchCallback PurchaseFetchCallback;
        public IStoreCheckEntitlementCallback EntitlementCallback;
        public IOnEntitlementRevokedCallback EntitlementRevokedCallback;

        internal IReadOnlyProductCache m_ReadOnlyProductCache;
        protected IReadOnlyProductCache ReadOnlyProductCache => m_ReadOnlyProductCache;

        protected Store() { }

        public abstract void Connect();
        public abstract void FetchProducts(IReadOnlyCollection<ProductDefinition> products);
        public abstract void Purchase(ICart cart);
        public abstract void FinishTransaction(PendingOrder pendingOrder);
        public abstract void FetchPurchases();
        public abstract void CheckEntitlement(ProductDefinition product);

        public virtual void SetStoreConnectionCallback(IStoreConnectCallback storeConnectCallback) => ConnectCallback = storeConnectCallback;
        public virtual void SetProductsCallback(IStoreProductsCallback productsCallback) => ProductsCallback = productsCallback;
        public virtual void SetPurchaseCallback(IStorePurchaseCallback purchaseCallback) => PurchaseCallback = purchaseCallback;
        public virtual void SetPurchaseConfirmCallback(IStorePurchaseConfirmCallback confirmCallback) => ConfirmCallback = confirmCallback;
        public virtual void SetPurchaseFetchCallback(IStorePurchaseFetchCallback fetchPurchaseCallback) => PurchaseFetchCallback = fetchPurchaseCallback;
        public virtual void SetEntitlementCheckCallback(IStoreCheckEntitlementCallback entitlementCallback) => EntitlementCallback = entitlementCallback;
        public virtual void SetOnRevokedEntitlementCallback(IOnEntitlementRevokedCallback entitlementRevokedCallback) => EntitlementRevokedCallback = entitlementRevokedCallback;
    }
}

namespace UnityEngine.Purchasing
{
    public interface IStoreConnectCallback
    {
        void OnStoreConnectionSucceeded();
        void OnStoreConnectionFailed(StoreConnectionFailureDescription failureDescription);
    }

    public interface IStorePurchaseCallback
    {
        void OnPurchaseSucceeded(PendingOrder order);
        void OnPurchaseFailed(FailedOrder failedOrder);
        void OnPurchaseDeferred(DeferredOrder deferredOrder);
    }

    public interface IStorePurchaseConfirmCallback
    {
        void OnConfirmOrderSucceeded(string transactionId);
        void OnConfirmOrderFailed(FailedOrder failedOrder);
    }

    public interface IStorePurchaseFetchCallback
    {
        void OnAllPurchasesRetrieved(IReadOnlyList<Order> orders);
        void OnPurchasesRetrievalFailed(PurchasesFetchFailureDescription failureReason);
    }

    public interface IStoreCheckEntitlementCallback
    {
        void OnCheckEntitlement(ProductDefinition productDefinition, EntitlementStatus status, string message = null);
    }

    public interface IOnEntitlementRevokedCallback
    {
        void onEntitlementRevoked(string productId);
    }

    public interface INativeStore
    {
        void Connect();
        void FetchProducts(string json);
        void Purchase(string productJson, string optionsJson);
        void FinishTransaction(string productJSON, string transactionID);
        void FetchExistingPurchases();
        bool CheckEntitlement(string productJSON);
    }

    public interface IStoreWrapper
    {
        Store instance { get; }
        string name { get; }
        ConnectionState GetStoreConnectionState();
    }

    public interface IStoreServiceExtension { }
    public interface IProductServiceExtension { }
    public interface IPurchaseServiceExtension { }

    public interface IAppleStoreExtendedService : IStoreServiceExtension
    {
        bool canMakePayments { get; }
        void ClearTransactionLog();
        void ClearTransactionLog(bool debugOnly);
        void FetchStorefront(Action<AppleStorefront> successCallback, Action<string> errorCallback);
        void SetAppAccountToken(Guid appAccountToken);
    }

    public interface IAppleStoreExtendedProductService : IProductServiceExtension
    {
        void FetchStorePromotionOrder(Action<List<Product>> successCallback, Action<string> errorCallback);
        void FetchStorePromotionVisibility(Product product, Action<string, AppleStorePromotionVisibility> successCallback, Action<string> errorCallback);
        void FetchStorePromotionVisibility(string catalogListingId, Action<string, AppleStorePromotionVisibility> successCallback, Action<string> errorCallback);
        Dictionary<string, string> GetIntroductoryPriceDictionary();
        Dictionary<string, string> GetProductDetails();
        void SetStorePromotionOrder(List<Product> products);
        void SetStorePromotionOrder(List<string> catalogListingIds);
        void SetStorePromotionVisibility(Product product, AppleStorePromotionVisibility visible);
        void SetStorePromotionVisibility(string catalogListingId, AppleStorePromotionVisibility visible);
    }

    public interface IAppleStoreExtendedPurchaseService : IPurchaseServiceExtension
    {
        string appReceipt { get; }
        bool simulateAskToBuy { get; set; }
        event Action<string> OnEntitlementRevoked;
        event Action<Product> OnPromotionalPurchaseIntercepted;
        void ContinuePromotionalPurchases();
        void PresentCodeRedemptionSheet();
        void RefreshAppReceipt(Action<string> successCallback, Action<string> errorCallback);
        void SetRefreshAppReceipt(bool refreshAppReceipt);
    }

    public interface IGooglePlayStoreConnectionUseCase
    {
        void EndConnection();
    }

    public interface IGooglePlayStoreExtendedService : IStoreServiceExtension
    {
        void EndConnection();
        void SetObfuscatedAccountId(string accountId);
        void SetObfuscatedProfileId(string profileId);
    }

    public interface IGooglePlayStoreExtendedPurchaseService : IPurchaseServiceExtension
    {
        event Action<DeferredPaymentUntilRenewalDateOrder> OnDeferredPaymentUntilRenewalDate;
        string GetObfuscatedAccountId(Order order);
        string GetObfuscatedProfileId(Order order);
        GooglePurchaseState? GetPurchaseState(Order order);
        bool IsOrderDeferred(Order order);
        void UpgradeDowngradeSubscription(Order currentOrder, Product newProduct, GooglePlayReplacementMode desiredReplacementMode);
        void UpgradeDowngradeSubscription(Order currentOrder, string newCatalogListingId, GooglePlayReplacementMode desiredReplacementMode);
        void UpgradeDowngradeSubscription(Product oldProduct, Product newProduct);
        void UpgradeDowngradeSubscription(Product oldProduct, Product newProduct, GooglePlayProrationMode desiredProrationMode);
        void UpgradeDowngradeSubscription(Product oldProduct, Product newProduct, GooglePlayReplacementMode desiredReplacementMode);
    }

    public interface IWebViewLauncher
    {
        Task<CheckoutResult> LaunchAsync(string url, CancellationToken ct);
    }

    public interface IDeepLinkService
    {
        event Action OnAuthenticationFailed;
        event Action<string> OnDeepLinkActivated;
    }

    internal sealed class DefaultDeepLinkService : IDeepLinkService
    {
        public event Action OnAuthenticationFailed { add { } remove { } }
        public event Action<string> OnDeepLinkActivated { add { } remove { } }
    }

    public static class DeepLinkManager
    {
        private static readonly IDeepLinkService s_Instance = new DefaultDeepLinkService();
        public static IDeepLinkService GetDeepLinkService() => s_Instance;
    }

    public interface IPaymentOptionProvider : IDisposable
    {
        public const string NativeAlias = "native";
        public const string WebshopAlias = "webshop";

        IReadOnlyCollection<string> SupportedLocales => Array.Empty<string>();
        void ApplyAutomaticLayout() { }
        void ApplyBottomAnchoredLayout() { }
        void ApplyCenteredLayout() { }
        void ApplyDarkTheme();
        void ApplyLightTheme();
        void SetLocale(string localeTag) { }
        Task<PurchaseOption?> ShowPurchaseOption(IReadOnlyList<PurchaseOption> options);
        Task<string> ShowPurchaseOption(string catalogListingId);
        bool ValidatePurchaseOption(IReadOnlyList<PurchaseOption> options);
        Task<bool> ValidatePurchaseOption(string catalogListingId);
    }

    public interface IPaymentProvidersExtendedService : IStoreServiceExtension
    {
        Task<EligiblePaymentProviders> GetEligiblePaymentProviders();
        IPaymentOptionProvider GetPaymentOptionProviderUGUI() => null;
        Task<IReadOnlyDictionary<string, PurchaseEligibility>> GetPurchaseEligibility(IReadOnlyList<string> catalogListingIds);
        void SetCheckoutPresentationMode(CheckoutPresentationMode mode);
        void SetDeepLinkScheme(string scheme);
        void SetWebViewLauncher(IWebViewLauncher launcher);
        void SetWebshopPresentationMode(CheckoutPresentationMode mode);
    }

    public interface IPaymentProvidersExtendedPurchaseService : IPurchaseServiceExtension
    {
        Task<string> GenerateURL(string catalogListingId, IReadOnlyList<PaymentProviderToken> externalTokens = null);
        void Purchase(ICart cart, string paymentProviderName);
        void PurchaseProduct(string catalogListingId, string paymentProviderName);
        Task RedirectToWebshop(string catalogListingId = null, IReadOnlyList<PaymentProviderToken> externalTokens = null);
        void SetComplianceCheck(Func<PaymentProviderComplianceContext, Task<bool>> complianceCheck);
        void SetCustomMetadata(IReadOnlyDictionary<string, string> customMetadata);
        void SetCustomReferenceId(string customReferenceId);
        void SetPaymentProviderOverride(string paymentProviderOverride);
    }

    public interface IStoreService
    {
        IAppleStoreExtendedService Apple { get; }
        IGooglePlayStoreExtendedService Google { get; }
        IPaymentProvidersExtendedService PaymentProviders => null;

        event Action OnStoreConnected;
        event Action<StoreConnectionFailureDescription> OnStoreDisconnected;
        event Action OnAuthAccountChanged { add { } remove { } }

        Task Connect();
        ConnectionState GetConnectionState() => ConnectionState.Disconnected;
        void SetStoreReconnectionRetryPolicyOnDisconnection(IRetryPolicy retryPolicy);
    }

    public interface IProductService
    {
        IAppleStoreExtendedProductService Apple { get; }

        event Action<List<Product>> OnProductsFetched;
        event Action<ProductFetchFailed> OnProductsFetchFailed;

        void FetchProducts(List<ProductDefinition> productDefinitions, IRetryPolicy retryPolicy = null);
        void FetchProductsWithNoRetries(List<ProductDefinition> productDefinitions);
        ReadOnlyObservableCollection<Product> GetProducts();
        Product GetProductById(string productId);
        Product GetProductByCatalogListingId(string catalogListingId) => GetProductById(catalogListingId);
    }

    public interface IPurchaseService
    {
        IAppleStoreExtendedPurchaseService Apple { get; }
        IGooglePlayStoreExtendedPurchaseService Google { get; }
        IPaymentProvidersExtendedPurchaseService PaymentProviders => null;

        event Action<Orders> OnPurchasesFetched;
        event Action<PurchasesFetchFailureDescription> OnPurchasesFetchFailed;
        event Action<PendingOrder> OnPurchasePending;
        event Action<Order> OnPurchaseConfirmed;
        event Action<FailedOrder> OnPurchaseFailed;
        event Action<DeferredOrder> OnPurchaseDeferred;
        event Action<Entitlement> OnCheckEntitlement;

        void FetchPurchases();
        ReadOnlyObservableCollection<Order> GetPurchases();
        void PurchaseProduct(string catalogListingId)
        {
            if (this is IProductService productService)
            {
                Product product = productService.GetProductByCatalogListingId(catalogListingId);
                if (product != null)
                {
                    PurchaseProduct(product);
                }
            }
        }
        void PurchaseProduct(Product product);
        void Purchase(ICart cart);
        void ConfirmPurchase(PendingOrder order);
        void CheckEntitlement(Product product);
        void RestoreTransactions(Action<bool, string> callback);
        void ProcessPendingOrdersOnPurchasesFetched(bool shouldProcess);
    }

    public abstract class ExtensibleStoreService : IStoreService
    {
        private readonly IStoreService m_Base;

        protected ExtensibleStoreService(IStoreService baseStoreService)
        {
            m_Base = baseStoreService;
        }

        public virtual IAppleStoreExtendedService Apple => m_Base?.Apple;
        public virtual IGooglePlayStoreExtendedService Google => m_Base?.Google;
        public IPaymentProvidersExtendedService PaymentProviders => m_Base?.PaymentProviders;

        public virtual event Action OnStoreConnected
        {
            add { if (m_Base != null) m_Base.OnStoreConnected += value; }
            remove { if (m_Base != null) m_Base.OnStoreConnected -= value; }
        }

        public event Action<StoreConnectionFailureDescription> OnStoreDisconnected
        {
            add { if (m_Base != null) m_Base.OnStoreDisconnected += value; }
            remove { if (m_Base != null) m_Base.OnStoreDisconnected -= value; }
        }

        public virtual event Action OnAuthAccountChanged
        {
            add { if (m_Base != null) m_Base.OnAuthAccountChanged += value; }
            remove { if (m_Base != null) m_Base.OnAuthAccountChanged -= value; }
        }

        public virtual Task Connect() => m_Base != null ? m_Base.Connect() : Task.CompletedTask;
        public virtual ConnectionState GetConnectionState() => m_Base != null ? m_Base.GetConnectionState() : ConnectionState.Disconnected;
        public virtual void SetStoreReconnectionRetryPolicyOnDisconnection(IRetryPolicy retryPolicy) => m_Base?.SetStoreReconnectionRetryPolicyOnDisconnection(retryPolicy);
    }

    public abstract class ExtensibleProductService : IProductService
    {
        private readonly IProductService m_Base;

        protected ExtensibleProductService(IProductService baseProductService)
        {
            m_Base = baseProductService;
        }

        public virtual IAppleStoreExtendedProductService Apple => m_Base?.Apple;

        public event Action<List<Product>> OnProductsFetched
        {
            add { if (m_Base != null) m_Base.OnProductsFetched += value; }
            remove { if (m_Base != null) m_Base.OnProductsFetched -= value; }
        }

        public event Action<ProductFetchFailed> OnProductsFetchFailed
        {
            add { if (m_Base != null) m_Base.OnProductsFetchFailed += value; }
            remove { if (m_Base != null) m_Base.OnProductsFetchFailed -= value; }
        }

        public virtual void FetchProducts(List<ProductDefinition> productDefinitions, IRetryPolicy retryPolicy = null) =>
            m_Base?.FetchProducts(productDefinitions, retryPolicy);

        public virtual void FetchProductsWithNoRetries(List<ProductDefinition> productDefinitions) =>
            m_Base?.FetchProductsWithNoRetries(productDefinitions);

        public virtual ReadOnlyObservableCollection<Product> GetProducts() => m_Base?.GetProducts();
        public virtual Product GetProductById(string catalogListingId) => m_Base?.GetProductById(catalogListingId);
        public Product GetProductByCatalogListingId(string catalogListingId) => m_Base?.GetProductByCatalogListingId(catalogListingId);
    }

    public abstract class ExtensiblePurchaseService : IPurchaseService
    {
        private readonly IPurchaseService m_Base;

        protected ExtensiblePurchaseService(IPurchaseService basePurchaseService)
        {
            m_Base = basePurchaseService;
        }

        public virtual IAppleStoreExtendedPurchaseService Apple => m_Base?.Apple;
        public virtual IGooglePlayStoreExtendedPurchaseService Google => m_Base?.Google;
        public virtual IPaymentProvidersExtendedPurchaseService PaymentProviders => m_Base?.PaymentProviders;

        public event Action<Orders> OnPurchasesFetched
        {
            add { if (m_Base != null) m_Base.OnPurchasesFetched += value; }
            remove { if (m_Base != null) m_Base.OnPurchasesFetched -= value; }
        }

        public event Action<PurchasesFetchFailureDescription> OnPurchasesFetchFailed
        {
            add { if (m_Base != null) m_Base.OnPurchasesFetchFailed += value; }
            remove { if (m_Base != null) m_Base.OnPurchasesFetchFailed -= value; }
        }

        public event Action<PendingOrder> OnPurchasePending
        {
            add { if (m_Base != null) m_Base.OnPurchasePending += value; }
            remove { if (m_Base != null) m_Base.OnPurchasePending -= value; }
        }

        public event Action<Order> OnPurchaseConfirmed
        {
            add { if (m_Base != null) m_Base.OnPurchaseConfirmed += value; }
            remove { if (m_Base != null) m_Base.OnPurchaseConfirmed -= value; }
        }

        public event Action<FailedOrder> OnPurchaseFailed
        {
            add { if (m_Base != null) m_Base.OnPurchaseFailed += value; }
            remove { if (m_Base != null) m_Base.OnPurchaseFailed -= value; }
        }

        public event Action<DeferredOrder> OnPurchaseDeferred
        {
            add { if (m_Base != null) m_Base.OnPurchaseDeferred += value; }
            remove { if (m_Base != null) m_Base.OnPurchaseDeferred -= value; }
        }

        public event Action<Entitlement> OnCheckEntitlement
        {
            add { if (m_Base != null) m_Base.OnCheckEntitlement += value; }
            remove { if (m_Base != null) m_Base.OnCheckEntitlement -= value; }
        }

        public virtual void FetchPurchases() => m_Base?.FetchPurchases();
        public virtual ReadOnlyObservableCollection<Order> GetPurchases() => m_Base?.GetPurchases();
        public void PurchaseProduct(string catalogListingId) => m_Base?.PurchaseProduct(catalogListingId);
        public virtual void PurchaseProduct(Product product) => m_Base?.PurchaseProduct(product);
        public virtual void Purchase(ICart cart) => m_Base?.Purchase(cart);
        public virtual void ConfirmPurchase(PendingOrder order) => m_Base?.ConfirmPurchase(order);
        public virtual void CheckEntitlement(Product product) => m_Base?.CheckEntitlement(product);
        public virtual void RestoreTransactions(Action<bool, string> callback) => m_Base?.RestoreTransactions(callback);
        public void ProcessPendingOrdersOnPurchasesFetched(bool shouldProcess) => m_Base?.ProcessPendingOrdersOnPurchasesFetched(shouldProcess);
    }

    // O(1) dictionary-indexed product cache with zero-allocation steady-state lookups.
    internal sealed class ProductCache : IReadOnlyProductCache
    {
        private readonly ObservableCollection<Product> m_Collection = new ObservableCollection<Product>();
        private readonly ReadOnlyObservableCollection<Product> m_ReadOnlyCollection;
        private readonly Dictionary<string, Product> m_ById = new Dictionary<string, Product>();
        private readonly Dictionary<string, Product> m_ByStoreSpecificId = new Dictionary<string, Product>();
        private readonly Dictionary<string, Product> m_ByCatalogListingId = new Dictionary<string, Product>();

        public ProductCache()
        {
            m_ReadOnlyCollection = new ReadOnlyObservableCollection<Product>(m_Collection);
        }

        public ReadOnlyObservableCollection<Product> GetProducts() => m_ReadOnlyCollection;

        public Product Find(string uSku)
        {
            var p = FindOrDefault(uSku);
            if (p == null)
                throw new KeyNotFoundException($"Product not found: {uSku}");
            return p;
        }

        public Product FindOrDefault(string uSku)
        {
            if (string.IsNullOrEmpty(uSku))
                return null;
            return m_ById.TryGetValue(uSku, out Product p) ? p : null;
        }

        public Product FindByStoreSpecificId(string storeSpecificId)
        {
            if (string.IsNullOrEmpty(storeSpecificId))
                return null;
            return m_ByStoreSpecificId.TryGetValue(storeSpecificId, out Product p) ? p : null;
        }

        public Product FindByCatalogListingId(string catalogListingId)
        {
            if (string.IsNullOrEmpty(catalogListingId))
                return null;
            if (m_ByCatalogListingId.TryGetValue(catalogListingId, out Product p))
                return p;
            return m_ById.TryGetValue(catalogListingId, out p) ? p : null;
        }

        public Product AddOrUpdate(Product product)
        {
            if (product?.definition == null)
                return product;

            string id = product.definition.id;
            if (!string.IsNullOrEmpty(id) && m_ById.TryGetValue(id, out Product existing))
            {
                existing.metadata = product.metadata;
                existing.availableToPurchase = product.availableToPurchase;
                if (!string.IsNullOrEmpty(product.receipt))
                    existing.receipt = product.receipt;
                if (!string.IsNullOrEmpty(product.transactionID))
                    existing.transactionID = product.transactionID;
                if (!string.IsNullOrEmpty(product.StoreName))
                    existing.StoreName = product.StoreName;
                if (!string.IsNullOrEmpty(product.definition.storeSpecificId))
                    m_ByStoreSpecificId[product.definition.storeSpecificId] = existing;
                if (!string.IsNullOrEmpty(product.definition.catalogListingId))
                    m_ByCatalogListingId[product.definition.catalogListingId] = existing;
                return existing;
            }

            m_Collection.Add(product);
            if (!string.IsNullOrEmpty(id))
                m_ById[id] = product;
            if (!string.IsNullOrEmpty(product.definition.storeSpecificId))
                m_ByStoreSpecificId[product.definition.storeSpecificId] = product;
            if (!string.IsNullOrEmpty(product.definition.catalogListingId))
                m_ByCatalogListingId[product.definition.catalogListingId] = product;
            return product;
        }
    }

    internal sealed class BuiltinFakeStore : Store
    {
        private readonly Dictionary<string, ProductDefinition> m_KnownDefinitions = new Dictionary<string, ProductDefinition>(StringComparer.Ordinal);
        private readonly Dictionary<string, PendingOrder> m_PendingByTxId = new Dictionary<string, PendingOrder>(StringComparer.Ordinal);
        private readonly List<ConfirmedOrder> m_ConfirmedOrders = new List<ConfirmedOrder>();
        private readonly HashSet<string> m_OwnedNonConsumables = new HashSet<string>(StringComparer.Ordinal);
        private readonly Dictionary<string, Order> m_LatestOrderByProductId = new Dictionary<string, Order>(StringComparer.Ordinal);
        private int m_TxCounter;

        public ConnectionState State { get; private set; } = ConnectionState.Disconnected;

        public override void Connect()
        {
            State = ConnectionState.Connected;
            ConnectCallback?.OnStoreConnectionSucceeded();
        }

        public override void FetchProducts(IReadOnlyCollection<ProductDefinition> products)
        {
            var descriptions = new List<ProductDescription>(products != null ? products.Count : 0);
            if (products != null)
            {
                foreach (var def in products)
                {
                    if (def == null || string.IsNullOrEmpty(def.id))
                        continue;
                    m_KnownDefinitions[def.storeSpecificId] = def;
                    m_KnownDefinitions[def.id] = def;
                    var meta = new ProductMetadata("$0.01", def.id, def.id, "USD", 0.01m);
                    descriptions.Add(new ProductDescription(def.storeSpecificId, meta, null, null, def.type));
                }
            }
            ProductsCallback?.OnProductsFetched(descriptions);
        }

        public override void Purchase(ICart cart)
        {
            if (cart == null || cart.Items() == null || cart.Items().Count == 0 || cart.Items()[0]?.Product == null)
            {
                PurchaseCallback?.OnPurchaseFailed(new FailedOrder(cart, PurchaseFailureReason.ProductUnavailable, "Product unavailable."));
                return;
            }

            Product product = cart.Items()[0].Product;
            string txId = "fake_tx_" + (++m_TxCounter) + "_" + Guid.NewGuid().ToString("N").Substring(0, 8);
            string payloadJson = "{\"this\":\"is a fake receipt\",\"productId\":\"" + (product.definition?.id ?? "") + "\"}";
            string unifiedReceipt = JsonUtility.ToJson(new UnifiedReceipt
            {
                Store = "fake",
                TransactionID = txId,
                Payload = payloadJson,
            });

            product.transactionID = txId;
            product.receipt = unifiedReceipt;

            var info = new OrderInfoImpl
            {
                TransactionID = txId,
                Receipt = unifiedReceipt,
                PurchaseDate = DateTime.UtcNow,
                PurchasedProductInfo = new List<IPurchasedProductInfo>
                {
                    new PurchasedProductInfoImpl(product.definition?.id ?? string.Empty)
                }
            };

            var pending = new PendingOrder(cart, info) { StoreName = "fake" };
            m_PendingByTxId[txId] = pending;

            if (product.definition != null &&
                (product.definition.type == ProductType.NonConsumable || product.definition.type == ProductType.Subscription))
            {
                m_OwnedNonConsumables.Add(product.definition.id);
                m_LatestOrderByProductId[product.definition.id] = pending;
            }

            PurchaseCallback?.OnPurchaseSucceeded(pending);
        }

        public override void FinishTransaction(PendingOrder pendingOrder)
        {
            if (pendingOrder?.Info == null)
                return;
            string txId = pendingOrder.Info.TransactionID;
            if (string.IsNullOrEmpty(txId) || !m_PendingByTxId.Remove(txId))
                return;

            var confirmed = new ConfirmedOrder(pendingOrder.CartOrdered, pendingOrder.Info) { StoreName = pendingOrder.StoreName ?? "fake" };
            m_ConfirmedOrders.Add(confirmed);
            var items = pendingOrder.CartOrdered?.Items();
            if (items != null && items.Count > 0 && items[0]?.Product?.definition != null)
            {
                string pid = items[0].Product.definition.id;
                if (items[0].Product.definition.type != ProductType.Consumable)
                    m_LatestOrderByProductId[pid] = confirmed;
            }

            ConfirmCallback?.OnConfirmOrderSucceeded(txId);
        }

        public override void FetchPurchases()
        {
            var all = new List<Order>(m_ConfirmedOrders.Count + m_PendingByTxId.Count);
            for (int i = 0; i < m_ConfirmedOrders.Count; i++)
                all.Add(m_ConfirmedOrders[i]);
            foreach (var p in m_PendingByTxId.Values)
                all.Add(p);
            PurchaseFetchCallback?.OnAllPurchasesRetrieved(all);
        }

        public override void CheckEntitlement(ProductDefinition product)
        {
            if (product == null || string.IsNullOrEmpty(product.id))
            {
                EntitlementCallback?.OnCheckEntitlement(product, EntitlementStatus.Unknown, "Product is null.");
                return;
            }

            if (m_OwnedNonConsumables.Contains(product.id))
            {
                EntitlementCallback?.OnCheckEntitlement(product, EntitlementStatus.FullyEntitled, null);
                return;
            }

            EntitlementCallback?.OnCheckEntitlement(product, EntitlementStatus.NotEntitled, null);
        }

        internal Order GetLatestOrderForProduct(string productId)
        {
            if (string.IsNullOrEmpty(productId))
                return null;
            return m_LatestOrderByProductId.TryGetValue(productId, out Order ord) ? ord : null;
        }
    }

    internal sealed class StoreWrapperImpl : IStoreWrapper
    {
        private readonly Func<ConnectionState> m_GetState;

        public Store instance { get; }
        public string name { get; }

        public StoreWrapperImpl(string name, Store instance, Func<ConnectionState> getState = null)
        {
            this.name = name;
            this.instance = instance;
            m_GetState = getState;
        }

        public ConnectionState GetStoreConnectionState()
        {
            if (m_GetState != null)
                return m_GetState();
            if (instance is BuiltinFakeStore fake)
                return fake.State;
            return ConnectionState.Disconnected;
        }
    }

    internal sealed class CoreStoreService : IStoreService, IStoreConnectCallback
    {
        private readonly IStoreWrapper m_Wrapper;
        private ConnectionState m_State = ConnectionState.Disconnected;
        private TaskCompletionSource<bool> m_ConnectTcs;
        private IRetryPolicy m_ReconnectPolicy;
        private int m_ConnectAttempts;
        private int m_ConnectGeneration;
        private float m_ConnectFirstAttemptTime;

        public IAppleStoreExtendedService Apple { get; internal set; }
        public IGooglePlayStoreExtendedService Google { get; internal set; }
        public IPaymentProvidersExtendedService PaymentProviders { get; internal set; }

        public event Action OnStoreConnected;
        public event Action<StoreConnectionFailureDescription> OnStoreDisconnected;
        public event Action OnAuthAccountChanged;

        internal CoreStoreService(IStoreWrapper wrapper)
        {
            m_Wrapper = wrapper;
            m_Wrapper.instance.SetStoreConnectionCallback(this);
        }

        public Task Connect()
        {
            if (m_State == ConnectionState.Connected)
                return Task.CompletedTask;
            if (m_State == ConnectionState.Connecting && m_ConnectTcs != null && !m_ConnectTcs.Task.IsCompleted)
                return m_ConnectTcs.Task;

            m_State = ConnectionState.Connecting;
            m_ConnectAttempts = 0;
            m_ConnectGeneration++;
            m_ConnectFirstAttemptTime = Time.realtimeSinceStartup;
            var tcs = new TaskCompletionSource<bool>();
            m_ConnectTcs = tcs;
            m_Wrapper.instance.Connect();
            return tcs.Task;
        }

        public ConnectionState GetConnectionState() => m_State;

        public void SetStoreReconnectionRetryPolicyOnDisconnection(IRetryPolicy retryPolicy)
        {
            m_ReconnectPolicy = retryPolicy;
        }

        public void OnStoreConnectionSucceeded()
        {
            m_State = ConnectionState.Connected;
            m_ConnectAttempts = 0;
            m_ConnectGeneration++;
            var tcs = m_ConnectTcs;
            m_ConnectTcs = null;
            tcs?.TrySetResult(true);
            OnStoreConnected?.Invoke();
        }

        public void OnStoreConnectionFailed(StoreConnectionFailureDescription failureDescription)
        {
            // Immediately transition out of Connected and bump generation so superseded retry continuations cannot run.
            m_State = ConnectionState.Disconnected;
            m_ConnectGeneration++;

            if (failureDescription != null && failureDescription.IsRetryable && m_ReconnectPolicy != null)
            {
                if (m_ConnectAttempts == 0)
                    m_ConnectFirstAttemptTime = Time.realtimeSinceStartup;
                m_ConnectAttempts++;
                float elapsed = Math.Max(0f, Time.realtimeSinceStartup - m_ConnectFirstAttemptTime);
                var info = new RetryPolicyInformation(m_ConnectAttempts, elapsed);
                int capturedGen = m_ConnectGeneration;
                var policy = m_ReconnectPolicy;
                var retryTask = policy.ShouldRetry(info);
                if (retryTask != null)
                {
                    if (retryTask.IsCompleted)
                    {
                        if (!retryTask.IsFaulted && !retryTask.IsCanceled && retryTask.Result)
                        {
                            m_State = ConnectionState.Connecting;
                            if (m_ConnectTcs == null || m_ConnectTcs.Task.IsCompleted)
                                m_ConnectTcs = new TaskCompletionSource<bool>();
                            m_Wrapper.instance.Connect();
                            return;
                        }
                    }
                    else
                    {
                        m_State = ConnectionState.Connecting;
                        if (m_ConnectTcs == null || m_ConnectTcs.Task.IsCompleted)
                            m_ConnectTcs = new TaskCompletionSource<bool>();
                        retryTask.ContinueWith(t =>
                        {
                            bool shouldRetry = !t.IsFaulted && !t.IsCanceled && t.Result;
                            MonoBehaviourUtil.RunOnMainThread(() =>
                            {
                                if (capturedGen != m_ConnectGeneration || m_State == ConnectionState.Connected)
                                    return;
                                if (shouldRetry)
                                {
                                    m_State = ConnectionState.Connecting;
                                    if (m_ConnectTcs == null || m_ConnectTcs.Task.IsCompleted)
                                        m_ConnectTcs = new TaskCompletionSource<bool>();
                                    m_Wrapper.instance.Connect();
                                }
                                else
                                {
                                    FinalizeDisconnect(failureDescription);
                                }
                            });
                        });
                        return;
                    }
                }
            }

            FinalizeDisconnect(failureDescription);
        }

        private void FinalizeDisconnect(StoreConnectionFailureDescription failureDescription)
        {
            m_State = ConnectionState.Disconnected;
            var tcs = m_ConnectTcs;
            m_ConnectTcs = null;
            tcs?.TrySetResult(false);
            OnStoreDisconnected?.Invoke(failureDescription);
        }

        internal void NotifyAuthAccountChanged() => OnAuthAccountChanged?.Invoke();
    }

    internal sealed class CoreProductService : IProductService, IStoreProductsCallback
    {
        private readonly IStoreWrapper m_Wrapper;
        internal readonly ProductCache m_Cache;
        private readonly Dictionary<string, ProductDefinition> m_PendingDefsByStoreId = new Dictionary<string, ProductDefinition>(StringComparer.Ordinal);
        private List<ProductDefinition> m_LastRequestedDefs;
        private IRetryPolicy m_ActiveRetryPolicy;
        private int m_FetchAttempts;
        private int m_FetchGeneration;
        private float m_FetchFirstAttemptTime;

        public IAppleStoreExtendedProductService Apple { get; internal set; }

        public event Action<List<Product>> OnProductsFetched;
        public event Action<ProductFetchFailed> OnProductsFetchFailed;

        internal CoreProductService(IStoreWrapper wrapper, ProductCache cache)
        {
            m_Wrapper = wrapper;
            m_Cache = cache;
            m_Wrapper.instance.m_ReadOnlyProductCache = cache;
            m_Wrapper.instance.SetProductsCallback(this);
        }

        public void FetchProducts(List<ProductDefinition> productDefinitions, IRetryPolicy retryPolicy = null)
        {
            if (productDefinitions == null || productDefinitions.Count == 0)
            {
                OnProductsFetchFailed?.Invoke(new ProductFetchFailed(new List<ProductDefinition>(), "No product definitions provided."));
                return;
            }

            m_LastRequestedDefs = productDefinitions;
            m_ActiveRetryPolicy = retryPolicy;
            m_FetchAttempts = 0;
            m_FetchGeneration++;
            m_FetchFirstAttemptTime = Time.realtimeSinceStartup;
            m_PendingDefsByStoreId.Clear();
            for (int i = 0; i < productDefinitions.Count; i++)
            {
                var def = productDefinitions[i];
                if (def == null) continue;
                if (!string.IsNullOrEmpty(def.storeSpecificId))
                    m_PendingDefsByStoreId[def.storeSpecificId] = def;
                if (!string.IsNullOrEmpty(def.id))
                    m_PendingDefsByStoreId[def.id] = def;
            }

            m_Wrapper.instance.FetchProducts(productDefinitions);
        }

        public void FetchProductsWithNoRetries(List<ProductDefinition> productDefinitions)
        {
            FetchProducts(productDefinitions, new NoRetriesPolicy());
        }

        public ReadOnlyObservableCollection<Product> GetProducts() => m_Cache.GetProducts();

        public Product GetProductById(string productId) => m_Cache.FindOrDefault(productId);

        public Product GetProductByCatalogListingId(string catalogListingId) => m_Cache.FindByCatalogListingId(catalogListingId);

        void IStoreProductsCallback.OnProductsFetched(IReadOnlyList<ProductDescription> descriptions)
        {
            m_FetchAttempts = 0;
            m_FetchGeneration++;
            int count = descriptions != null ? descriptions.Count : 0;
            var fetched = new List<Product>(count);
            for (int i = 0; i < count; i++)
            {
                ProductDescription desc = descriptions[i];
                if (desc == null) continue;
                if (!m_PendingDefsByStoreId.TryGetValue(desc.storeSpecificId ?? string.Empty, out ProductDefinition def))
                    def = new ProductDefinition(desc.storeSpecificId, desc.storeSpecificId, desc.type);

                var product = new Product(def, desc.metadata, desc.receipt, m_Wrapper.name)
                {
                    availableToPurchase = true,
                    transactionID = desc.transactionId,
                };
                Product cached = m_Cache.AddOrUpdate(product);
                fetched.Add(cached);
            }

            OnProductsFetched?.Invoke(fetched);
        }

        void IStoreProductsCallback.OnProductsFetchFailed(ProductFetchFailureDescription failureDescription)
        {
            m_FetchGeneration++;
            if (failureDescription != null && failureDescription.IsRetryable && m_ActiveRetryPolicy != null && m_LastRequestedDefs != null)
            {
                m_FetchAttempts++;
                float elapsed = Math.Max(0f, Time.realtimeSinceStartup - m_FetchFirstAttemptTime);
                var info = new RetryPolicyInformation(m_FetchAttempts, elapsed);
                int capturedGen = m_FetchGeneration;
                var retryTask = m_ActiveRetryPolicy.ShouldRetry(info);
                if (retryTask != null)
                {
                    if (retryTask.IsCompleted)
                    {
                        if (!retryTask.IsFaulted && !retryTask.IsCanceled && retryTask.Result)
                        {
                            m_Wrapper.instance.FetchProducts(m_LastRequestedDefs);
                            return;
                        }
                    }
                    else
                    {
                        var defs = m_LastRequestedDefs;
                        retryTask.ContinueWith(t =>
                        {
                            bool shouldRetry = !t.IsFaulted && !t.IsCanceled && t.Result;
                            MonoBehaviourUtil.RunOnMainThread(() =>
                            {
                                if (capturedGen != m_FetchGeneration)
                                    return;
                                if (shouldRetry)
                                    m_Wrapper.instance.FetchProducts(defs);
                                else
                                    OnProductsFetchFailed?.Invoke(new ProductFetchFailed(defs, failureDescription.Message ?? "Failed to fetch products."));
                            });
                        });
                        return;
                    }
                }
            }

            OnProductsFetchFailed?.Invoke(new ProductFetchFailed(
                m_LastRequestedDefs ?? new List<ProductDefinition>(),
                failureDescription?.Message ?? "Failed to fetch products."));
        }
    }

    public class PurchaseService : IPurchaseService, IStorePurchaseCallback, IStorePurchaseConfirmCallback, IStorePurchaseFetchCallback, IStoreCheckEntitlementCallback
    {
        protected readonly IStoreWrapper m_StoreWrapper;
        private readonly ProductCache m_ProductCache;
        private readonly ObservableCollection<Order> m_Orders = new ObservableCollection<Order>();
        private readonly ReadOnlyObservableCollection<Order> m_ReadOnlyOrders;
        private readonly Dictionary<string, PendingOrder> m_PendingOrders = new Dictionary<string, PendingOrder>(StringComparer.Ordinal);
        private readonly HashSet<string> m_ConfirmedTxIds = new HashSet<string>(StringComparer.Ordinal);
        private readonly List<Action<bool, string>> m_RestoreCallbacks = new List<Action<bool, string>>();
        private bool m_ProcessPendingOnFetch = true;

        public IAppleStoreExtendedPurchaseService Apple { get; internal set; }
        public IGooglePlayStoreExtendedPurchaseService Google { get; internal set; }
        public IPaymentProvidersExtendedPurchaseService PaymentProviders { get; internal set; }

        public event Action<Orders> OnPurchasesFetched;
        public event Action<PurchasesFetchFailureDescription> OnPurchasesFetchFailed;
        public event Action<PendingOrder> OnPurchasePending;
        public event Action<Order> OnPurchaseConfirmed;
        public event Action<FailedOrder> OnPurchaseFailed;
        public event Action<DeferredOrder> OnPurchaseDeferred;
        public event Action<Entitlement> OnCheckEntitlement;

        internal PurchaseService(IStoreWrapper storeWrapper, ProductCache productCache)
        {
            m_StoreWrapper = storeWrapper;
            m_ProductCache = productCache;
            m_ReadOnlyOrders = new ReadOnlyObservableCollection<Order>(m_Orders);

            m_StoreWrapper.instance.SetPurchaseCallback(this);
            m_StoreWrapper.instance.SetPurchaseConfirmCallback(this);
            m_StoreWrapper.instance.SetPurchaseFetchCallback(this);
            m_StoreWrapper.instance.SetEntitlementCheckCallback(this);
        }

        public void FetchPurchases()
        {
            m_StoreWrapper.instance.FetchPurchases();
        }

        public ReadOnlyObservableCollection<Order> GetPurchases() => m_ReadOnlyOrders;

        public void PurchaseProduct(string catalogListingId)
        {
            Product product = m_ProductCache.FindByCatalogListingId(catalogListingId);
            if (product == null)
            {
                var missingDef = new ProductDefinition(catalogListingId ?? string.Empty, ProductType.Unknown);
                var missingProduct = new Product(missingDef, new ProductMetadata(), null, m_StoreWrapper.name);
                var failedCart = new Cart(new CartItem(missingProduct, 1));
                OnPurchaseFailed?.Invoke(new FailedOrder(failedCart, PurchaseFailureReason.ProductUnavailable, $"Product '{catalogListingId}' not found."));
                return;
            }
            PurchaseProduct(product);
        }

        public void PurchaseProduct(Product product)
        {
            if (product == null)
            {
                OnPurchaseFailed?.Invoke(new FailedOrder((ICart)null, PurchaseFailureReason.ProductUnavailable, "Product is null."));
                return;
            }
            Purchase(new Cart(new CartItem(product, 1)));
        }

        public void Purchase(ICart cart)
        {
            if (cart == null || cart.Items() == null || cart.Items().Count == 0 || cart.Items()[0]?.Product == null)
            {
                OnPurchaseFailed?.Invoke(new FailedOrder(cart, PurchaseFailureReason.ProductUnavailable, "Cart is empty or product is null."));
                return;
            }
            m_StoreWrapper.instance.Purchase(cart);
        }

        public void ConfirmPurchase(PendingOrder order)
        {
            if (order == null)
                return;
            string txId = order.Info?.TransactionID;
            if (!string.IsNullOrEmpty(txId))
            {
                if (m_ConfirmedTxIds.Contains(txId))
                    return;
                m_PendingOrders[txId] = order;
            }
            m_StoreWrapper.instance.FinishTransaction(order);
        }

        public void CheckEntitlement(Product product)
        {
            if (product == null)
            {
                OnCheckEntitlement?.Invoke(new Entitlement(null, null, EntitlementStatus.Unknown, "Product is null."));
                return;
            }
            m_StoreWrapper.instance.CheckEntitlement(product.definition);
        }

        public void RestoreTransactions(Action<bool, string> callback)
        {
            RestoreTransactionsInternal(callback);
        }

        protected virtual void RestoreTransactionsInternal(Action<bool, string> callback)
        {
            string storeName = m_StoreWrapper?.name;
            if (string.Equals(storeName, AppleAppStore.Name, StringComparison.Ordinal) ||
                string.Equals(storeName, MacAppStore.Name, StringComparison.Ordinal) ||
                string.Equals(storeName, GooglePlay.Name, StringComparison.Ordinal))
            {
                if (callback != null)
                    m_RestoreCallbacks.Add(callback);
                FetchPurchases();
                return;
            }
            callback?.Invoke(false, $"{Application.platform} is not a supported platform for the restore button");
        }

        public void ProcessPendingOrdersOnPurchasesFetched(bool shouldProcess)
        {
            m_ProcessPendingOnFetch = shouldProcess;
        }

        void IStorePurchaseCallback.OnPurchaseSucceeded(PendingOrder order)
        {
            if (order == null) return;
            if (order.Info != null && !string.IsNullOrEmpty(order.Info.TransactionID))
                m_PendingOrders[order.Info.TransactionID] = order;
            AddOrReplaceOrder(order);
            OnPurchasePending?.Invoke(order);
        }

        void IStorePurchaseCallback.OnPurchaseFailed(FailedOrder failedOrder)
        {
            OnPurchaseFailed?.Invoke(failedOrder);
        }

        void IStorePurchaseCallback.OnPurchaseDeferred(DeferredOrder deferredOrder)
        {
            if (deferredOrder != null)
                AddOrReplaceOrder(deferredOrder);
            OnPurchaseDeferred?.Invoke(deferredOrder);
        }

        void IStorePurchaseConfirmCallback.OnConfirmOrderSucceeded(string transactionId)
        {
            if (!string.IsNullOrEmpty(transactionId) && !m_ConfirmedTxIds.Add(transactionId))
                return;

            PendingOrder pending = null;
            if (!string.IsNullOrEmpty(transactionId))
            {
                m_PendingOrders.TryGetValue(transactionId, out pending);
                m_PendingOrders.Remove(transactionId);
            }

            ConfirmedOrder confirmed = pending != null
                ? new ConfirmedOrder(pending.CartOrdered, pending.Info) { StoreName = pending.StoreName ?? m_StoreWrapper.name }
                : new ConfirmedOrder(null, new OrderInfoImpl { TransactionID = transactionId }) { StoreName = m_StoreWrapper.name };

            if (pending != null)
                m_Orders.Remove(pending);
            AddOrReplaceOrder(confirmed);

            OnPurchaseConfirmed?.Invoke(confirmed);
        }

        void IStorePurchaseConfirmCallback.OnConfirmOrderFailed(FailedOrder failedOrder)
        {
            OnPurchaseFailed?.Invoke(failedOrder);
        }

        void IStorePurchaseFetchCallback.OnAllPurchasesRetrieved(IReadOnlyList<Order> orders)
        {
            var confirmed = new List<ConfirmedOrder>();
            var pending = new List<PendingOrder>();
            var deferred = new List<DeferredOrder>();

            if (orders != null)
            {
                for (int i = 0; i < orders.Count; i++)
                {
                    Order ord = orders[i];
                    if (ord == null) continue;
                    string txId = ord.Info?.TransactionID;
                    if (ord is ConfirmedOrder c)
                    {
                        confirmed.Add(c);
                        if (!string.IsNullOrEmpty(txId))
                        {
                            m_ConfirmedTxIds.Add(txId);
                            m_PendingOrders.Remove(txId);
                        }
                        AddOrReplaceOrder(c);
                    }
                    else if (ord is PendingOrder p)
                    {
                        pending.Add(p);
                        if (!string.IsNullOrEmpty(txId))
                            m_PendingOrders[txId] = p;
                        AddOrReplaceOrder(p);
                    }
                    else if (ord is DeferredOrder d)
                    {
                        deferred.Add(d);
                        AddOrReplaceOrder(d);
                    }
                }
            }

            var snapshot = new Orders(confirmed, pending, deferred);
            OnPurchasesFetched?.Invoke(snapshot);

            if (m_RestoreCallbacks.Count > 0)
            {
                var cbs = m_RestoreCallbacks.ToArray();
                m_RestoreCallbacks.Clear();
                for (int i = 0; i < cbs.Length; i++)
                    cbs[i]?.Invoke(true, null);
            }

            if (m_ProcessPendingOnFetch)
            {
                for (int i = 0; i < pending.Count; i++)
                    OnPurchasePending?.Invoke(pending[i]);
            }
        }

        void IStorePurchaseFetchCallback.OnPurchasesRetrievalFailed(PurchasesFetchFailureDescription failureReason)
        {
            if (m_RestoreCallbacks.Count > 0)
            {
                var cbs = m_RestoreCallbacks.ToArray();
                m_RestoreCallbacks.Clear();
                string err = failureReason?.Message ?? "Failed to restore transactions.";
                for (int i = 0; i < cbs.Length; i++)
                    cbs[i]?.Invoke(false, err);
            }
            OnPurchasesFetchFailed?.Invoke(failureReason);
        }

        void IStoreCheckEntitlementCallback.OnCheckEntitlement(ProductDefinition productDefinition, EntitlementStatus status, string message)
        {
            Product product = productDefinition != null ? m_ProductCache.FindOrDefault(productDefinition.id) : null;
            Order order = FindLatestOrderForProduct(productDefinition?.id);
            if (order == null && m_StoreWrapper.instance is BuiltinFakeStore fake && productDefinition != null)
                order = fake.GetLatestOrderForProduct(productDefinition.id);
            OnCheckEntitlement?.Invoke(new Entitlement(product, order, status, message));
        }

        private void AddOrReplaceOrder(Order order)
        {
            if (order == null) return;
            string txId = order.Info?.TransactionID;
            if (!string.IsNullOrEmpty(txId))
            {
                for (int i = m_Orders.Count - 1; i >= 0; i--)
                {
                    if (string.Equals(m_Orders[i]?.Info?.TransactionID, txId, StringComparison.Ordinal))
                    {
                        m_Orders[i] = order;
                        return;
                    }
                }
            }
            m_Orders.Add(order);
        }

        private Order FindLatestOrderForProduct(string productId)
        {
            if (string.IsNullOrEmpty(productId))
                return null;
            for (int i = m_Orders.Count - 1; i >= 0; i--)
            {
                var items = m_Orders[i]?.CartOrdered?.Items();
                if (items == null) continue;
                for (int j = 0; j < items.Count; j++)
                {
                    if (string.Equals(items[j]?.Product?.definition?.id, productId, StringComparison.Ordinal))
                        return m_Orders[i];
                }
            }
            return null;
        }
    }

    public static class DefaultStoreHelper
    {
        private static string s_OverriddenDefaultStore;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticState()
        {
            s_OverriddenDefaultStore = null;
        }

        public static string GetDefaultStoreName()
        {
            if (!string.IsNullOrEmpty(s_OverriddenDefaultStore))
                return s_OverriddenDefaultStore;

#if UNITY_EDITOR
            return "fake";
#elif UNITY_ANDROID
            return GooglePlay.Name;
#elif UNITY_IOS || UNITY_TVOS || UNITY_VISIONOS
            return AppleAppStore.Name;
#elif UNITY_STANDALONE_OSX
            return MacAppStore.Name;
#else
            return "fake";
#endif
        }

        public static void OverrideDefaultStoreName(string newDefaultStoreName)
        {
            s_OverriddenDefaultStore = newDefaultStoreName;
        }
    }

    public class StoreController : IStoreService, IProductService, IPurchaseService
    {
        private readonly IStoreService m_StoreService;
        private readonly IProductService m_ProductService;
        private readonly IPurchaseService m_PurchaseService;
        private readonly ProductCache m_FastProductCache;

        public IAppleStoreExtendedService AppleStoreExtendedService => m_StoreService?.Apple;
        public IAppleStoreExtendedProductService AppleStoreExtendedProductService => m_ProductService?.Apple;
        public IAppleStoreExtendedPurchaseService AppleStoreExtendedPurchaseService => m_PurchaseService?.Apple;
        public IGooglePlayStoreExtendedService GooglePlayStoreExtendedService => m_StoreService?.Google;
        public IGooglePlayStoreExtendedPurchaseService GooglePlayStoreExtendedPurchaseService => m_PurchaseService?.Google;
        public IPaymentProvidersExtendedService PaymentProvidersExtendedService => m_StoreService?.PaymentProviders;
        public IPaymentProvidersExtendedService PaymentProviderStoreExtendedService => m_StoreService?.PaymentProviders;
        public IPaymentProvidersExtendedPurchaseService PaymentProvidersExtendedPurchaseService => m_PurchaseService?.PaymentProviders;

        IAppleStoreExtendedService IStoreService.Apple => AppleStoreExtendedService;
        IGooglePlayStoreExtendedService IStoreService.Google => GooglePlayStoreExtendedService;
        IPaymentProvidersExtendedService IStoreService.PaymentProviders => PaymentProvidersExtendedService;
        IAppleStoreExtendedProductService IProductService.Apple => AppleStoreExtendedProductService;
        IAppleStoreExtendedPurchaseService IPurchaseService.Apple => AppleStoreExtendedPurchaseService;
        IGooglePlayStoreExtendedPurchaseService IPurchaseService.Google => GooglePlayStoreExtendedPurchaseService;
        IPaymentProvidersExtendedPurchaseService IPurchaseService.PaymentProviders => PaymentProvidersExtendedPurchaseService;

        public event Action OnStoreConnected
        {
            add { if (m_StoreService != null) m_StoreService.OnStoreConnected += value; }
            remove { if (m_StoreService != null) m_StoreService.OnStoreConnected -= value; }
        }

        public event Action<StoreConnectionFailureDescription> OnStoreDisconnected
        {
            add { if (m_StoreService != null) m_StoreService.OnStoreDisconnected += value; }
            remove { if (m_StoreService != null) m_StoreService.OnStoreDisconnected -= value; }
        }

        public event Action OnAuthAccountChanged
        {
            add { if (m_StoreService != null) m_StoreService.OnAuthAccountChanged += value; }
            remove { if (m_StoreService != null) m_StoreService.OnAuthAccountChanged -= value; }
        }

        public event Action<List<Product>> OnProductsFetched
        {
            add { if (m_ProductService != null) m_ProductService.OnProductsFetched += value; }
            remove { if (m_ProductService != null) m_ProductService.OnProductsFetched -= value; }
        }

        public event Action<ProductFetchFailed> OnProductsFetchFailed
        {
            add { if (m_ProductService != null) m_ProductService.OnProductsFetchFailed += value; }
            remove { if (m_ProductService != null) m_ProductService.OnProductsFetchFailed -= value; }
        }

        public event Action<Orders> OnPurchasesFetched
        {
            add { if (m_PurchaseService != null) m_PurchaseService.OnPurchasesFetched += value; }
            remove { if (m_PurchaseService != null) m_PurchaseService.OnPurchasesFetched -= value; }
        }

        public event Action<PurchasesFetchFailureDescription> OnPurchasesFetchFailed
        {
            add { if (m_PurchaseService != null) m_PurchaseService.OnPurchasesFetchFailed += value; }
            remove { if (m_PurchaseService != null) m_PurchaseService.OnPurchasesFetchFailed -= value; }
        }

        public event Action<PendingOrder> OnPurchasePending
        {
            add { if (m_PurchaseService != null) m_PurchaseService.OnPurchasePending += value; }
            remove { if (m_PurchaseService != null) m_PurchaseService.OnPurchasePending -= value; }
        }

        public event Action<Order> OnPurchaseConfirmed
        {
            add { if (m_PurchaseService != null) m_PurchaseService.OnPurchaseConfirmed += value; }
            remove { if (m_PurchaseService != null) m_PurchaseService.OnPurchaseConfirmed -= value; }
        }

        public event Action<FailedOrder> OnPurchaseFailed
        {
            add { if (m_PurchaseService != null) m_PurchaseService.OnPurchaseFailed += value; }
            remove { if (m_PurchaseService != null) m_PurchaseService.OnPurchaseFailed -= value; }
        }

        public event Action<DeferredOrder> OnPurchaseDeferred
        {
            add { if (m_PurchaseService != null) m_PurchaseService.OnPurchaseDeferred += value; }
            remove { if (m_PurchaseService != null) m_PurchaseService.OnPurchaseDeferred -= value; }
        }

        public event Action<Entitlement> OnCheckEntitlement
        {
            add { if (m_PurchaseService != null) m_PurchaseService.OnCheckEntitlement += value; }
            remove { if (m_PurchaseService != null) m_PurchaseService.OnCheckEntitlement -= value; }
        }

        public StoreController(string storeName = null)
        {
            string resolved = string.IsNullOrEmpty(storeName) ? DefaultStoreHelper.GetDefaultStoreName() : storeName;
            m_StoreService = UnityIAPServices.Store(resolved);
            m_ProductService = UnityIAPServices.Product(resolved);
            m_PurchaseService = UnityIAPServices.Purchase(resolved);
            m_FastProductCache = (m_ProductService as CoreProductService)?.m_Cache;
        }

        public Task Connect() => m_StoreService.Connect();
        public ConnectionState GetConnectionState() => m_StoreService.GetConnectionState();
        public void SetStoreReconnectionRetryPolicyOnDisconnection(IRetryPolicy retryPolicy) => m_StoreService.SetStoreReconnectionRetryPolicyOnDisconnection(retryPolicy);

        public void FetchProducts(List<ProductDefinition> productDefinitions, IRetryPolicy retryPolicy = null) => m_ProductService.FetchProducts(productDefinitions, retryPolicy);
        public void FetchProductsWithNoRetries(List<ProductDefinition> productDefinitions) => m_ProductService.FetchProductsWithNoRetries(productDefinitions);
        public ReadOnlyObservableCollection<Product> GetProducts() => m_FastProductCache != null ? m_FastProductCache.GetProducts() : m_ProductService.GetProducts();
        public Product GetProductById(string catalogListingId) => m_FastProductCache != null ? m_FastProductCache.FindOrDefault(catalogListingId) : m_ProductService.GetProductById(catalogListingId);
        public Product GetProductByCatalogListingId(string catalogListingId) => m_FastProductCache != null ? m_FastProductCache.FindByCatalogListingId(catalogListingId) : m_ProductService.GetProductByCatalogListingId(catalogListingId);

        public void FetchPurchases() => m_PurchaseService.FetchPurchases();
        public ReadOnlyObservableCollection<Order> GetPurchases() => m_PurchaseService.GetPurchases();
        public void PurchaseProduct(string catalogListingId) => m_PurchaseService.PurchaseProduct(catalogListingId);
        public void PurchaseProduct(Product product) => m_PurchaseService.PurchaseProduct(product);
        public void Purchase(ICart cart) => m_PurchaseService.Purchase(cart);
        public void ConfirmPurchase(PendingOrder order) => m_PurchaseService.ConfirmPurchase(order);
        public void CheckEntitlement(Product product) => m_PurchaseService.CheckEntitlement(product);
        public void RestoreTransactions(Action<bool, string> callback) => m_PurchaseService.RestoreTransactions(callback);
        public void ProcessPendingOrdersOnPurchasesFetched(bool shouldProcess) => m_PurchaseService.ProcessPendingOrdersOnPurchasesFetched(shouldProcess);
    }

    public class PurchasingController
    {
        private readonly List<string> m_StoreNames = new List<string>();
        private readonly Dictionary<string, StoreController> m_Controllers = new Dictionary<string, StoreController>(StringComparer.Ordinal);

        public IReadOnlyList<string> StoreNames => m_StoreNames;
        public IAppleStoreExtendedService AppleStoreExtendedService => GetControllerOrDefault(AppleAppStore.Name)?.AppleStoreExtendedService;
        public IAppleStoreExtendedProductService AppleStoreExtendedProductService => GetControllerOrDefault(AppleAppStore.Name)?.AppleStoreExtendedProductService;
        public IAppleStoreExtendedPurchaseService AppleStoreExtendedPurchaseService => GetControllerOrDefault(AppleAppStore.Name)?.AppleStoreExtendedPurchaseService;
        public IGooglePlayStoreExtendedService GooglePlayStoreExtendedService => GetControllerOrDefault(GooglePlay.Name)?.GooglePlayStoreExtendedService;
        public IGooglePlayStoreExtendedPurchaseService GooglePlayStoreExtendedPurchaseService => GetControllerOrDefault(GooglePlay.Name)?.GooglePlayStoreExtendedPurchaseService;
        public IPaymentProvidersExtendedService PaymentProvidersExtendedService => GetControllerOrDefault(PaymentProvider.Name)?.PaymentProvidersExtendedService;
        public IPaymentProvidersExtendedPurchaseService PaymentProvidersExtendedPurchaseService => GetControllerOrDefault(PaymentProvider.Name)?.PaymentProvidersExtendedPurchaseService;

        public event Action<string> OnStoreConnected;
        public event Action<string, StoreConnectionFailureDescription> OnStoreDisconnected;
        public event Action<string> OnAuthAccountChanged;
        public event Action<string, List<Product>> OnProductsFetched;
        public event Action<string, ProductFetchFailed> OnProductsFetchFailed;
        public event Action<string, Orders> OnPurchasesFetched;
        public event Action<string, PurchasesFetchFailureDescription> OnPurchasesFetchFailed;
        public event Action<string, PendingOrder> OnPurchasePending;
        public event Action<string, Order> OnPurchaseConfirmed;
        public event Action<string, FailedOrder> OnPurchaseFailed;
        public event Action<string, DeferredOrder> OnPurchaseDeferred;
        public event Action<string, Entitlement> OnCheckEntitlement;

        public PurchasingController(params string[] storeNames)
        {
            if (storeNames == null || storeNames.Length == 0)
                storeNames = new[] { DefaultStoreHelper.GetDefaultStoreName() };

            for (int i = 0; i < storeNames.Length; i++)
            {
                string sn = string.IsNullOrEmpty(storeNames[i]) ? DefaultStoreHelper.GetDefaultStoreName() : storeNames[i];
                if (m_Controllers.ContainsKey(sn)) continue;
                var ctrl = UnityIAPServices.StoreController(sn);
                m_StoreNames.Add(sn);
                m_Controllers[sn] = ctrl;
                string captured = sn;
                ctrl.OnStoreConnected += () => OnStoreConnected?.Invoke(captured);
                ctrl.OnStoreDisconnected += d => OnStoreDisconnected?.Invoke(captured, d);
                ctrl.OnAuthAccountChanged += () => OnAuthAccountChanged?.Invoke(captured);
                ctrl.OnProductsFetched += p => OnProductsFetched?.Invoke(captured, p);
                ctrl.OnProductsFetchFailed += f => OnProductsFetchFailed?.Invoke(captured, f);
                ctrl.OnPurchasesFetched += o => OnPurchasesFetched?.Invoke(captured, o);
                ctrl.OnPurchasesFetchFailed += f => OnPurchasesFetchFailed?.Invoke(captured, f);
                ctrl.OnPurchasePending += o => OnPurchasePending?.Invoke(captured, o);
                ctrl.OnPurchaseConfirmed += o => OnPurchaseConfirmed?.Invoke(captured, o);
                ctrl.OnPurchaseFailed += o => OnPurchaseFailed?.Invoke(captured, o);
                ctrl.OnPurchaseDeferred += o => OnPurchaseDeferred?.Invoke(captured, o);
                ctrl.OnCheckEntitlement += e => OnCheckEntitlement?.Invoke(captured, e);
            }
        }

        private StoreController GetControllerOrDefault(string storeName)
        {
            if (string.IsNullOrEmpty(storeName))
                return m_StoreNames.Count > 0 ? m_Controllers[m_StoreNames[0]] : null;
            return m_Controllers.TryGetValue(storeName, out var c) ? c : null;
        }

        public async Task Connect(string storeName = null)
        {
            if (!string.IsNullOrEmpty(storeName))
            {
                if (m_Controllers.TryGetValue(storeName, out var ctrl))
                    await ctrl.Connect();
                return;
            }
            for (int i = 0; i < m_StoreNames.Count; i++)
                await m_Controllers[m_StoreNames[i]].Connect();
        }

        public ConnectionState GetConnectionState(string storeName) => GetControllerOrDefault(storeName)?.GetConnectionState() ?? ConnectionState.Disconnected;
        public void SetStoreReconnectionRetryPolicyOnDisconnection(IRetryPolicy retryPolicy, string storeName = null) => GetControllerOrDefault(storeName)?.SetStoreReconnectionRetryPolicyOnDisconnection(retryPolicy);
        public void FetchProducts(List<ProductDefinition> productDefinitions, string storeName, IRetryPolicy retryPolicy = null) => GetControllerOrDefault(storeName)?.FetchProducts(productDefinitions, retryPolicy);
        public void FetchProductsWithNoRetries(List<ProductDefinition> productDefinitions, string storeName) => GetControllerOrDefault(storeName)?.FetchProductsWithNoRetries(productDefinitions);
        public ReadOnlyObservableCollection<Product> GetProducts(string storeName) => GetControllerOrDefault(storeName)?.GetProducts();
        public Product GetProductById(string productId, string storeName) => GetControllerOrDefault(storeName)?.GetProductById(productId);
        public Product GetProductByCatalogListingId(string catalogListingId, string storeName) => GetControllerOrDefault(storeName)?.GetProductByCatalogListingId(catalogListingId);
        public void FetchPurchases(string storeName = null) => GetControllerOrDefault(storeName)?.FetchPurchases();
        public ReadOnlyObservableCollection<Order> GetPurchases(string storeName) => GetControllerOrDefault(storeName)?.GetPurchases();
        public void PurchaseProduct(string catalogListingId, string storeName) => GetControllerOrDefault(storeName)?.PurchaseProduct(catalogListingId);
        public void PurchaseProduct(Product product) => GetControllerOrDefault(product?.StoreName)?.PurchaseProduct(product);
        public void Purchase(ICart cart) => GetControllerOrDefault(cart?.Items()?.Count > 0 ? cart.Items()[0]?.Product?.StoreName : null)?.Purchase(cart);
        public void ConfirmPurchase(PendingOrder order) => GetControllerOrDefault(order?.StoreName)?.ConfirmPurchase(order);
        public void CheckEntitlement(Product product) => GetControllerOrDefault(product?.StoreName)?.CheckEntitlement(product);
        public void ProcessPendingOrdersOnPurchasesFetched(bool shouldProcess, string storeName = null) => GetControllerOrDefault(storeName)?.ProcessPendingOrdersOnPurchasesFetched(shouldProcess);

        public void RestoreTransactions(Action<string, bool, string> callback, string storeName = null)
        {
            string target = string.IsNullOrEmpty(storeName) && m_StoreNames.Count > 0 ? m_StoreNames[0] : storeName;
            GetControllerOrDefault(target)?.RestoreTransactions((ok, err) => callback?.Invoke(target, ok, err));
        }
    }

    public static class UnityIAPServices
    {
        private sealed class StoreContext
        {
            public IStoreWrapper Wrapper;
            public ProductCache Cache;
            public IStoreService StoreService;
            public IProductService ProductService;
            public IPurchaseService PurchaseService;
            public StoreController Controller;
        }

        private static readonly Dictionary<string, StoreContext> s_Contexts = new Dictionary<string, StoreContext>(StringComparer.Ordinal);
        private static readonly Dictionary<string, Func<IStoreService>> s_StoreServiceFactories = new Dictionary<string, Func<IStoreService>>(StringComparer.Ordinal);
        private static readonly Dictionary<string, Func<IProductService>> s_ProductServiceFactories = new Dictionary<string, Func<IProductService>>(StringComparer.Ordinal);
        private static readonly Dictionary<string, Func<IPurchaseService>> s_PurchaseServiceFactories = new Dictionary<string, Func<IPurchaseService>>(StringComparer.Ordinal);
        private static readonly Dictionary<string, Func<IStoreService, ExtensibleStoreService>> s_ExtStoreFactories = new Dictionary<string, Func<IStoreService, ExtensibleStoreService>>(StringComparer.Ordinal);
        private static readonly Dictionary<string, Func<IProductService, ExtensibleProductService>> s_ExtProductFactories = new Dictionary<string, Func<IProductService, ExtensibleProductService>>(StringComparer.Ordinal);
        private static readonly Dictionary<string, Func<IPurchaseService, ExtensiblePurchaseService>> s_ExtPurchaseFactories = new Dictionary<string, Func<IPurchaseService, ExtensiblePurchaseService>>(StringComparer.Ordinal);
        private static Func<string, IStoreWrapper> s_PlatformStoreFactory;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticState()
        {
            s_Contexts.Clear();
            s_StoreServiceFactories.Clear();
            s_ProductServiceFactories.Clear();
            s_PurchaseServiceFactories.Clear();
            s_ExtStoreFactories.Clear();
            s_ExtProductFactories.Clear();
            s_ExtPurchaseFactories.Clear();
        }

        internal static void RegisterPlatformStoreFactory(Func<string, IStoreWrapper> factory)
        {
            s_PlatformStoreFactory = factory;
        }

        private static StoreContext GetOrCreateContext(string storeName)
        {
            string resolved = string.IsNullOrEmpty(storeName) ? GetDefaultStore() : storeName;
            if (s_Contexts.TryGetValue(resolved, out StoreContext existing))
                return existing;

            IStoreWrapper wrapper = null;
            if (s_PlatformStoreFactory != null)
                wrapper = s_PlatformStoreFactory(resolved);
            if (wrapper == null)
            {
                var fakeStore = new BuiltinFakeStore();
                wrapper = new StoreWrapperImpl(resolved, fakeStore, () => fakeStore.State);
            }

            var ctx = BuildContext(resolved, wrapper);
            s_Contexts[resolved] = ctx;
            return ctx;
        }

        private static StoreContext BuildContext(string storeName, IStoreWrapper wrapper)
        {
            var cache = new ProductCache();
            CoreStoreService coreStore = null;
            CoreProductService coreProduct = null;
            PurchaseService corePurchase = null;

            IStoreService storeService;
            if (s_StoreServiceFactories.TryGetValue(storeName, out var sf))
            {
                storeService = sf();
            }
            else
            {
                coreStore = new CoreStoreService(wrapper);
                storeService = coreStore;
            }

            IProductService productService;
            if (s_ProductServiceFactories.TryGetValue(storeName, out var pf))
            {
                productService = pf();
            }
            else
            {
                coreProduct = new CoreProductService(wrapper, cache);
                productService = coreProduct;
            }

            IPurchaseService purchaseService;
            if (s_PurchaseServiceFactories.TryGetValue(storeName, out var purf))
            {
                purchaseService = purf();
            }
            else
            {
                corePurchase = new PurchaseService(wrapper, cache);
                purchaseService = corePurchase;
            }

            // Wire extended services so Apple/Google/PaymentProviders properties on StoreController are never null.
            if (coreStore != null)
            {
                coreStore.Apple = new AppleStoreExtendedServiceImpl(wrapper);
                coreStore.Google = new GooglePlayStoreExtendedServiceImpl(wrapper);
                coreStore.PaymentProviders = new PaymentProvidersExtendedServiceImpl();
            }
            if (coreProduct != null)
            {
                coreProduct.Apple = new AppleStoreExtendedProductServiceImpl(cache);
            }
            if (corePurchase != null)
            {
                corePurchase.Apple = new AppleStoreExtendedPurchaseServiceImpl(wrapper);
                corePurchase.Google = new GooglePlayStoreExtendedPurchaseServiceImpl(corePurchase, cache);
                corePurchase.PaymentProviders = new PaymentProvidersExtendedPurchaseServiceImpl(corePurchase);
            }

            if (s_ExtStoreFactories.TryGetValue(storeName, out var esf))
                storeService = esf(storeService);
            if (s_ExtProductFactories.TryGetValue(storeName, out var epf))
                productService = epf(productService);
            if (s_ExtPurchaseFactories.TryGetValue(storeName, out var epurf))
                purchaseService = epurf(purchaseService);

            return new StoreContext
            {
                Wrapper = wrapper,
                Cache = cache,
                StoreService = storeService,
                ProductService = productService,
                PurchaseService = purchaseService,
            };
        }

        public static string GetDefaultStore() => DefaultStoreHelper.GetDefaultStoreName();
        public static void SetStoreAsDefault(string storeName) => DefaultStoreHelper.OverrideDefaultStoreName(storeName);

        public static IStoreService DefaultStore() => Store(GetDefaultStore());
        public static IProductService DefaultProduct() => Product(GetDefaultStore());
        public static IPurchaseService DefaultPurchase() => Purchase(GetDefaultStore());

        public static IStoreService Store(string storeName) => GetOrCreateContext(storeName).StoreService;
        public static IProductService Product(string storeName) => GetOrCreateContext(storeName).ProductService;
        public static IPurchaseService Purchase(string storeName) => GetOrCreateContext(storeName).PurchaseService;

        public static StoreController StoreController(string storeName = null)
        {
            string resolved = string.IsNullOrEmpty(storeName) ? GetDefaultStore() : storeName;
            var ctx = GetOrCreateContext(resolved);
            if (ctx.Controller == null)
                ctx.Controller = new StoreController(resolved);
            return ctx.Controller;
        }

        public static void AddNewCustomStore(IStoreWrapper customStoreWrapper)
        {
            if (customStoreWrapper == null || string.IsNullOrEmpty(customStoreWrapper.name))
                return;
            s_Contexts[customStoreWrapper.name] = BuildContext(customStoreWrapper.name, customStoreWrapper);
        }

        public static void AddNewStoreService(string storeName, Func<IStoreService> createProductService)
        {
            if (string.IsNullOrEmpty(storeName) || createProductService == null) return;
            s_StoreServiceFactories[storeName] = createProductService;
            s_Contexts.Remove(storeName);
        }

        public static void AddNewProductService(string storeName, Func<IProductService> createProductService)
        {
            if (string.IsNullOrEmpty(storeName) || createProductService == null) return;
            s_ProductServiceFactories[storeName] = createProductService;
            s_Contexts.Remove(storeName);
        }

        public static void AddNewPurchaseService(string storeName, Func<IPurchaseService> createPurchaseService)
        {
            if (string.IsNullOrEmpty(storeName) || createPurchaseService == null) return;
            s_PurchaseServiceFactories[storeName] = createPurchaseService;
            s_Contexts.Remove(storeName);
        }

        public static void AddNewExtendedStoreService(string storeName, Func<IStoreService, ExtensibleStoreService> createStoreService)
        {
            if (string.IsNullOrEmpty(storeName) || createStoreService == null) return;
            s_ExtStoreFactories[storeName] = createStoreService;
            s_Contexts.Remove(storeName);
        }

        public static void AddNewExtendedProductService(string storeName, Func<IProductService, ExtensibleProductService> createProductService)
        {
            if (string.IsNullOrEmpty(storeName) || createProductService == null) return;
            s_ExtProductFactories[storeName] = createProductService;
            s_Contexts.Remove(storeName);
        }

        public static void AddNewExtendedPurchaseService(string storeName, Func<IPurchaseService, ExtensiblePurchaseService> createPurchaseService)
        {
            if (string.IsNullOrEmpty(storeName) || createPurchaseService == null) return;
            s_ExtPurchaseFactories[storeName] = createPurchaseService;
            s_Contexts.Remove(storeName);
        }
    }
}
