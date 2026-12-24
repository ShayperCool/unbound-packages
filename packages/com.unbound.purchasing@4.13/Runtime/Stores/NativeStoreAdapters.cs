// Clean-room Unbound native store adapters for Apple StoreKit, WinRT, and Android JNI (MIT License)

using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using UnityEngine.Purchasing.Default;
using UnityEngine.Purchasing.Extension;
using UnityEngine.Purchasing.MiniJSON;

namespace UnityEngine.Purchasing
{
    internal sealed class AppleNativeStoreAdapter : AbstractStore, IAppleExtensions, IAppleConfiguration
    {
        private static AppleNativeStoreAdapter s_ActiveInstance;
        private static readonly UnityPurchasingCallback s_StaticCallback = OnNativeCallbackStatic;

        private readonly INativeAppleStore m_Native;
        private readonly Dictionary<string, string> m_ProductDetails = new Dictionary<string, string>(StringComparer.Ordinal);
        private readonly Dictionary<string, string> m_IntroductoryPrices = new Dictionary<string, string>(StringComparer.Ordinal);

        private IStoreCallback m_Callback;
        private Action<bool, string> m_RestoreCallback;
        private Action<string> m_RefreshSuccess;
        private Action<string> m_RefreshError;
        private Action<Product> m_DeferredListener;
        private Action<Product> m_PromoInterceptor;
        private Action<List<Product>> m_EntitlementsRevoked;
        private Action<List<Product>> m_PromoOrderSuccess;
        private Action m_PromoOrderError;
        private Action<string, AppleStorePromotionVisibility> m_PromoVisSuccess;
        private Action m_PromoVisError;
        private string m_LastVisibilityProductId;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticState()
        {
            s_ActiveInstance = null;
        }

        [AOT.MonoPInvokeCallback(typeof(UnityPurchasingCallback))]
        private static void OnNativeCallbackStatic(
            string subject,
            string payload,
            string receipt,
            string transactionId,
            string originalTransactionId,
            bool isRestored)
        {
            s_ActiveInstance?.OnNativeCallback(subject, payload, receipt, transactionId, originalTransactionId, isRestored);
        }

        public string appReceipt => m_Native.appReceipt;
        public bool canMakePayments => m_Native.canMakePayments;
        public bool simulateAskToBuy
        {
            get => m_Native.simulateAskToBuy;
            set => m_Native.simulateAskToBuy = value;
        }

        public AppleNativeStoreAdapter(INativeAppleStore native)
        {
            m_Native = native ?? throw new ArgumentNullException(nameof(native));
        }

        public override void Initialize(IStoreCallback callback)
        {
            m_Callback = callback;
            s_ActiveInstance = this;
            m_Native.SetUnityPurchasingCallback(s_StaticCallback);
            m_Native.AddTransactionObserver();
        }

        public override void RetrieveProducts(ReadOnlyCollection<ProductDefinition> products)
        {
            var list = new List<object>(products != null ? products.Count : 0);
            if (products != null)
            {
                for (int i = 0; i < products.Count; i++)
                {
                    ProductDefinition p = products[i];
                    if (p == null) continue;
                    list.Add(new Dictionary<string, object>
                    {
                        ["id"] = p.id,
                        ["storeSpecificId"] = p.storeSpecificId,
                        ["type"] = p.type.ToString(),
                    });
                }
            }
            m_Native.RetrieveProducts(MiniJson.JsonEncode(list));
        }

        public override void Purchase(ProductDefinition product, string developerPayload)
        {
            if (product == null)
                return;
            var obj = new Dictionary<string, object>
            {
                ["id"] = product.id,
                ["storeSpecificId"] = product.storeSpecificId,
                ["type"] = product.type.ToString(),
            };
            m_Native.Purchase(MiniJson.JsonEncode(obj), developerPayload ?? string.Empty);
        }

