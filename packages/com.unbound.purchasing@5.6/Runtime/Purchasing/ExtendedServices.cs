// Clean-room Unbound implementations of Extended Store/Product/Purchase Services (MIT License)

using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine.Purchasing.PaymentProviders;
using UnityEngine.Purchasing.Security;

namespace UnityEngine.Purchasing
{
    internal sealed class AppleOrderInfoImpl : IAppleOrderInfo
    {
        public string AppReceipt { get; internal set; } = string.Empty;
        public Guid? AppAccountToken { get; set; }
        public string OriginalTransactionID { get; set; } = string.Empty;
        public OwnershipType OwnershipType { get; set; } = OwnershipType.Purchased;
        public string StoreName { get; set; } = AppleAppStore.Name;
        public string jwsRepresentation { get; set; } = string.Empty;
    }

    internal sealed class GoogleOrderInfoImpl : IGoogleOrderInfo
    {
        public string OrderId { get; internal set; } = string.Empty;
        public string PurchaseToken { get; internal set; } = string.Empty;
        public string ObfuscatedAccountId { get; set; }
        public string ObfuscatedProfileId { get; set; }
    }

    internal sealed class PaymentProvidersOrderInfoImpl : IPaymentProvidersOrderInfo
    {
        public string CustomReferenceId { get; internal set; } = string.Empty;
        public IReadOnlyDictionary<string, string> Metadata { get; internal set; } = new Dictionary<string, string>();
    }

    internal interface IGoogleAccountIdentifiersSink
    {
        void SetObfuscatedAccountId(string accountId);
        void SetObfuscatedProfileId(string profileId);
        void EndConnection();
    }

    internal interface IAppleStoreBridgeSink
    {
        bool CanMakePayments { get; }
        string AppReceipt { get; }
        bool SimulateAskToBuy { get; set; }
        void SetAppAccountToken(Guid appAccountToken);
        void RefreshAppReceipt(Action<string> successCallback, Action<string> errorCallback);
        void PresentCodeRedemptionSheet();
    }

    internal sealed class AppleStoreExtendedServiceImpl : IAppleStoreExtendedService
    {
        private readonly IStoreWrapper m_Wrapper;
        private Guid m_AppAccountToken;

        public AppleStoreExtendedServiceImpl(IStoreWrapper wrapper)
        {
            m_Wrapper = wrapper;
        }

        public bool canMakePayments => m_Wrapper?.instance is IAppleStoreBridgeSink sink ? sink.CanMakePayments : true;

        public void ClearTransactionLog() { }
        public void ClearTransactionLog(bool debugOnly) { }

        public void FetchStorefront(Action<AppleStorefront> successCallback, Action<string> errorCallback)
        {
            successCallback?.Invoke(new AppleStorefront("USA", "143441"));
        }

        public void SetAppAccountToken(Guid appAccountToken)
        {
            m_AppAccountToken = appAccountToken;
            if (m_Wrapper?.instance is IAppleStoreBridgeSink sink)
                sink.SetAppAccountToken(appAccountToken);
        }

        internal Guid GetAppAccountToken() => m_AppAccountToken;
    }

    internal sealed class AppleStoreExtendedProductServiceImpl : IAppleStoreExtendedProductService
    {
        private readonly ProductCache m_Cache;
        private readonly List<string> m_PromotionOrder = new List<string>();
        private readonly Dictionary<string, AppleStorePromotionVisibility> m_PromotionVisibility = new Dictionary<string, AppleStorePromotionVisibility>();

        public AppleStoreExtendedProductServiceImpl(ProductCache cache)
        {
            m_Cache = cache;
        }

        public void FetchStorePromotionOrder(Action<List<Product>> successCallback, Action<string> errorCallback)
        {
            var list = new List<Product>(m_PromotionOrder.Count);
            for (int i = 0; i < m_PromotionOrder.Count; i++)
            {
                var p = m_Cache.FindOrDefault(m_PromotionOrder[i]);
                if (p != null) list.Add(p);
            }
            successCallback?.Invoke(list);
        }

