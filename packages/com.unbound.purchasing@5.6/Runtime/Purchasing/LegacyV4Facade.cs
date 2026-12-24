// Clean-room Unbound implementation of IAP v4 legacy compatibility facade on top of v5 StoreController (MIT License)

using System;
using System.Collections.Generic;
using Purchasing.Utilities;
using UnityEngine.Purchasing.Extension;
using UnityEngine.Purchasing.Security;

namespace UnityEngine.Purchasing.Extension
{
    [Obsolete("This API is deprecated. Please upgrade to the new APIs introduced in IAP v5. For more information, visit the IAP manual: https://docs.unity.com/ugs/en-us/manual/iap/manual/upgrade-to-iap-v5", false)]
    public interface IStoreConfiguration { }
}

namespace UnityEngine.Purchasing
{
    [Obsolete("This API is deprecated. Please upgrade to the new APIs introduced in IAP v5. For more information, visit the IAP manual: https://docs.unity.com/ugs/en-us/manual/iap/manual/upgrade-to-iap-v5", false)]
    public interface IStoreExtension { }

    [Obsolete("This API is deprecated. Please upgrade to the new APIs introduced in IAP v5. For more information, visit the IAP manual: https://docs.unity.com/ugs/en-us/manual/iap/manual/upgrade-to-iap-v5", false)]
    public interface IExtensionProvider
    {
        T GetExtension<T>() where T : IStoreExtension;
    }

    [Obsolete("This API is deprecated. Please upgrade to the new APIs introduced in IAP v5. For more information, visit the IAP manual: https://docs.unity.com/ugs/en-us/manual/iap/manual/upgrade-to-iap-v5", false)]
    public interface IAppleConfiguration : IStoreConfiguration
    {
        string appReceipt { get; }
        bool canMakePayments { get; }
        void SetApplePromotionalPurchaseInterceptorCallback(Action<Product> callback);
        void SetEntitlementsRevokedListener(Action<List<Product>> callback);
    }

    [Obsolete("This API is deprecated. Please upgrade to the new APIs introduced in IAP v5. For more information, visit the IAP manual: https://docs.unity.com/ugs/en-us/manual/iap/manual/upgrade-to-iap-v5", false)]
    public interface IAppleExtensions : IStoreExtension
    {
        bool simulateAskToBuy { get; set; }
        void ContinuePromotionalPurchases();
        void FetchStorePromotionOrder(Action<List<Product>> successCallback, Action errorCallback);
        void FetchStorePromotionVisibility(Product product, Action<string, AppleStorePromotionVisibility> successCallback, Action errorCallback);
        Dictionary<string, string> GetIntroductoryPriceDictionary();
        Dictionary<string, string> GetProductDetails();
        string GetTransactionReceiptForProduct(Product product);
        void PresentCodeRedemptionSheet();
        void RefreshAppReceipt(Action<string> successCallback, Action<string> errorCallback);
        void RegisterPurchaseDeferredListener(Action<Product> callback);
        void RestoreTransactions(Action<bool, string> callback);
        void SetApplicationUsername(string applicationUsername);
        void SetStorePromotionOrder(List<Product> products);
        void SetStorePromotionVisibility(Product product, AppleStorePromotionVisibility visible);
    }

    [Obsolete("This API is deprecated. Please upgrade to the new APIs introduced in IAP v5. For more information, visit the IAP manual: https://docs.unity.com/ugs/en-us/manual/iap/manual/upgrade-to-iap-v5", false)]
    public interface IGooglePlayConfiguration : IStoreConfiguration
    {
        void SetDeferredProrationUpgradeDowngradeSubscriptionListener(Action<Product> action);
        void SetDeferredPurchaseListener(Action<Product> action);
        void SetFetchPurchasesAtInitialize(bool enable);
        void SetFetchPurchasesExcludeDeferred(bool exclude);
        void SetObfuscatedAccountId(string accountId);
        void SetObfuscatedProfileId(string profileId);
        void SetQueryProductDetailsFailedListener(Action<int> action);
        void SetServiceDisconnectAtInitializeListener(Action action);
    }