        public override void FinishTransaction(ProductDefinition product, string transactionId)
        {
            var obj = product != null
                ? new Dictionary<string, object> { ["id"] = product.id, ["storeSpecificId"] = product.storeSpecificId }
                : new Dictionary<string, object>();
            m_Native.FinishTransaction(MiniJson.JsonEncode(obj), transactionId ?? string.Empty);
        }

        public void SetApplePromotionalPurchaseInterceptorCallback(Action<Product> callback)
        {
            m_PromoInterceptor = callback;
            if (callback != null)
                m_Native.InterceptPromotionalPurchases();
        }

        public void SetEntitlementsRevokedListener(Action<List<Product>> callback) => m_EntitlementsRevoked = callback;

        public void RefreshAppReceipt(Action<string> successCallback, Action<string> errorCallback)
        {
            m_RefreshSuccess = successCallback;
            m_RefreshError = errorCallback;
            m_Native.RefreshAppReceipt();
        }

        public void RefreshAppReceipt(Action<string> successCallback, Action errorCallback)
        {
            RefreshAppReceipt(successCallback, errorCallback != null ? (Action<string>)(_ => errorCallback()) : null);
        }

        public string GetTransactionReceiptForProduct(Product product)
        {
            string id = product?.definition?.storeSpecificId;
            return !string.IsNullOrEmpty(id) ? m_Native.GetTransactionReceiptForProductId(id) : string.Empty;
        }

        public void RestoreTransactions(Action<bool, string> callback)
        {
            m_RestoreCallback = callback;
            m_Native.RestoreTransactions();
        }

        public void RestoreTransactions(Action<bool> callback)
        {
            RestoreTransactions(callback != null ? (Action<bool, string>)((ok, _) => callback(ok)) : null);
        }

        public void RegisterPurchaseDeferredListener(Action<Product> callback) => m_DeferredListener = callback;
        public void SetApplicationUsername(string applicationUsername) => m_Native.SetApplicationUsername(applicationUsername ?? string.Empty);

        public void FetchStorePromotionOrder(Action<List<Product>> successCallback, Action errorCallback)
        {
            m_PromoOrderSuccess = successCallback;
            m_PromoOrderError = errorCallback;
            m_Native.FetchStorePromotionOrder();
        }

        public void SetStorePromotionOrder(List<Product> products)
        {
            var ids = new List<string>(products != null ? products.Count : 0);
            if (products != null)
            {
                for (int i = 0; i < products.Count; i++)
                {
                    if (products[i]?.definition?.storeSpecificId != null)
                        ids.Add(products[i].definition.storeSpecificId);
                }
            }
            m_Native.SetStorePromotionOrder(MiniJson.JsonEncode(ids));
        }

        public void FetchStorePromotionVisibility(Product product, Action<string, AppleStorePromotionVisibility> successCallback, Action errorCallback)
        {
            m_LastVisibilityProductId = product?.definition?.storeSpecificId ?? string.Empty;
            m_PromoVisSuccess = successCallback;
            m_PromoVisError = errorCallback;
            m_Native.FetchStorePromotionVisibility(m_LastVisibilityProductId);
        }

        public void SetStorePromotionVisibility(Product product, AppleStorePromotionVisibility visible)
        {
            string id = product?.definition?.storeSpecificId;
            if (!string.IsNullOrEmpty(id))
                m_Native.SetStorePromotionVisibility(id, visible.ToString());
        }

        public void ContinuePromotionalPurchases() => m_Native.ContinuePromotionalPurchases();

        public Dictionary<string, string> GetIntroductoryPriceDictionary()
        {
            return new Dictionary<string, string>(m_IntroductoryPrices, StringComparer.Ordinal);
        }

        public Dictionary<string, string> GetProductDetails()
        {
            return new Dictionary<string, string>(m_ProductDetails, StringComparer.Ordinal);
        }

        public void PresentCodeRedemptionSheet() => m_Native.PresentCodeRedemptionSheet();

