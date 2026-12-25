// Clean-room Unbound implementation of store configuration and extension interfaces & fakes (MIT License)

using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine.Purchasing.Extension;
using UnityEngine.Purchasing.Security;

namespace UnityEngine.Purchasing
{
    public interface IAmazonConfiguration : IStoreConfiguration
    {
        void WriteSandboxJSON(HashSet<ProductDefinition> products);
    }

    public interface IAmazonExtensions : IStoreExtension
    {
        string amazonUserId { get; }
        void NotifyUnableToFulfillUnavailableProduct(string transactionID);
    }

    public interface IAndroidStoreSelection : IStoreConfiguration
    {
        AppStore appStore { get; }
    }

    public interface IAppleConfiguration : IStoreConfiguration
    {
        string appReceipt { get; }
        bool canMakePayments { get; }
        void SetApplePromotionalPurchaseInterceptorCallback(Action<Product> callback);
        void SetEntitlementsRevokedListener(Action<List<Product>> callback);
    }

    public interface IAppleExtensions : IStoreExtension
    {
        bool simulateAskToBuy { get; set; }
        void RefreshAppReceipt(Action<string> successCallback, Action<string> errorCallback);
        [Obsolete("Use RefreshAppReceipt(Action<string>, Action<string>) instead.", false)]
        void RefreshAppReceipt(Action<string> successCallback, Action errorCallback);
        string GetTransactionReceiptForProduct(Product product);
        void RestoreTransactions(Action<bool, string> callback);
        [Obsolete("Use RestoreTransactions(Action<bool, string>) instead.", false)]
        void RestoreTransactions(Action<bool> callback);
        void RegisterPurchaseDeferredListener(Action<Product> callback);
        void SetApplicationUsername(string applicationUsername);
        void FetchStorePromotionOrder(Action<List<Product>> successCallback, Action errorCallback);
        void SetStorePromotionOrder(List<Product> products);
        void FetchStorePromotionVisibility(Product product, Action<string, AppleStorePromotionVisibility> successCallback, Action errorCallback);
        void SetStorePromotionVisibility(Product product, AppleStorePromotionVisibility visible);
        void ContinuePromotionalPurchases();
        Dictionary<string, string> GetIntroductoryPriceDictionary();
        Dictionary<string, string> GetProductDetails();
        void PresentCodeRedemptionSheet();
    }

    public interface IGooglePlayConfiguration : IStoreConfiguration
    {
        void SetServiceDisconnectAtInitializeListener(Action action);
        void SetQueryProductDetailsFailedListener(Action<int> action);
        void SetDeferredPurchaseListener(Action<Product> action);
        void SetDeferredProrationUpgradeDowngradeSubscriptionListener(Action<Product> action);
        void SetObfuscatedAccountId(string accountId);
        void SetObfuscatedProfileId(string profileId);
        void SetFetchPurchasesAtInitialize(bool enable);
        void SetFetchPurchasesExcludeDeferred(bool exclude);
        void SetMaxConnectionAttempts(int maxConnectionAttempts);
    }

    public interface IGooglePlayStoreExtensions : IStoreExtension
    {
        void UpgradeDowngradeSubscription(string oldSku, string newSku);
        void UpgradeDowngradeSubscription(string oldSku, string newSku, int desiredProrationMode);
        [Obsolete("Use UpgradeDowngradeSubscription(string, string, GooglePlayReplacementMode) instead.", false)]
        void UpgradeDowngradeSubscription(string oldSku, string newSku, GooglePlayProrationMode desiredProrationMode);
        void UpgradeDowngradeSubscription(string oldSku, string newSku, GooglePlayReplacementMode desiredReplacementMode);
        void RestoreTransactions(Action<bool, string> callback);
        [Obsolete("Use RestoreTransactions(Action<bool, string>) instead.", false)]
        void RestoreTransactions(Action<bool> callback);
        [Obsolete("Google Play Billing Library 5+ removed price-change confirmation APIs.", false)]
        void ConfirmSubscriptionPriceChange(string productId, Action<bool> callback);
        bool IsPurchasedProductDeferred(Product product);
        GooglePurchaseState GetPurchaseState(Product product);
        string GetObfuscatedAccountId(Product product);
        string GetObfuscatedProfileId(Product product);
    }