    [Obsolete("This API is deprecated. Please upgrade to the new APIs introduced in IAP v5. For more information, visit the IAP manual: https://docs.unity.com/ugs/en-us/manual/iap/manual/upgrade-to-iap-v5", false)]
    public interface IGooglePlayStoreExtensions : IStoreExtension
    {
        void ConfirmSubscriptionPriceChange(string productId, Action<bool> callback);
        string GetObfuscatedAccountId(Product product);
        string GetObfuscatedProfileId(Product product);
        GooglePurchaseState GetPurchaseState(Product product);
        bool IsPurchasedProductDeferred(Product product);
        void RestoreTransactions(Action<bool, string> callback);
        void UpgradeDowngradeSubscription(string oldSku, string newSku);
        void UpgradeDowngradeSubscription(string oldSku, string newSku, int desiredProrationMode);
        void UpgradeDowngradeSubscription(string oldSku, string newSku, GooglePlayProrationMode desiredProrationMode);
    }

    [Obsolete("This API is deprecated. Please upgrade to the new APIs introduced in IAP v5. For more information, visit the IAP manual: https://docs.unity.com/ugs/en-us/manual/iap/manual/upgrade-to-iap-v5", false)]
    public interface IStoreController
    {
        ProductCollection products { get; }
        void InitiatePurchase(Product product, string payload);
        void InitiatePurchase(string productId, string payload);
        void InitiatePurchase(Product product);
        void InitiatePurchase(string productId);
        void FetchAdditionalProducts(HashSet<ProductDefinition> additionalProducts, Action successCallback, Action<InitializationFailureReason, string> failCallback);
        void ConfirmPendingPurchase(Product product);
    }

    [Obsolete("This API is deprecated. Please upgrade to the new APIs introduced in IAP v5. For more information, visit the IAP manual: https://docs.unity.com/ugs/en-us/manual/iap/manual/upgrade-to-iap-v5", false)]
    public interface IStoreListener
    {
        void OnInitializeFailed(InitializationFailureReason error);
        void OnInitializeFailed(InitializationFailureReason error, string message = null);
        PurchaseProcessingResult ProcessPurchase(PurchaseEventArgs args);
        void OnPurchaseFailed(Product product, PurchaseFailureReason failureReason);
        void OnInitialized(IStoreController controller, IExtensionProvider extensions);
    }

    [Obsolete("This API is deprecated. Please upgrade to the new APIs introduced in IAP v5. For more information, visit the IAP manual: https://docs.unity.com/ugs/en-us/manual/iap/manual/upgrade-to-iap-v5", false)]
    public interface IDetailedStoreListener : IStoreListener
    {
        void OnPurchaseFailed(Product product, PurchaseFailureDescription failureDescription);
    }

    [Obsolete("This API is deprecated. Please upgrade to the new APIs introduced in IAP v5. For more information, visit the IAP manual: https://docs.unity.com/ugs/en-us/manual/iap/manual/upgrade-to-iap-v5", false)]
    public class StandardPurchasingModule
    {
        private static StandardPurchasingModule s_Instance;

        public string Version => "5.6.2";
        public AppStore appStore { get; private set; }
        public bool useFakeStoreAlways { get; set; }
        public FakeStoreUIMode useFakeStoreUIMode { get; set; } = FakeStoreUIMode.Default;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticState()
        {
            s_Instance = null;
        }

        public StandardPurchasingModule()
        {
            appStore = ResolveAppStore(AppStore.NotSpecified);
        }

        public static StandardPurchasingModule Instance()
        {
            return Instance(AppStore.NotSpecified);
        }

        public static StandardPurchasingModule Instance(AppStore androidStore)
        {
            if (s_Instance == null)
                s_Instance = new StandardPurchasingModule();
            s_Instance.appStore = ResolveAppStore(androidStore);
            return s_Instance;
        }

        private static AppStore ResolveAppStore(AppStore requested)
        {
            if (requested != AppStore.NotSpecified)
                return requested;
#if UNITY_EDITOR
            return AppStore.fake;
#elif UNITY_ANDROID
            return AppStore.GooglePlay;
#elif UNITY_IOS || UNITY_TVOS || UNITY_VISIONOS
            return AppStore.AppleAppStore;
#elif UNITY_STANDALONE_OSX
            return AppStore.MacAppStore;
#else
            return AppStore.fake;
#endif
        }
    }

    [Obsolete("This API is deprecated. Please upgrade to the new APIs introduced in IAP v5. For more information, visit the IAP manual: https://docs.unity.com/ugs/en-us/manual/iap/manual/upgrade-to-iap-v5", false)]
    public class ConfigurationBuilder
    {
        internal readonly CatalogProvider m_Catalog = new CatalogProvider();
        internal readonly StandardPurchasingModule m_Module;
        private readonly LegacyAppleConfiguration m_AppleConfig = new LegacyAppleConfiguration();
        private readonly LegacyGooglePlayConfiguration m_GoogleConfig = new LegacyGooglePlayConfiguration();