        private void OnNativeCallback(string subject, string payload, string receipt, string transactionId, string originalTransactionId, bool isRestored)
        {
            switch (subject)
            {
                case "OnProductsRetrieved":
                    var descs = new List<ProductDescription>();
                    if (MiniJson.JsonDecode(payload) is List<object> items)
                    {
                        for (int i = 0; i < items.Count; i++)
                        {
                            if (items[i] is Dictionary<string, object> d)
                            {
                                string sku = d.GetString("storeSpecificId", string.Empty);
                                var meta = d.GetHash("metadata");
                                decimal price = ParseDecimal(meta, "localizedPrice");
                                string familyShareable = meta != null ? meta.GetString("isFamilyShareable", "false") : "false";
                                var pm = new AppleProductMetadata(
                                    meta != null ? meta.GetString("localizedPriceString", "$0.00") : "$0.00",
                                    meta != null ? meta.GetString("localizedTitle", sku) : sku,
                                    meta != null ? meta.GetString("localizedDescription", string.Empty) : string.Empty,
                                    meta != null ? meta.GetString("isoCurrencyCode", "USD") : "USD",
                                    price,
                                    string.Equals(familyShareable, "true", StringComparison.OrdinalIgnoreCase));
                                descs.Add(new ProductDescription(sku, pm, receipt, transactionId));
                                if (!string.IsNullOrEmpty(sku))
                                {
                                    m_ProductDetails[sku] = MiniJson.JsonEncode(d);
                                    if (meta != null && meta.TryGetValue("introductoryPrice", out object introVal) && introVal != null)
                                        m_IntroductoryPrices[sku] = MiniJson.JsonEncode(meta);
                                }
                            }
                        }
                    }
                    m_Callback?.OnProductsRetrieved(descs);
                    break;
                case "OnPurchaseSucceeded":
                    Product p = m_Callback?.FindProductById(payload);
                    if (p != null)
                    {
                        p.appleOriginalTransactionID = originalTransactionId;
                        p.appleProductIsRestored = isRestored;
                    }
                    m_Callback?.OnPurchaseSucceeded(payload, receipt, transactionId);
                    break;
                case "OnPurchaseFailed":
                    m_Callback?.OnPurchaseFailed(ParsePurchaseFailure(payload, receipt));
                    break;
                case "OnTransactionsRestoredSuccess":
                    m_RestoreCallback?.Invoke(true, null);
                    break;
                case "OnTransactionsRestoredFail":
                    m_RestoreCallback?.Invoke(false, payload);
                    break;
                case "OnAppReceiptRefreshed":
                    m_RefreshSuccess?.Invoke(payload ?? appReceipt);
                    break;
                case "OnAppReceiptRefreshFailed":
                    m_RefreshError?.Invoke(payload ?? "App receipt refresh failed.");
                    break;
                case "OnPurchaseDeferred":
                    Product deferred = m_Callback?.FindProductById(payload);
                    if (deferred != null)
                        m_DeferredListener?.Invoke(deferred);
                    break;
                case "OnPromotionalPurchaseAttempted":
                    Product promoProduct = m_Callback?.FindProductById(payload);
                    if (promoProduct != null)
                        m_PromoInterceptor?.Invoke(promoProduct);
                    break;
                case "OnEntitlementsRevoked":
                    if (m_EntitlementsRevoked != null)
                        m_EntitlementsRevoked.Invoke(ResolveProductIdList(payload));
                    break;
                case "OnFetchStorePromotionOrderSucceeded":
                    m_PromoOrderSuccess?.Invoke(ResolveProductIdList(payload));
                    break;
                case "OnFetchStorePromotionOrderFailed":
                    m_PromoOrderError?.Invoke();
                    break;
                case "OnFetchStorePromotionVisibilitySucceeded":
                    Enum.TryParse(payload, out AppleStorePromotionVisibility vis);
                    m_PromoVisSuccess?.Invoke(m_LastVisibilityProductId, vis);
                    break;
                case "OnFetchStorePromotionVisibilityFailed":
                    m_PromoVisError?.Invoke();
                    break;
            }
        }