        public void FetchStorePromotionVisibility(Product product, Action<string, AppleStorePromotionVisibility> successCallback, Action<string> errorCallback)
        {
            FetchStorePromotionVisibility(product?.definition?.id, successCallback, errorCallback);
        }

        public void FetchStorePromotionVisibility(string catalogListingId, Action<string, AppleStorePromotionVisibility> successCallback, Action<string> errorCallback)
        {
            if (string.IsNullOrEmpty(catalogListingId))
            {
                errorCallback?.Invoke("Product ID is null or empty.");
                return;
            }
            var vis = m_PromotionVisibility.TryGetValue(catalogListingId, out var v) ? v : AppleStorePromotionVisibility.Default;
            successCallback?.Invoke(catalogListingId, vis);
        }

        public Dictionary<string, string> GetIntroductoryPriceDictionary() => new Dictionary<string, string>();
        public Dictionary<string, string> GetProductDetails() => new Dictionary<string, string>();

        public void SetStorePromotionOrder(List<Product> products)
        {
            m_PromotionOrder.Clear();
            if (products == null) return;
            for (int i = 0; i < products.Count; i++)
            {
                if (products[i]?.definition != null)
                    m_PromotionOrder.Add(products[i].definition.id);
            }
        }

        public void SetStorePromotionOrder(List<string> catalogListingIds)
        {
            m_PromotionOrder.Clear();
            if (catalogListingIds == null) return;
            for (int i = 0; i < catalogListingIds.Count; i++)
            {
                if (!string.IsNullOrEmpty(catalogListingIds[i]))
                    m_PromotionOrder.Add(catalogListingIds[i]);
            }
        }

        public void SetStorePromotionVisibility(Product product, AppleStorePromotionVisibility visible)
        {
            SetStorePromotionVisibility(product?.definition?.id, visible);
        }

        public void SetStorePromotionVisibility(string catalogListingId, AppleStorePromotionVisibility visible)
        {
            if (!string.IsNullOrEmpty(catalogListingId))
                m_PromotionVisibility[catalogListingId] = visible;
        }
    }

    internal sealed class AppleStoreExtendedPurchaseServiceImpl : IAppleStoreExtendedPurchaseService
    {
        private readonly IStoreWrapper m_Wrapper;
        private bool m_SimulateAskToBuy;
        private bool m_RefreshAppReceipt;

        public AppleStoreExtendedPurchaseServiceImpl(IStoreWrapper wrapper)
        {
            m_Wrapper = wrapper;
        }

        public string appReceipt => m_Wrapper?.instance is IAppleStoreBridgeSink sink ? sink.AppReceipt : string.Empty;

        public bool simulateAskToBuy
        {
            get => m_Wrapper?.instance is IAppleStoreBridgeSink sink ? sink.SimulateAskToBuy : m_SimulateAskToBuy;
            set
            {
                m_SimulateAskToBuy = value;
                if (m_Wrapper?.instance is IAppleStoreBridgeSink sink)
                    sink.SimulateAskToBuy = value;
            }
        }

        public event Action<string> OnEntitlementRevoked;
        public event Action<Product> OnPromotionalPurchaseIntercepted;

        internal void NotifyEntitlementRevoked(string productId) => OnEntitlementRevoked?.Invoke(productId);
        internal void NotifyPromotionalPurchaseIntercepted(Product product) => OnPromotionalPurchaseIntercepted?.Invoke(product);

        public void ContinuePromotionalPurchases() { }

        public void PresentCodeRedemptionSheet()
        {
            if (m_Wrapper?.instance is IAppleStoreBridgeSink sink)
                sink.PresentCodeRedemptionSheet();
        }

        public void RefreshAppReceipt(Action<string> successCallback, Action<string> errorCallback)
        {
            if (m_Wrapper?.instance is IAppleStoreBridgeSink sink)
                sink.RefreshAppReceipt(successCallback, errorCallback);
            else
                errorCallback?.Invoke("App receipt refresh is unavailable on this store.");
        }