        public ConfigurationBuilder() : this(StandardPurchasingModule.Instance()) { }

        internal ConfigurationBuilder(StandardPurchasingModule module)
        {
            m_Module = module ?? StandardPurchasingModule.Instance();
        }

        public static ConfigurationBuilder Instance(object ignored)
        {
            return new ConfigurationBuilder(ignored as StandardPurchasingModule ?? StandardPurchasingModule.Instance());
        }

        public void AddProduct(string id, ProductType type) => m_Catalog.AddProduct(id, type);
        public void AddProduct(string id, ProductType type, StoreSpecificIds storeIDs) => m_Catalog.AddProduct(id, type, storeIDs);
        public void AddProduct(string id, ProductType type, StoreSpecificIds storeIDs, IEnumerable<PayoutDefinition> payouts) => m_Catalog.AddProduct(id, type, storeIDs, payouts);
        public void AddProduct(string id, ProductType type, StoreSpecificIds storeIDs, PayoutDefinition payout) => m_Catalog.AddProduct(id, type, storeIDs, payout);

        public T Configure<T>() where T : IStoreConfiguration
        {
            if (typeof(T) == typeof(IAppleConfiguration))
                return (T)(IStoreConfiguration)m_AppleConfig;
            if (typeof(T) == typeof(IGooglePlayConfiguration))
                return (T)(IStoreConfiguration)m_GoogleConfig;
            return default;
        }
    }

#pragma warning disable 0618
    internal sealed class LegacyAppleConfiguration : IAppleConfiguration
    {
        public string appReceipt => string.Empty;
        public bool canMakePayments => true;
        public void SetApplePromotionalPurchaseInterceptorCallback(Action<Product> callback) { }
        public void SetEntitlementsRevokedListener(Action<List<Product>> callback) { }
    }

    internal sealed class LegacyGooglePlayConfiguration : IGooglePlayConfiguration
    {
        public void SetDeferredProrationUpgradeDowngradeSubscriptionListener(Action<Product> action) { }
        public void SetDeferredPurchaseListener(Action<Product> action) { }
        public void SetFetchPurchasesAtInitialize(bool enable) { }
        public void SetFetchPurchasesExcludeDeferred(bool exclude) { }
        public void SetObfuscatedAccountId(string accountId) { }
        public void SetObfuscatedProfileId(string profileId) { }
        public void SetQueryProductDetailsFailedListener(Action<int> action) { }
        public void SetServiceDisconnectAtInitializeListener(Action action) { }
    }

    internal sealed class LegacyAppleExtensions : IAppleExtensions
    {
        private readonly StoreController m_Controller;
        public bool simulateAskToBuy { get; set; }

        public LegacyAppleExtensions(StoreController controller) { m_Controller = controller; }
        public void ContinuePromotionalPurchases() { }
        public void FetchStorePromotionOrder(Action<List<Product>> successCallback, Action errorCallback) => successCallback?.Invoke(new List<Product>());
        public void FetchStorePromotionVisibility(Product product, Action<string, AppleStorePromotionVisibility> successCallback, Action errorCallback) =>
            successCallback?.Invoke(product?.definition?.id ?? string.Empty, AppleStorePromotionVisibility.Default);
        public Dictionary<string, string> GetIntroductoryPriceDictionary() => new Dictionary<string, string>();
        public Dictionary<string, string> GetProductDetails() => new Dictionary<string, string>();
        public string GetTransactionReceiptForProduct(Product product) => product?.receipt;
        public void PresentCodeRedemptionSheet() { }
        public void RefreshAppReceipt(Action<string> successCallback, Action<string> errorCallback) => errorCallback?.Invoke("App receipt refresh unavailable.");
        public void RegisterPurchaseDeferredListener(Action<Product> callback) { }
        public void RestoreTransactions(Action<bool, string> callback) => m_Controller?.RestoreTransactions(callback);
        public void SetApplicationUsername(string applicationUsername) { }
        public void SetStorePromotionOrder(List<Product> products) { }
        public void SetStorePromotionVisibility(Product product, AppleStorePromotionVisibility visible) { }
    }