        private List<Product> ResolveProductIdList(string jsonArray)
        {
            var resolved = new List<Product>();
            if (MiniJson.JsonDecode(jsonArray) is List<object> ids)
            {
                for (int i = 0; i < ids.Count; i++)
                {
                    if (ids[i] is string id)
                    {
                        Product found = m_Callback?.FindProductById(id);
                        if (found != null)
                            resolved.Add(found);
                    }
                }
            }
            return resolved;
        }

        private static decimal ParseDecimal(Dictionary<string, object> dict, string key)
        {
            return NativeStoreJsonHelpers.ParseDecimal(dict, key);
        }

        private static PurchaseFailureDescription ParsePurchaseFailure(string payload, string fallbackMessage)
        {
            return NativeStoreJsonHelpers.ParsePurchaseFailure(payload, fallbackMessage);
        }
    }

    internal sealed class WinRTNativeStoreAdapter : AbstractStore, IWindowsIAPCallback, IMicrosoftExtensions
    {
        private readonly IMicrosoftConfiguration m_Config;
        private IWindowsIAP m_WindowsIap;
        private IStoreCallback m_Callback;

        public WinRTNativeStoreAdapter(IMicrosoftConfiguration config)
        {
            m_Config = config ?? throw new ArgumentNullException(nameof(config));
        }

        public override void Initialize(IStoreCallback callback)
        {
            m_Callback = callback;
            m_WindowsIap = Default.Factory.Create(m_Config.useMockBillingSystem);
            m_WindowsIap.Initialize(this);
        }

        public override void RetrieveProducts(ReadOnlyCollection<ProductDefinition> products)
        {
            if (m_WindowsIap == null)
            {
                m_Callback?.OnSetupFailed(InitializationFailureReason.PurchasingUnavailable, "WinRT IAP store is not initialized.");
                return;
            }

            if (m_Config.useMockBillingSystem)
            {
                var winProds = new List<WinProductDescription>(products != null ? products.Count : 0);
                if (products != null)
                {
                    for (int i = 0; i < products.Count; i++)
                    {
                        ProductDefinition p = products[i];
                        if (p == null) continue;
                        winProds.Add(new WinProductDescription(p.storeSpecificId, "$0.01", p.id, p.id, "USD", 0.01m, null, null, p.type == ProductType.Consumable));
                    }
                }
                m_WindowsIap.BuildDummyProducts(winProds);
            }

            m_WindowsIap.RetrieveProducts(true);
        }

        public override void Purchase(ProductDefinition product, string developerPayload)
        {
            if (product != null && m_WindowsIap != null)
                m_WindowsIap.Purchase(product.storeSpecificId);
        }

        public override void FinishTransaction(ProductDefinition product, string transactionId)
        {
            m_WindowsIap?.FinaliseTransaction(transactionId);
        }

        public void RestoreTransactions()
        {
            m_WindowsIap?.RetrieveProducts(true);
        }

        public void OnProductListReceived(WinProductDescription[] winProducts)
        {
            var list = new List<ProductDescription>(winProducts != null ? winProducts.Length : 0);
            if (winProducts != null)
            {
                for (int i = 0; i < winProducts.Length; i++)
                {
                    WinProductDescription wp = winProducts[i];
                    if (wp == null) continue;
                    var meta = new ProductMetadata(wp.price, wp.title, wp.description, wp.ISOCurrencyCode, wp.priceDecimal);
                    list.Add(new ProductDescription(wp.platformSpecificID, meta, wp.receipt, wp.transactionID));
                }
            }
            m_Callback?.OnProductsRetrieved(list);
        }