    public interface IMicrosoftConfiguration : IStoreConfiguration
    {
        bool useMockBillingSystem { get; set; }
    }

    public interface IMicrosoftExtensions : IStoreExtension
    {
        void RestoreTransactions();
    }

    public interface ITransactionHistoryExtensions : IStoreExtension
    {
        PurchaseFailureDescription GetLastPurchaseFailureDescription();
        StoreSpecificPurchaseErrorCode GetLastStoreSpecificPurchaseErrorCode();
    }

    [Obsolete("UDP support is deprecated.", false)]
    public interface IUDPExtensions : IStoreExtension
    {
        object GetUserInfo();
        string GetLastInitializationError();
        void EnableDebugLog(bool enable);
        void RegisterPurchaseDeferredListener(Action<Product> action);
    }

    public class AmazonAppStoreStoreExtensions : IAmazonExtensions, IAmazonConfiguration
    {
        private readonly AndroidJavaObject m_Android;

        public AmazonAppStoreStoreExtensions(AndroidJavaObject a)
        {
            m_Android = a;
        }

        public void WriteSandboxJSON(HashSet<ProductDefinition> products)
        {
            if (m_Android != null)
            {
                string json = SerializeAmazonSandboxProducts(products);
                m_Android.Call("writeSandboxJSON", json);
            }
        }

        public void NotifyUnableToFulfillUnavailableProduct(string transactionID)
        {
            if (m_Android != null)
                m_Android.Call("notifyUnableToFulfillUnavailableProduct", transactionID);
        }

        public string amazonUserId => m_Android != null ? m_Android.Call<string>("getAmazonUserId") : string.Empty;

        internal static string SerializeAmazonSandboxProducts(HashSet<ProductDefinition> products)
        {
            var root = new Dictionary<string, object>();
            if (products != null)
            {
                foreach (ProductDefinition p in products)
                {
                    if (p == null) continue;
                    root[p.storeSpecificId] = new Dictionary<string, object>
                    {
                        ["itemType"] = p.type == ProductType.Consumable ? "CONSUMABLE" : p.type == ProductType.Subscription ? "SUBSCRIPTION" : "ENTITLED",
                        ["price"] = 0.99,
                        ["title"] = p.id,
                        ["description"] = p.id,
                    };
                }
            }
            return MiniJson.JsonEncode(root);
        }
    }

    public class FakeAmazonExtensions : IAmazonExtensions, IAmazonConfiguration
    {
        public FakeAmazonExtensions() { }

        public string amazonUserId => "fakeid";

        public void WriteSandboxJSON(HashSet<ProductDefinition> products)
        {
            // Validates product list serialization in Editor/FakeStore without requiring Android storage.
            _ = AmazonAppStoreStoreExtensions.SerializeAmazonSandboxProducts(products);
        }

        public void NotifyUnableToFulfillUnavailableProduct(string transactionID)
        {
            if (!string.IsNullOrEmpty(transactionID))
                Debug.Log($"FakeAmazonExtensions: NotifyUnableToFulfillUnavailableProduct({transactionID})");
        }
    }

    public class FakeGooglePlayStoreConfiguration : IGooglePlayConfiguration
    {
        internal Action ServiceDisconnectAtInitializeListener { get; private set; }
        internal Action<int> QueryProductDetailsFailedListener { get; private set; }
        internal Action<Product> DeferredPurchaseListener { get; private set; }
        internal Action<Product> DeferredProrationListener { get; private set; }
        internal string ObfuscatedAccountId { get; private set; }
        internal string ObfuscatedProfileId { get; private set; }
        internal bool FetchPurchasesAtInitialize { get; private set; } = true;
        internal bool FetchPurchasesExcludeDeferred { get; private set; } = true;
        internal int MaxConnectionAttempts { get; private set; } = 3;

        public FakeGooglePlayStoreConfiguration() { }