    internal sealed class LegacyGooglePlayExtensions : IGooglePlayStoreExtensions
    {
        private readonly StoreController m_Controller;

        public LegacyGooglePlayExtensions(StoreController controller) { m_Controller = controller; }
        public void ConfirmSubscriptionPriceChange(string productId, Action<bool> callback) => callback?.Invoke(false);
        public string GetObfuscatedAccountId(Product product) => null;
        public string GetObfuscatedProfileId(Product product) => null;
        public GooglePurchaseState GetPurchaseState(Product product) => GooglePurchaseState.Purchased;
        public bool IsPurchasedProductDeferred(Product product) => false;
        public void RestoreTransactions(Action<bool, string> callback) => m_Controller?.RestoreTransactions(callback);
        public void UpgradeDowngradeSubscription(string oldSku, string newSku) { }
        public void UpgradeDowngradeSubscription(string oldSku, string newSku, int desiredProrationMode) { }
        public void UpgradeDowngradeSubscription(string oldSku, string newSku, GooglePlayProrationMode desiredProrationMode) { }
    }

    internal sealed class LegacyExtensionProvider : IExtensionProvider
    {
        private readonly LegacyAppleExtensions m_Apple;
        private readonly LegacyGooglePlayExtensions m_Google;

        public LegacyExtensionProvider(StoreController controller)
        {
            m_Apple = new LegacyAppleExtensions(controller);
            m_Google = new LegacyGooglePlayExtensions(controller);
        }

        public T GetExtension<T>() where T : IStoreExtension
        {
            if (typeof(T) == typeof(IAppleExtensions))
                return (T)(IStoreExtension)m_Apple;
            if (typeof(T) == typeof(IGooglePlayStoreExtensions))
                return (T)(IStoreExtension)m_Google;
            return default;
        }
    }

    internal sealed class LegacyStoreControllerAdapter : IStoreController
    {
        private readonly StoreController m_V5Controller;
        private readonly IStoreListener m_Listener;
        private readonly LegacyExtensionProvider m_Extensions;
        private readonly Dictionary<string, PendingOrder> m_PendingByProductId = new Dictionary<string, PendingOrder>(StringComparer.Ordinal);
        private bool m_Initialized;
        private Action m_AdditionalSuccess;
        private Action<InitializationFailureReason, string> m_AdditionalFail;

        public ProductCollection products { get; private set; } = new ProductCollection();

        public LegacyStoreControllerAdapter(StoreController v5Controller, IStoreListener listener)
        {
            m_V5Controller = v5Controller;
            m_Listener = listener;
            m_Extensions = new LegacyExtensionProvider(v5Controller);

            m_V5Controller.OnProductsFetched += HandleProductsFetched;
            m_V5Controller.OnProductsFetchFailed += HandleProductsFetchFailed;
            m_V5Controller.OnPurchasePending += HandlePurchasePending;
            m_V5Controller.OnPurchaseFailed += HandlePurchaseFailed;
        }

        internal void Detach()
        {
            m_V5Controller.OnProductsFetched -= HandleProductsFetched;
            m_V5Controller.OnProductsFetchFailed -= HandleProductsFetchFailed;
            m_V5Controller.OnPurchasePending -= HandlePurchasePending;
            m_V5Controller.OnPurchaseFailed -= HandlePurchaseFailed;
        }

        private void HandleProductsFetched(List<Product> fetched)
        {
            var all = m_V5Controller.GetProducts();
            var arr = new Product[all.Count];
            for (int i = 0; i < all.Count; i++) arr[i] = all[i];
            products = new ProductCollection(arr);

            if (!m_Initialized)
            {
                m_Initialized = true;
                m_Listener?.OnInitialized(this, m_Extensions);
            }
            else if (m_AdditionalSuccess != null)
            {
                var cb = m_AdditionalSuccess;
                m_AdditionalSuccess = null;
                m_AdditionalFail = null;
                cb();
            }
        }

        private void HandleProductsFetchFailed(ProductFetchFailed failed)
        {
            if (!m_Initialized)
            {
                m_Listener?.OnInitializeFailed(InitializationFailureReason.NoProductsAvailable, failed?.FailureReason);
            }
            else if (m_AdditionalFail != null)
            {
                var cb = m_AdditionalFail;
                m_AdditionalSuccess = null;
                m_AdditionalFail = null;
                cb(InitializationFailureReason.NoProductsAvailable, failed?.FailureReason);
            }
        }