        public void OnProductListError(string message) => m_Callback?.OnSetupFailed(InitializationFailureReason.PurchasingUnavailable, message);
        public void OnPurchaseSucceeded(string productId, string receipt, string transactionId) => m_Callback?.OnPurchaseSucceeded(productId, receipt, transactionId);
        public void OnPurchaseFailed(string productId, string error) => m_Callback?.OnPurchaseFailed(new PurchaseFailureDescription(productId, PurchaseFailureReason.Unknown, error));
        public void log(string message) => Debug.Log(message);
        public void logError(string error) => Debug.LogError(error);
    }

    internal sealed class AndroidJniStoreAdapter : AbstractStore
    {
        private readonly string m_JavaClassName;
        private readonly Action<AndroidJavaObject> m_OnBridgeCreated;
        private AndroidJavaObject m_Bridge;
        private NativeStoreCallbackProxy m_Proxy;
        private IStoreCallback m_Callback;

        public AndroidJniStoreAdapter(string javaClassName, Action<AndroidJavaObject> onBridgeCreated)
        {
            m_JavaClassName = javaClassName;
            m_OnBridgeCreated = onBridgeCreated;
        }

        public override void Initialize(IStoreCallback callback)
        {
            m_Callback = callback;
            m_Bridge?.Dispose();
            m_Bridge = null;

            try
            {
                m_Proxy = new NativeStoreCallbackProxy(callback);
                using (var cls = new AndroidJavaClass(m_JavaClassName))
                {
                    m_Bridge = cls.CallStatic<AndroidJavaObject>("instance", m_Proxy);
                }
                if (m_Bridge != null)
                    m_OnBridgeCreated?.Invoke(m_Bridge);
            }
            catch (Exception ex)
            {
                m_Bridge?.Dispose();
                m_Bridge = null;
                Debug.LogWarning($"AndroidJniStoreAdapter: Native store class '{m_JavaClassName}' unavailable ({ex.Message}).");
                m_Callback?.OnSetupFailed(InitializationFailureReason.PurchasingUnavailable, ex.Message);
            }
        }

        public override void RetrieveProducts(ReadOnlyCollection<ProductDefinition> products)
        {
            if (m_Bridge == null)
            {
                m_Callback?.OnSetupFailed(InitializationFailureReason.PurchasingUnavailable, "Android native billing bridge is not initialized.");
                return;
            }
            var list = new List<object>(products != null ? products.Count : 0);
            if (products != null)
            {
                for (int i = 0; i < products.Count; i++)
                {
                    ProductDefinition p = products[i];
                    if (p == null) continue;
                    list.Add(new Dictionary<string, object>
                    {
                        ["id"] = p.id,
                        ["storeSpecificId"] = p.storeSpecificId,
                        ["type"] = p.type.ToString(),
                    });
                }
            }
            m_Bridge.Call("RetrieveProducts", MiniJson.JsonEncode(list));
        }

        public override void Purchase(ProductDefinition product, string developerPayload)
        {
            if (m_Bridge == null || product == null)
            {
                m_Callback?.OnPurchaseFailed(new PurchaseFailureDescription(product?.storeSpecificId ?? string.Empty, PurchaseFailureReason.PurchasingUnavailable, "Android native billing bridge is not initialized."));
                return;
            }
            var obj = new Dictionary<string, object>
            {
                ["id"] = product.id,
                ["storeSpecificId"] = product.storeSpecificId,
                ["type"] = product.type.ToString(),
            };
            m_Bridge.Call("Purchase", MiniJson.JsonEncode(obj), developerPayload ?? string.Empty);
        }

        public override void FinishTransaction(ProductDefinition product, string transactionId)
        {
            if (m_Bridge == null)
                return;
            var obj = product != null
                ? new Dictionary<string, object> { ["id"] = product.id, ["storeSpecificId"] = product.storeSpecificId }
                : new Dictionary<string, object>();
            m_Bridge.Call("FinishTransaction", MiniJson.JsonEncode(obj), transactionId ?? string.Empty);
        }