        public void SetServiceDisconnectAtInitializeListener(Action action) => ServiceDisconnectAtInitializeListener = action;
        public void SetQueryProductDetailsFailedListener(Action<int> action) => QueryProductDetailsFailedListener = action;
        public void SetDeferredPurchaseListener(Action<Product> action) => DeferredPurchaseListener = action;
        public void SetDeferredProrationUpgradeDowngradeSubscriptionListener(Action<Product> action) => DeferredProrationListener = action;
        public void SetObfuscatedAccountId(string accountId) => ObfuscatedAccountId = accountId;
        public void SetObfuscatedProfileId(string profileId) => ObfuscatedProfileId = profileId;
        public void SetFetchPurchasesAtInitialize(bool enable) => FetchPurchasesAtInitialize = enable;
        public void SetFetchPurchasesExcludeDeferred(bool exclude) => FetchPurchasesExcludeDeferred = exclude;
        public void SetMaxConnectionAttempts(int maxConnectionAttempts) => MaxConnectionAttempts = maxConnectionAttempts;
    }

    public class FakeGooglePlayStoreExtensions : IGooglePlayStoreExtensions
    {
        public FakeGooglePlayStoreExtensions() { }

        public void UpgradeDowngradeSubscription(string oldSku, string newSku)
        {
            UpgradeDowngradeSubscription(oldSku, newSku, GooglePlayReplacementMode.WithTimeProration);
        }

        public void UpgradeDowngradeSubscription(string oldSku, string newSku, int desiredProrationMode)
        {
            UpgradeDowngradeSubscription(oldSku, newSku, (GooglePlayReplacementMode)desiredProrationMode);
        }

        [Obsolete("Use UpgradeDowngradeSubscription(string, string, GooglePlayReplacementMode) instead.", false)]
        public void UpgradeDowngradeSubscription(string oldSku, string newSku, GooglePlayProrationMode desiredProrationMode)
        {
            UpgradeDowngradeSubscription(oldSku, newSku, (GooglePlayReplacementMode)(int)desiredProrationMode);
        }

        public void UpgradeDowngradeSubscription(string oldSku, string newSku, GooglePlayReplacementMode desiredReplacementMode)
        {
            Debug.Log($"FakeGooglePlayStoreExtensions: UpgradeDowngradeSubscription({oldSku} -> {newSku}, mode={desiredReplacementMode})");
        }

        public void RestoreTransactions(Action<bool, string> callback)
        {
            // Documented FakeGooglePlayStoreExtensions behavior (SPEC.md 4.3): safe no-op.
        }

        [Obsolete("Use RestoreTransactions(Action<bool, string>) instead.", false)]
        public void RestoreTransactions(Action<bool> callback)
        {
            // Documented FakeGooglePlayStoreExtensions behavior (SPEC.md 4.3): safe no-op.
        }

        public void ConfirmSubscriptionPriceChange(string productId, Action<bool> callback)
        {
            callback?.Invoke(true);
        }

        public bool IsPurchasedProductDeferred(Product product)
        {
            return false;
        }

        public GooglePurchaseState GetPurchaseState(Product product)
        {
            throw new NotImplementedException("FakeGooglePlayStoreExtensions does not support GetPurchaseState.");
        }

        public string GetObfuscatedAccountId(Product product)
        {
            throw new NotImplementedException("FakeGooglePlayStoreExtensions does not support GetObfuscatedAccountId.");
        }

        public string GetObfuscatedProfileId(Product product)
        {
            throw new NotImplementedException("FakeGooglePlayStoreExtensions does not support GetObfuscatedProfileId.");
        }
    }

    [Obsolete("UDP support is deprecated.", false)]
    public class FakeUDPExtension : IUDPExtensions
    {
        private bool m_DebugLogEnabled;
        private Action<Product> m_DeferredListener;

        public FakeUDPExtension() { }

        public object GetUserInfo() => null;
        public string GetLastInitializationError() => string.Empty;
        public string GetLastPurchaseError() => string.Empty;
        public void EnableDebugLog(bool enable) => m_DebugLogEnabled = enable;
        public void RegisterPurchaseDeferredListener(Action<Product> action) => m_DeferredListener = action;
    }

    internal sealed class FakeAppleExtensions : IAppleExtensions, IAppleConfiguration
    {
        private readonly Dictionary<string, AppleStorePromotionVisibility> m_Visibility =
            new Dictionary<string, AppleStorePromotionVisibility>(StringComparer.Ordinal);
        private List<Product> m_PromotionOrder = new List<Product>();
        private Action<Product> m_DeferredListener;
        private Action<Product> m_PromoInterceptor;
        private Action<List<Product>> m_EntitlementsRevoked;
        private string m_ApplicationUsername;