        public void SetRefreshAppReceipt(bool refreshAppReceipt) => m_RefreshAppReceipt = refreshAppReceipt;
        internal bool GetRefreshAppReceipt() => m_RefreshAppReceipt;
    }

    internal sealed class GooglePlayStoreExtendedServiceImpl : IGooglePlayStoreExtendedService
    {
        private readonly IStoreWrapper m_Wrapper;
        private string m_AccountId;
        private string m_ProfileId;

        public GooglePlayStoreExtendedServiceImpl(IStoreWrapper wrapper)
        {
            m_Wrapper = wrapper;
        }

        public void EndConnection()
        {
            if (m_Wrapper?.instance is IGoogleAccountIdentifiersSink sink)
                sink.EndConnection();
        }

        public void SetObfuscatedAccountId(string accountId)
        {
            m_AccountId = accountId;
            if (m_Wrapper?.instance is IGoogleAccountIdentifiersSink sink)
                sink.SetObfuscatedAccountId(accountId);
        }

        public void SetObfuscatedProfileId(string profileId)
        {
            m_ProfileId = profileId;
            if (m_Wrapper?.instance is IGoogleAccountIdentifiersSink sink)
                sink.SetObfuscatedProfileId(profileId);
        }

        internal string GetObfuscatedAccountId() => m_AccountId;
        internal string GetObfuscatedProfileId() => m_ProfileId;
    }

    internal sealed class GooglePlayStoreExtendedPurchaseServiceImpl : IGooglePlayStoreExtendedPurchaseService
    {
        private readonly IPurchaseService m_PurchaseService;
        private readonly ProductCache m_Cache;

        public event Action<DeferredPaymentUntilRenewalDateOrder> OnDeferredPaymentUntilRenewalDate;

        public GooglePlayStoreExtendedPurchaseServiceImpl(IPurchaseService purchaseService, ProductCache cache)
        {
            m_PurchaseService = purchaseService;
            m_Cache = cache;
        }

        internal void NotifyDeferredPaymentUntilRenewalDate(DeferredPaymentUntilRenewalDateOrder order) =>
            OnDeferredPaymentUntilRenewalDate?.Invoke(order);

        public string GetObfuscatedAccountId(Order order) => order?.Info?.Google?.ObfuscatedAccountId;
        public string GetObfuscatedProfileId(Order order) => order?.Info?.Google?.ObfuscatedProfileId;

        public GooglePurchaseState? GetPurchaseState(Order order)
        {
            if (order == null) return null;
            if (order is DeferredOrder) return GooglePurchaseState.Deferred;
            if (order is ConfirmedOrder || order is PendingOrder) return GooglePurchaseState.Purchased;
            return null;
        }

        public bool IsOrderDeferred(Order order) => order is DeferredOrder;

        public void UpgradeDowngradeSubscription(Order currentOrder, Product newProduct, GooglePlayReplacementMode desiredReplacementMode)
        {
            if (newProduct != null)
                m_PurchaseService?.PurchaseProduct(newProduct);
        }

        public void UpgradeDowngradeSubscription(Order currentOrder, string newCatalogListingId, GooglePlayReplacementMode desiredReplacementMode)
        {
            var prod = m_Cache?.FindByCatalogListingId(newCatalogListingId);
            if (prod != null)
                m_PurchaseService?.PurchaseProduct(prod);
        }

        public void UpgradeDowngradeSubscription(Product oldProduct, Product newProduct)
        {
            UpgradeDowngradeSubscription(oldProduct, newProduct, GooglePlayReplacementMode.UnknownReplacementMode);
        }

        public void UpgradeDowngradeSubscription(Product oldProduct, Product newProduct, GooglePlayProrationMode desiredProrationMode)
        {
            UpgradeDowngradeSubscription(oldProduct, newProduct, (GooglePlayReplacementMode)(int)desiredProrationMode);
        }