        private void HandlePurchasePending(PendingOrder order)
        {
            if (order == null || m_Listener == null)
                return;
            var items = order.CartOrdered?.Items();
            Product product = items != null && items.Count > 0 ? items[0]?.Product : null;
            if (product?.definition != null)
                m_PendingByProductId[product.definition.id] = order;

            var result = m_Listener.ProcessPurchase(new PurchaseEventArgs(product));
            if (result == PurchaseProcessingResult.Complete)
            {
                m_V5Controller.ConfirmPurchase(order);
                if (product?.definition != null)
                    m_PendingByProductId.Remove(product.definition.id);
            }
        }

        private void HandlePurchaseFailed(FailedOrder failed)
        {
            if (failed == null || m_Listener == null)
                return;
            var items = failed.CartOrdered?.Items();
            CartItem item = items != null && items.Count > 0 ? items[0] : null;
            Product product = item?.Product;

            if (m_Listener is IDetailedStoreListener detailed)
                detailed.OnPurchaseFailed(product, new PurchaseFailureDescription(item, failed.FailureReason, failed.Details));
            else
                m_Listener.OnPurchaseFailed(product, failed.FailureReason);
        }

        public void InitiatePurchase(Product product, string payload) => m_V5Controller.PurchaseProduct(product);
        public void InitiatePurchase(string productId, string payload) => m_V5Controller.PurchaseProduct(productId);
        public void InitiatePurchase(Product product) => m_V5Controller.PurchaseProduct(product);
        public void InitiatePurchase(string productId) => m_V5Controller.PurchaseProduct(productId);

        public void FetchAdditionalProducts(HashSet<ProductDefinition> additionalProducts, Action successCallback, Action<InitializationFailureReason, string> failCallback)
        {
            m_AdditionalSuccess = successCallback;
            m_AdditionalFail = failCallback;
            var list = additionalProducts != null ? new List<ProductDefinition>(additionalProducts) : new List<ProductDefinition>();
            m_V5Controller.FetchProducts(list);
        }

        public void ConfirmPendingPurchase(Product product)
        {
            if (product?.definition == null)
                return;
            if (m_PendingByProductId.TryGetValue(product.definition.id, out PendingOrder pending))
            {
                m_PendingByProductId.Remove(product.definition.id);
                m_V5Controller.ConfirmPurchase(pending);
            }
        }
    }

    [Obsolete("This API is deprecated. Please upgrade to the new APIs introduced in IAP v5. For more information, visit the IAP manual: https://docs.unity.com/ugs/en-us/manual/iap/manual/upgrade-to-iap-v5", false)]
    public class UnityPurchasing
    {
        private static LegacyStoreControllerAdapter s_ActiveAdapter;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticState()
        {
            s_ActiveAdapter?.Detach();
            s_ActiveAdapter = null;
        }

        public UnityPurchasing() { }

        public static void Initialize(IStoreListener storeListener, ConfigurationBuilder configurationBuilder)
        {
            if (storeListener == null)
                throw new ArgumentNullException(nameof(storeListener));
            if (configurationBuilder == null)
                throw new ArgumentNullException(nameof(configurationBuilder));

            string storeName = (configurationBuilder.m_Module != null && configurationBuilder.m_Module.useFakeStoreAlways)
                ? "fake"
                : DefaultStoreHelper.GetDefaultStoreName();

            var controller = UnityIAPServices.StoreController(storeName);
            s_ActiveAdapter?.Detach();
            var adapter = new LegacyStoreControllerAdapter(controller, storeListener);
            s_ActiveAdapter = adapter;
            var defs = configurationBuilder.m_Catalog.GetProducts(storeName);

            void ProceedAfterConnect()
            {
                if (!ReferenceEquals(s_ActiveAdapter, adapter))
                    return;
                if (controller.GetConnectionState() == ConnectionState.Connected)
                {
                    controller.FetchProducts(defs);
                }
                else
                {
                    storeListener.OnInitializeFailed(InitializationFailureReason.PurchasingUnavailable, "Store connection failed.");
                }
            }

            var connectTask = controller.Connect();
            if (connectTask.IsCompleted)
            {
                ProceedAfterConnect();
            }
            else
            {
                connectTask.ContinueWith(_ => MonoBehaviourUtil.RunOnMainThread(ProceedAfterConnect));
            }
        }
    }
#pragma warning restore 0618
}