        public string appReceipt => string.Empty;
        public bool canMakePayments => true;
        public bool simulateAskToBuy { get; set; }

        public void SetApplePromotionalPurchaseInterceptorCallback(Action<Product> callback) => m_PromoInterceptor = callback;
        public void SetEntitlementsRevokedListener(Action<List<Product>> callback) => m_EntitlementsRevoked = callback;

        public void RefreshAppReceipt(Action<string> successCallback, Action<string> errorCallback)
        {
            successCallback?.Invoke(appReceipt);
        }

        public void RefreshAppReceipt(Action<string> successCallback, Action errorCallback)
        {
            successCallback?.Invoke(appReceipt);
        }

        public string GetTransactionReceiptForProduct(Product product)
        {
            return product != null ? product.receipt : string.Empty;
        }

        public void RestoreTransactions(Action<bool, string> callback)
        {
            callback?.Invoke(true, null);
        }

        public void RestoreTransactions(Action<bool> callback)
        {
            callback?.Invoke(true);
        }

        public void RegisterPurchaseDeferredListener(Action<Product> callback)
        {
            m_DeferredListener = callback;
        }

        public void SetApplicationUsername(string applicationUsername)
        {
            m_ApplicationUsername = applicationUsername;
        }

        public void FetchStorePromotionOrder(Action<List<Product>> successCallback, Action errorCallback)
        {
            successCallback?.Invoke(new List<Product>(m_PromotionOrder));
        }

        public void SetStorePromotionOrder(List<Product> products)
        {
            m_PromotionOrder = products != null ? new List<Product>(products) : new List<Product>();
        }

        public void FetchStorePromotionVisibility(Product product, Action<string, AppleStorePromotionVisibility> successCallback, Action errorCallback)
        {
            string id = product?.definition?.storeSpecificId ?? string.Empty;
            AppleStorePromotionVisibility vis = m_Visibility.TryGetValue(id, out AppleStorePromotionVisibility found)
                ? found
                : AppleStorePromotionVisibility.Default;
            successCallback?.Invoke(id, vis);
        }

        public void SetStorePromotionVisibility(Product product, AppleStorePromotionVisibility visible)
        {
            string id = product?.definition?.storeSpecificId;
            if (!string.IsNullOrEmpty(id))
                m_Visibility[id] = visible;
        }

        public void ContinuePromotionalPurchases()
        {
            // No pending promotional purchases in FakeStore.
        }

        public Dictionary<string, string> GetIntroductoryPriceDictionary()
        {
            return new Dictionary<string, string>();
        }

        public Dictionary<string, string> GetProductDetails()
        {
            return new Dictionary<string, string>();
        }

        public void PresentCodeRedemptionSheet()
        {
            Debug.Log("FakeAppleExtensions: PresentCodeRedemptionSheet invoked.");
        }
    }

    internal sealed class FakeMicrosoftExtensions : IMicrosoftExtensions, IMicrosoftConfiguration
    {
        public bool useMockBillingSystem { get; set; }

        public void RestoreTransactions()
        {
            Debug.Log("FakeMicrosoftExtensions: RestoreTransactions invoked.");
        }
    }

    internal sealed class TransactionHistoryExtensionsImpl : ITransactionHistoryExtensions, IPurchaseFailureRecorder
    {
        private PurchaseFailureDescription m_LastFailure;
        private StoreSpecificPurchaseErrorCode m_LastErrorCode = StoreSpecificPurchaseErrorCode.Unknown;

        public void RecordPurchaseFailure(PurchaseFailureDescription desc)
        {
            m_LastFailure = desc;
            m_LastErrorCode = StoreSpecificPurchaseErrorCode.Unknown;
        }

        public void RecordFailure(PurchaseFailureDescription desc, StoreSpecificPurchaseErrorCode code = StoreSpecificPurchaseErrorCode.Unknown)
        {
            m_LastFailure = desc;
            m_LastErrorCode = code;
        }

        public PurchaseFailureDescription GetLastPurchaseFailureDescription()
        {
            return m_LastFailure;
        }

        public StoreSpecificPurchaseErrorCode GetLastStoreSpecificPurchaseErrorCode()
        {
            return m_LastErrorCode;
        }
    }
}