        public void UpgradeDowngradeSubscription(Product oldProduct, Product newProduct, GooglePlayReplacementMode desiredReplacementMode)
        {
            if (newProduct != null)
                m_PurchaseService?.PurchaseProduct(newProduct);
        }
    }

    internal sealed class PaymentProvidersExtendedServiceImpl : IPaymentProvidersExtendedService
    {
        private CheckoutPresentationMode m_CheckoutMode = CheckoutPresentationMode.ExternalBrowser;
        private CheckoutPresentationMode m_WebshopMode = CheckoutPresentationMode.ExternalBrowser;
        private string m_DeepLinkScheme;
        private IWebViewLauncher m_WebViewLauncher;

        public Task<EligiblePaymentProviders> GetEligiblePaymentProviders()
        {
            return Task.FromResult(new EligiblePaymentProviders(Array.Empty<string>(), false));
        }

        public Task<IReadOnlyDictionary<string, PurchaseEligibility>> GetPurchaseEligibility(IReadOnlyList<string> catalogListingIds)
        {
            var result = new Dictionary<string, PurchaseEligibility>();
            if (catalogListingIds != null)
            {
                for (int i = 0; i < catalogListingIds.Count; i++)
                {
                    string id = catalogListingIds[i];
                    if (string.IsNullOrEmpty(id)) continue;
                    result[id] = new PurchaseEligibility
                    {
                        CatalogListingId = id,
                        Eligible = false,
                        FailureReason = PurchaseEligibilityFailureReason.CatalogUnavailable,
                        FailureMessage = "Payment provider service is unavailable offline.",
                    };
                }
            }
            return Task.FromResult<IReadOnlyDictionary<string, PurchaseEligibility>>(result);
        }

        public void SetCheckoutPresentationMode(CheckoutPresentationMode mode) => m_CheckoutMode = mode;
        public void SetDeepLinkScheme(string scheme) => m_DeepLinkScheme = scheme;
        public void SetWebViewLauncher(IWebViewLauncher launcher) => m_WebViewLauncher = launcher;
        public void SetWebshopPresentationMode(CheckoutPresentationMode mode) => m_WebshopMode = mode;
    }

    internal sealed class PaymentProvidersExtendedPurchaseServiceImpl : IPaymentProvidersExtendedPurchaseService
    {
        private readonly IPurchaseService m_PurchaseService;
        private Func<PaymentProviderComplianceContext, Task<bool>> m_ComplianceCheck;
        private IReadOnlyDictionary<string, string> m_CustomMetadata;
        private string m_CustomReferenceId;
        private string m_PaymentProviderOverride;

        public PaymentProvidersExtendedPurchaseServiceImpl(IPurchaseService purchaseService)
        {
            m_PurchaseService = purchaseService;
        }

        public Task<string> GenerateURL(string catalogListingId, IReadOnlyList<PaymentProviderToken> externalTokens = null)
        {
            return Task.FromResult(string.Empty);
        }

        public void Purchase(ICart cart, string paymentProviderName)
        {
            m_PurchaseService?.Purchase(cart);
        }

        public void PurchaseProduct(string catalogListingId, string paymentProviderName)
        {
            m_PurchaseService?.PurchaseProduct(catalogListingId);
        }

        public Task RedirectToWebshop(string catalogListingId = null, IReadOnlyList<PaymentProviderToken> externalTokens = null)
        {
            return Task.CompletedTask;
        }

        public void SetComplianceCheck(Func<PaymentProviderComplianceContext, Task<bool>> complianceCheck) => m_ComplianceCheck = complianceCheck;
        public void SetCustomMetadata(IReadOnlyDictionary<string, string> customMetadata) => m_CustomMetadata = customMetadata;
        public void SetCustomReferenceId(string customReferenceId) => m_CustomReferenceId = customReferenceId;
        public void SetPaymentProviderOverride(string paymentProviderOverride) => m_PaymentProviderOverride = paymentProviderOverride;
    }
}