        private sealed class NativeStoreCallbackProxy : AndroidJavaProxy
        {
            private readonly IStoreCallback m_Forward;

            public NativeStoreCallbackProxy(IStoreCallback forward)
                : base("com.unity.purchasing.common.IStoreCallback")
            {
                m_Forward = forward;
            }

            public void OnSetupFailed(string reason)
            {
                Enum.TryParse(reason, true, out InitializationFailureReason parsed);
                m_Forward?.OnSetupFailed(parsed, reason ?? string.Empty);
            }

            public void OnProductsRetrieved(string json)
            {
                var descs = new List<ProductDescription>();
                if (MiniJson.JsonDecode(json) is List<object> items)
                {
                    for (int i = 0; i < items.Count; i++)
                    {
                        if (items[i] is Dictionary<string, object> d)
                        {
                            string sku = d.GetString("storeSpecificId", string.Empty);
                            var meta = d.GetHash("metadata");
                            decimal price = NativeStoreJsonHelpers.ParseDecimal(meta, "localizedPrice");
                            var pm = new ProductMetadata(
                                meta != null ? meta.GetString("localizedPriceString", "$0.00") : "$0.00",
                                meta != null ? meta.GetString("localizedTitle", sku) : sku,
                                meta != null ? meta.GetString("localizedDescription", string.Empty) : string.Empty,
                                meta != null ? meta.GetString("isoCurrencyCode", "USD") : "USD",
                                price);
                            descs.Add(new ProductDescription(sku, pm, d.GetString("receipt", null), d.GetString("transactionId", null)));
                        }
                    }
                }
                m_Forward?.OnProductsRetrieved(descs);
            }

            public void OnPurchaseSucceeded(string storeSpecificId, string receipt, string transactionIdentifier)
            {
                m_Forward?.OnPurchaseSucceeded(storeSpecificId, receipt, transactionIdentifier);
            }

            public void OnPurchaseFailed(string json)
            {
                m_Forward?.OnPurchaseFailed(NativeStoreJsonHelpers.ParsePurchaseFailure(json, json));
            }
        }
    }

    internal static class NativeStoreJsonHelpers
    {
        public static decimal ParseDecimal(Dictionary<string, object> dict, string key)
        {
            if (dict == null || !dict.TryGetValue(key, out object val) || val == null)
                return 0m;
            if (val is decimal dec) return dec;
            if (val is double d) return (decimal)d;
            if (val is float f) return (decimal)f;
            if (val is long l) return l;
            if (val is int i) return i;
            if (val is string s && decimal.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out decimal parsed))
                return parsed;
            return 0m;
        }

        public static PurchaseFailureDescription ParsePurchaseFailure(string payload, string fallbackMessage)
        {
            string productId = payload ?? string.Empty;
            PurchaseFailureReason reason = PurchaseFailureReason.Unknown;
            string message = fallbackMessage ?? string.Empty;

            if (!string.IsNullOrEmpty(payload) && payload.TrimStart().StartsWith("{", StringComparison.Ordinal) &&
                MiniJson.JsonDecode(payload) is Dictionary<string, object> dict)
            {
                productId = dict.GetString("productId", string.Empty);
                if (string.IsNullOrEmpty(productId))
                    productId = dict.GetString("storeSpecificId", string.Empty);
                if (string.IsNullOrEmpty(productId))
                    productId = dict.GetString("id", string.Empty);

                string reasonStr = dict.GetString("reason", string.Empty);
                if (!string.IsNullOrEmpty(reasonStr) && Enum.TryParse(reasonStr, true, out PurchaseFailureReason parsedReason))
                    reason = parsedReason;

                string msg = dict.GetString("message", string.Empty);
                if (!string.IsNullOrEmpty(msg))
                    message = msg;
            }

            return new PurchaseFailureDescription(productId, reason, message);
        }
    }
}
