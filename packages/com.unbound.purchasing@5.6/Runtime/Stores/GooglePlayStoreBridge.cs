// Clean-room Unbound implementation of Android Google Play Billing v9, Apple StoreKit (iOS/macOS), and UIFakeStore bridges (MIT License)

using System;
using System.Collections.Generic;
using Purchasing.Utilities;
using UnityEngine;
using UnityEngine.Purchasing.Extension;
using UnityEngine.Purchasing.MiniJSON;
using UnityEngine.Purchasing.Models;

namespace UnityEngine.Purchasing
{
    internal static class PlatformStoreBootstrap
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void RegisterPlatformStores()
        {
            UnityIAPServices.RegisterPlatformStoreFactory(CreatePlatformStoreWrapper);
        }

        private static IStoreWrapper CreatePlatformStoreWrapper(string storeName)
        {
            if (string.Equals(storeName, "fake", StringComparison.Ordinal))
            {
                FakeStoreUIMode mode = ResolveFakeStoreUIMode();
                if (mode == FakeStoreUIMode.Default || Application.isBatchMode)
                {
                    var fake = new BuiltinFakeStore();
                    return new StoreWrapperImpl("fake", fake, () => fake.State);
                }
                var uiFake = new UIFakeStore(mode);
                return new StoreWrapperImpl("fake", uiFake, () => uiFake.State);
            }

#if UNITY_ANDROID && !UNITY_EDITOR
            if (string.Equals(storeName, GooglePlay.Name, StringComparison.Ordinal))
            {
                var gp = new GooglePlayNativeStore();
                return new StoreWrapperImpl(GooglePlay.Name, gp, () => gp.State);
            }
#elif (UNITY_IOS || UNITY_TVOS || UNITY_VISIONOS) && !UNITY_EDITOR
            if (string.Equals(storeName, AppleAppStore.Name, StringComparison.Ordinal))
            {
                var apple = new AppleNativeStore(AppleNativeBindingsRegistry.GetOrDefault());
                return new StoreWrapperImpl(AppleAppStore.Name, apple, () => apple.State);
            }
#elif UNITY_STANDALONE_OSX && !UNITY_EDITOR
            if (string.Equals(storeName, MacAppStore.Name, StringComparison.Ordinal))
            {
                var macStore = new MacAppStoreNativeStore();
                return new StoreWrapperImpl(MacAppStore.Name, macStore, () => macStore.State);
            }
#endif
            return null;
        }

        private static FakeStoreUIMode ResolveFakeStoreUIMode()
        {
#if IAP_FAKE_STORE_DEFAULT
            return FakeStoreUIMode.Default;
#elif IAP_FAKE_STORE_DEVELOPER_USER
            return FakeStoreUIMode.DeveloperUser;
#else
#pragma warning disable 0618
            var mod = StandardPurchasingModule.Instance();
            if (mod != null && mod.useFakeStoreUIMode != FakeStoreUIMode.Default)
                return mod.useFakeStoreUIMode;
#pragma warning restore 0618
            return FakeStoreUIMode.StandardUser;
#endif
        }
    }

#if UNITY_ANDROID && !UNITY_EDITOR
    internal readonly struct AndroidProductDetailRecord
    {
        public readonly string ProductId;
        public readonly AndroidJavaObject DetailsObject;
        public readonly string Title;
        public readonly string Description;
        public readonly string FormattedPrice;
        public readonly string CurrencyCode;
        public readonly decimal PriceDecimal;
        public readonly string SubscriptionPeriod;
        public readonly string FreeTrialPeriod;
        public readonly string IntroductoryPrice;
        public readonly string IntroductoryPricePeriod;
        public readonly int IntroductoryPriceCycles;

        public AndroidProductDetailRecord(
            string productId,
            AndroidJavaObject detailsObject,
            string title,
            string description,
            string formattedPrice,
            string currencyCode,
            decimal priceDecimal,
            string subscriptionPeriod,
            string freeTrialPeriod,
            string introductoryPrice,
            string introductoryPricePeriod,
            int introductoryPriceCycles)
        {
            ProductId = productId;
            DetailsObject = detailsObject;
            Title = title;
            Description = description;
            FormattedPrice = formattedPrice;
            CurrencyCode = currencyCode;
            PriceDecimal = priceDecimal;
            SubscriptionPeriod = subscriptionPeriod;
            FreeTrialPeriod = freeTrialPeriod;
            IntroductoryPrice = introductoryPrice;
            IntroductoryPricePeriod = introductoryPricePeriod;
            IntroductoryPriceCycles = introductoryPriceCycles;
        }
    }

    internal readonly struct AndroidPurchaseRecord
    {
        public readonly string OriginalJson;
        public readonly string Signature;
        public readonly string OrderId;
        public readonly string PurchaseToken;
        public readonly string StoreSku;
        public readonly int PurchaseState;
        public readonly bool Acknowledged;
        public readonly long PurchaseTimeMs;

        public AndroidPurchaseRecord(
            string originalJson,
            string signature,
            string orderId,
            string purchaseToken,
            string storeSku,
            int purchaseState,
            bool acknowledged,
            long purchaseTimeMs)
        {
            OriginalJson = originalJson;
            Signature = signature;
            OrderId = orderId;
            PurchaseToken = purchaseToken;
            StoreSku = storeSku;
            PurchaseState = purchaseState;
            Acknowledged = acknowledged;
            PurchaseTimeMs = purchaseTimeMs;
        }
    }

    internal sealed class GooglePlayNativeStore : Store, IGoogleAccountIdentifiersSink
    {
        private AndroidJavaObject m_BillingClient;
        private readonly Dictionary<string, AndroidJavaObject> m_ProductDetailsByStoreId = new Dictionary<string, AndroidJavaObject>(StringComparer.Ordinal);
        private readonly Dictionary<string, ProductDefinition> m_DefsByStoreId = new Dictionary<string, ProductDefinition>(StringComparer.Ordinal);
        private readonly HashSet<string> m_OwnedProductIds = new HashSet<string>(StringComparer.Ordinal);
        private string m_ObfuscatedAccountId;
        private string m_ObfuscatedProfileId;

        public ConnectionState State { get; private set; } = ConnectionState.Disconnected;

        public void SetObfuscatedAccountId(string accountId) => m_ObfuscatedAccountId = accountId;
        public void SetObfuscatedProfileId(string profileId) => m_ObfuscatedProfileId = profileId;

        public void EndConnection()
        {
            foreach (var details in m_ProductDetailsByStoreId.Values)
                details?.Dispose();
            m_ProductDetailsByStoreId.Clear();

            DisposeBillingClient();
            State = ConnectionState.Disconnected;
        }

        private void DisposeBillingClient()
        {
            if (m_BillingClient != null)
            {
                try { m_BillingClient.Call("endConnection"); } catch { }
                m_BillingClient.Dispose();
                m_BillingClient = null;
            }
        }

        public override void Connect()
        {
            DisposeBillingClient();
            try
            {
                using (var unityPlayer = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                using (var activity = unityPlayer.GetStatic<AndroidJavaObject>("currentActivity"))
                using (var billingClass = new AndroidJavaClass("com.android.billingclient.api.BillingClient"))
                using (var builder = billingClass.CallStatic<AndroidJavaObject>("newBuilder", activity))
                using (var pendingClass = new AndroidJavaClass("com.android.billingclient.api.PendingPurchasesParams"))
                using (var pendingBuilder = pendingClass.CallStatic<AndroidJavaObject>("newBuilder"))
                using (var pendingEnabled = pendingBuilder.Call<AndroidJavaObject>("enableOneTimeProducts"))
                using (var pendingParams = pendingEnabled.Call<AndroidJavaObject>("build"))
                {
                    State = ConnectionState.Connecting;
                    builder.Call<AndroidJavaObject>("setListener", new PurchasesUpdatedProxy(this));
                    builder.Call<AndroidJavaObject>("enablePendingPurchases", pendingParams);
                    m_BillingClient = builder.Call<AndroidJavaObject>("build");
                    m_BillingClient.Call("startConnection", new StateListenerProxy(this));
                    return;
                }
            }
            catch (Exception ex)
            {
                State = ConnectionState.Disconnected;
                ConnectCallback?.OnStoreConnectionFailed(new StoreConnectionFailureDescription(ex.Message, false));
            }
        }

        public override void FetchProducts(IReadOnlyCollection<ProductDefinition> products)
        {
            if (m_BillingClient == null || State != ConnectionState.Connected)
            {
                ProductsCallback?.OnProductsFetchFailed(new ProductFetchFailureDescription(
                    ProductFetchFailureReason.ProviderUnavailable,
                    "Google Play Billing client is not connected.",
                    true));
                return;
            }

            if (products == null || products.Count == 0)
            {
                ProductsCallback?.OnProductsFetched(Array.Empty<ProductDescription>());
                return;
            }

            var inAppIds = new List<ProductDefinition>();
            var subIds = new List<ProductDefinition>();
            foreach (var def in products)
            {
                if (def == null || string.IsNullOrEmpty(def.storeSpecificId)) continue;
                m_DefsByStoreId[def.storeSpecificId] = def;
                if (def.type == ProductType.Subscription) subIds.Add(def);
                else inAppIds.Add(def);
            }

            int pendingBatches = (inAppIds.Count > 0 ? 1 : 0) + (subIds.Count > 0 ? 1 : 0);
            if (pendingBatches == 0)
            {
                ProductsCallback?.OnProductsFetched(Array.Empty<ProductDescription>());
                return;
            }

            var aggregated = new List<ProductDescription>();
            bool failed = false;
            string failMsg = null;

            // Always invoked on the Unity main thread via MonoBehaviourUtil.RunOnMainThread.
            void OnBatchDone(bool ok, List<AndroidProductDetailRecord> records, string err)
            {
                if (!ok)
                {
                    failed = true;
                    failMsg = err;
                }
                else if (records != null)
                {
                    for (int i = 0; i < records.Count; i++)
                    {
                        var rec = records[i];
                        if (m_ProductDetailsByStoreId.TryGetValue(rec.ProductId, out var prev) && prev != null)
                            prev.Dispose();
                        m_ProductDetailsByStoreId[rec.ProductId] = rec.DetailsObject;

                        ProductType ptype = m_DefsByStoreId.TryGetValue(rec.ProductId, out var def) ? def.type : ProductType.Consumable;
                        var meta = new GoogleProductMetadata(
                            rec.FormattedPrice,
                            rec.Title,
                            rec.Description,
                            rec.CurrencyCode,
                            rec.PriceDecimal,
                            null,
                            rec.SubscriptionPeriod,
                            rec.FreeTrialPeriod,
                            rec.IntroductoryPrice,
                            rec.IntroductoryPricePeriod,
                            rec.IntroductoryPriceCycles);
                        aggregated.Add(new ProductDescription(rec.ProductId, meta, null, null, ptype));
                    }
                }

                pendingBatches--;
                if (pendingBatches <= 0)
                {
                    if (failed && aggregated.Count == 0)
                        ProductsCallback?.OnProductsFetchFailed(new ProductFetchFailureDescription(ProductFetchFailureReason.ProductsUnavailable, failMsg ?? "QueryProductDetails failed.", true));
                    else
                        ProductsCallback?.OnProductsFetched(aggregated);
                }
            }

            if (inAppIds.Count > 0) QueryProductBatch(inAppIds, "inapp", OnBatchDone);
            if (subIds.Count > 0) QueryProductBatch(subIds, "subs", OnBatchDone);
        }

        private void QueryProductBatch(List<ProductDefinition> defs, string productType, Action<bool, List<AndroidProductDetailRecord>, string> onDone)
        {
            try
            {
                using (var listObj = new AndroidJavaObject("java.util.ArrayList"))
                using (var prodClass = new AndroidJavaClass("com.android.billingclient.api.QueryProductDetailsParams$Product"))
                using (var paramsClass = new AndroidJavaClass("com.android.billingclient.api.QueryProductDetailsParams"))
                using (var paramsBuilder = paramsClass.CallStatic<AndroidJavaObject>("newBuilder"))
                {
                    for (int i = 0; i < defs.Count; i++)
                    {
                        using (var pb = prodClass.CallStatic<AndroidJavaObject>("newBuilder"))
                        using (var pb1 = pb.Call<AndroidJavaObject>("setProductId", defs[i].storeSpecificId))
                        using (var pb2 = pb1.Call<AndroidJavaObject>("setProductType", productType))
                        using (var prodItem = pb2.Call<AndroidJavaObject>("build"))
                        {
                            listObj.Call<bool>("add", prodItem);
                        }
                    }

                    using (var withList = paramsBuilder.Call<AndroidJavaObject>("setProductList", listObj))
                    using (var queryParams = withList.Call<AndroidJavaObject>("build"))
                    {
                        m_BillingClient.Call("queryProductDetailsAsync", queryParams, new ProductDetailsResponseProxy(onDone));
                    }
                }
            }
            catch (Exception ex)
            {
                onDone(false, null, ex.Message);
            }
        }

        public override void Purchase(ICart cart)
        {
            if (m_BillingClient == null || State != ConnectionState.Connected)
            {
                PurchaseCallback?.OnPurchaseFailed(new FailedOrder(cart, PurchaseFailureReason.StoreNotConnected, "Google Play Billing client is not connected."));
                return;
            }

            var items = cart?.Items();
            Product product = items != null && items.Count > 0 ? items[0]?.Product : null;
            string storeId = product?.definition?.storeSpecificId;
            if (string.IsNullOrEmpty(storeId) || !m_ProductDetailsByStoreId.TryGetValue(storeId, out AndroidJavaObject details) || details == null)
            {
                PurchaseCallback?.OnPurchaseFailed(new FailedOrder(cart, PurchaseFailureReason.ProductUnavailable, $"Product '{storeId}' details not fetched."));
                return;
            }

            try
            {
                using (var unityPlayer = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                using (var activity = unityPlayer.GetStatic<AndroidJavaObject>("currentActivity"))
                using (var pdpClass = new AndroidJavaClass("com.android.billingclient.api.BillingFlowParams$ProductDetailsParams"))
                using (var pdpBuilder = pdpClass.CallStatic<AndroidJavaObject>("newBuilder"))
                using (var pdpWithDetails = pdpBuilder.Call<AndroidJavaObject>("setProductDetails", details))
                {
                    if (product.definition.type == ProductType.Subscription)
                    {
                        using (var offers = details.Call<AndroidJavaObject>("getSubscriptionOfferDetails"))
                        {
                            if (offers != null && offers.Call<int>("size") > 0)
                            {
                                using (var firstOffer = offers.Call<AndroidJavaObject>("get", 0))
                                {
                                    string offerToken = firstOffer.Call<string>("getOfferToken");
                                    if (!string.IsNullOrEmpty(offerToken))
                                        pdpWithDetails.Call<AndroidJavaObject>("setOfferToken", offerToken);
                                }
                            }
                        }
                    }

                    using (var pdp = pdpWithDetails.Call<AndroidJavaObject>("build"))
                    using (var pdpList = new AndroidJavaObject("java.util.ArrayList"))
                    using (var flowClass = new AndroidJavaClass("com.android.billingclient.api.BillingFlowParams"))
                    using (var flowBuilder = flowClass.CallStatic<AndroidJavaObject>("newBuilder"))
                    {
                        pdpList.Call<bool>("add", pdp);
                        flowBuilder.Call<AndroidJavaObject>("setProductDetailsParamsList", pdpList);
                        if (!string.IsNullOrEmpty(m_ObfuscatedAccountId))
                            flowBuilder.Call<AndroidJavaObject>("setObfuscatedAccountId", m_ObfuscatedAccountId);
                        if (!string.IsNullOrEmpty(m_ObfuscatedProfileId))
                            flowBuilder.Call<AndroidJavaObject>("setObfuscatedProfileId", m_ObfuscatedProfileId);

                        using (var flowParams = flowBuilder.Call<AndroidJavaObject>("build"))
                        using (var result = m_BillingClient.Call<AndroidJavaObject>("launchBillingFlow", activity, flowParams))
                        {
                            int code = result != null ? result.Call<int>("getResponseCode") : (int)GoogleBillingResponseCode.FatalError;
                            if (code != (int)GoogleBillingResponseCode.Ok)
                            {
                                PurchaseCallback?.OnPurchaseFailed(new FailedOrder(cart, MapBillingError(code), $"launchBillingFlow returned {code}"));
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                PurchaseCallback?.OnPurchaseFailed(new FailedOrder(cart, PurchaseFailureReason.PurchasingUnavailable, ex.Message));
            }
        }

        public override void FinishTransaction(PendingOrder pendingOrder)
        {
            if (m_BillingClient == null || State != ConnectionState.Connected)
            {
                ConfirmCallback?.OnConfirmOrderFailed(new FailedOrder(pendingOrder, PurchaseFailureReason.StoreNotConnected, "Google Play Billing client is not connected."));
                return;
            }

            string txId = pendingOrder?.Info?.TransactionID ?? string.Empty;
            string token = pendingOrder?.Info?.Google?.PurchaseToken;
            if (string.IsNullOrEmpty(token))
            {
                ConfirmCallback?.OnConfirmOrderFailed(new FailedOrder(pendingOrder, PurchaseFailureReason.PurchaseMissing, "Missing Google Play purchase token."));
                return;
            }

            var items = pendingOrder?.CartOrdered?.Items();
            bool isConsumable = items != null && items.Count > 0 && items[0]?.Product?.definition?.type == ProductType.Consumable;

            try
            {
                if (isConsumable)
                {
                    using (var consumeClass = new AndroidJavaClass("com.android.billingclient.api.ConsumeParams"))
                    using (var cb = consumeClass.CallStatic<AndroidJavaObject>("newBuilder"))
                    using (var cb1 = cb.Call<AndroidJavaObject>("setPurchaseToken", token))
                    using (var consumeParams = cb1.Call<AndroidJavaObject>("build"))
                    {
                        m_BillingClient.Call("consumeAsync", consumeParams, new ConsumeResponseProxy(this, pendingOrder, txId));
                    }
                }
                else
                {
                    using (var ackClass = new AndroidJavaClass("com.android.billingclient.api.AcknowledgePurchaseParams"))
                    using (var ab = ackClass.CallStatic<AndroidJavaObject>("newBuilder"))
                    using (var ab1 = ab.Call<AndroidJavaObject>("setPurchaseToken", token))
                    using (var ackParams = ab1.Call<AndroidJavaObject>("build"))
                    {
                        m_BillingClient.Call("acknowledgePurchase", ackParams, new AcknowledgeResponseProxy(this, pendingOrder, txId));
                    }
                }
            }
            catch (Exception ex)
            {
                ConfirmCallback?.OnConfirmOrderFailed(new FailedOrder(pendingOrder, PurchaseFailureReason.Unknown, ex.Message));
            }
        }

        public override void FetchPurchases()
        {
            if (m_BillingClient == null || State != ConnectionState.Connected)
            {
                PurchaseFetchCallback?.OnPurchasesRetrievalFailed(new PurchasesFetchFailureDescription(
                    PurchasesFetchFailureReason.StoreNotConnected,
                    "Google Play Billing client is not connected."));
                return;
            }

            int pending = 2;
            var allOrders = new List<Order>();
            bool failed = false;
            string failMsg = null;

            // Always invoked on the Unity main thread via MonoBehaviourUtil.RunOnMainThread.
            void OnBatch(bool ok, List<AndroidPurchaseRecord> records, string err)
            {
                if (!ok) { failed = true; failMsg = err; }
                else if (records != null)
                {
                    for (int i = 0; i < records.Count; i++)
                    {
                        var ord = BuildOrderOnMainThread(records[i]);
                        if (ord != null) allOrders.Add(ord);
                    }
                }

                pending--;
                if (pending <= 0)
                {
                    if (failed && allOrders.Count == 0)
                        PurchaseFetchCallback?.OnPurchasesRetrievalFailed(new PurchasesFetchFailureDescription(PurchasesFetchFailureReason.Unknown, failMsg ?? "queryPurchasesAsync failed."));
                    else
                        PurchaseFetchCallback?.OnAllPurchasesRetrieved(allOrders);
                }
            }

            QueryPurchasesByType("inapp", OnBatch);
            QueryPurchasesByType("subs", OnBatch);
        }

        private void QueryPurchasesByType(string productType, Action<bool, List<AndroidPurchaseRecord>, string> onDone)
        {
            try
            {
                using (var qpClass = new AndroidJavaClass("com.android.billingclient.api.QueryPurchasesParams"))
                using (var b = qpClass.CallStatic<AndroidJavaObject>("newBuilder"))
                using (var b1 = b.Call<AndroidJavaObject>("setProductType", productType))
                using (var qp = b1.Call<AndroidJavaObject>("build"))
                {
                    m_BillingClient.Call("queryPurchasesAsync", qp, new PurchasesResponseProxy(onDone));
                }
            }
            catch (Exception ex)
            {
                onDone(false, null, ex.Message);
            }
        }

        public override void CheckEntitlement(ProductDefinition product)
        {
            if (product == null || string.IsNullOrEmpty(product.id))
            {
                EntitlementCallback?.OnCheckEntitlement(product, EntitlementStatus.Unknown, "Product is null.");
                return;
            }
            bool owned = m_OwnedProductIds.Contains(product.id) || m_OwnedProductIds.Contains(product.storeSpecificId);
            EntitlementCallback?.OnCheckEntitlement(product, owned ? EntitlementStatus.FullyEntitled : EntitlementStatus.NotEntitled, null);
        }

        // Pure JNI extraction helper safe to run on Binder/JNI callback thread (touches no Unity APIs or shared dicts).
        private static AndroidPurchaseRecord ExtractPurchaseRecordOnJniThread(AndroidJavaObject purchaseObj)
        {
            string origJson = purchaseObj.Call<string>("getOriginalJson") ?? "{}";
            string signature = purchaseObj.Call<string>("getSignature") ?? string.Empty;
            string orderId = purchaseObj.Call<string>("getOrderId") ?? string.Empty;
            string token = purchaseObj.Call<string>("getPurchaseToken") ?? string.Empty;
            int purchaseState = purchaseObj.Call<int>("getPurchaseState");
            bool acknowledged = purchaseObj.Call<bool>("isAcknowledged");
            long purchaseTimeMs = purchaseObj.Call<long>("getPurchaseTime");

            string storeSku = string.Empty;
            using (var productsList = purchaseObj.Call<AndroidJavaObject>("getProducts"))
            {
                if (productsList != null && productsList.Call<int>("size") > 0)
                    storeSku = productsList.Call<string>("get", 0) ?? string.Empty;
            }

            return new AndroidPurchaseRecord(origJson, signature, orderId, token, storeSku, purchaseState, acknowledged, purchaseTimeMs);
        }

        // Runs strictly on the Unity main thread.
        internal Order BuildOrderOnMainThread(AndroidPurchaseRecord rec)
        {
            Product prod = ReadOnlyProductCache?.FindByStoreSpecificId(rec.StoreSku) ?? ReadOnlyProductCache?.FindOrDefault(rec.StoreSku);
            if (prod == null)
            {
                m_DefsByStoreId.TryGetValue(rec.StoreSku, out ProductDefinition def);
                def = def ?? new ProductDefinition(rec.StoreSku, rec.StoreSku, ProductType.Consumable);
                prod = new Product(def, new ProductMetadata(), null, GooglePlay.Name);
            }

            string payloadJson = MiniJson.JsonEncode(new Dictionary<string, object>
            {
                { "json", rec.OriginalJson },
                { "signature", rec.Signature }
            });
            string txId = string.IsNullOrEmpty(rec.OrderId) ? rec.PurchaseToken : rec.OrderId;
            string unifiedReceipt = JsonUtility.ToJson(new UnifiedReceipt
            {
                Store = GooglePlay.Name,
                TransactionID = txId,
                Payload = payloadJson,
            });

            prod.transactionID = txId;
            prod.receipt = unifiedReceipt;

            var googleInfo = new GoogleOrderInfoImpl
            {
                OrderId = rec.OrderId,
                PurchaseToken = rec.PurchaseToken,
                ObfuscatedAccountId = m_ObfuscatedAccountId,
                ObfuscatedProfileId = m_ObfuscatedProfileId,
            };
            var orderInfo = new OrderInfoImpl
            {
                TransactionID = txId,
                Receipt = unifiedReceipt,
                PurchaseDate = new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc).AddMilliseconds(rec.PurchaseTimeMs),
                Google = googleInfo,
                PurchasedProductInfo = new List<IPurchasedProductInfo>
                {
                    new PurchasedProductInfoImpl(prod.definition?.id ?? rec.StoreSku)
                }
            };

            var cart = new Cart(new CartItem(prod, 1));
            if (rec.PurchaseState == 2)
                return new DeferredOrder(cart, orderInfo) { StoreName = GooglePlay.Name };

            if (prod.definition != null && prod.definition.type != ProductType.Consumable)
                m_OwnedProductIds.Add(prod.definition.id);

            if (rec.Acknowledged)
                return new ConfirmedOrder(cart, orderInfo) { StoreName = GooglePlay.Name };
            return new PendingOrder(cart, orderInfo) { StoreName = GooglePlay.Name };
        }

        private static PurchaseFailureReason MapBillingError(int code)
        {
            switch ((GoogleBillingResponseCode)code)
            {
                case GoogleBillingResponseCode.UserCanceled: return PurchaseFailureReason.UserCancelled;
                case GoogleBillingResponseCode.ItemUnavailable: return PurchaseFailureReason.ProductUnavailable;
                case GoogleBillingResponseCode.ItemAlreadyOwned: return PurchaseFailureReason.DuplicateTransaction;
                case GoogleBillingResponseCode.BillingUnavailable:
                case GoogleBillingResponseCode.ServiceUnavailable: return PurchaseFailureReason.PurchasingUnavailable;
                case GoogleBillingResponseCode.ServiceDisconnected: return PurchaseFailureReason.StoreNotConnected;
                default: return PurchaseFailureReason.Unknown;
            }
        }

        private sealed class StateListenerProxy : AndroidJavaProxy
        {
            private readonly GooglePlayNativeStore m_Store;
            public StateListenerProxy(GooglePlayNativeStore store)
                : base("com.android.billingclient.api.BillingClientStateListener")
            {
                m_Store = store;
            }

            public void onBillingSetupFinished(AndroidJavaObject billingResult)
            {
                int code = billingResult != null ? billingResult.Call<int>("getResponseCode") : (int)GoogleBillingResponseCode.FatalError;
                MonoBehaviourUtil.RunOnMainThread(() =>
                {
                    if (code == (int)GoogleBillingResponseCode.Ok)
                    {
                        m_Store.State = ConnectionState.Connected;
                        m_Store.ConnectCallback?.OnStoreConnectionSucceeded();
                    }
                    else
                    {
                        m_Store.State = ConnectionState.Disconnected;
                        m_Store.ConnectCallback?.OnStoreConnectionFailed(new StoreConnectionFailureDescription($"Billing setup failed: {code}", true));
                    }
                });
            }

            public void onBillingServiceDisconnected()
            {
                MonoBehaviourUtil.RunOnMainThread(() =>
                {
                    m_Store.State = ConnectionState.Disconnected;
                    m_Store.ConnectCallback?.OnStoreConnectionFailed(new StoreConnectionFailureDescription("Google Play Billing service disconnected.", true));
                });
            }
        }

        private sealed class ProductDetailsResponseProxy : AndroidJavaProxy
        {
            private readonly Action<bool, List<AndroidProductDetailRecord>, string> m_OnDone;

            public ProductDetailsResponseProxy(Action<bool, List<AndroidProductDetailRecord>, string> onDone)
                : base("com.android.billingclient.api.ProductDetailsResponseListener")
            {
                m_OnDone = onDone;
            }

            public void onProductDetailsResponse(AndroidJavaObject billingResult, AndroidJavaObject queryResultOrList)
            {
                int code = billingResult != null ? billingResult.Call<int>("getResponseCode") : (int)GoogleBillingResponseCode.FatalError;
                if (code != (int)GoogleBillingResponseCode.Ok)
                {
                    MonoBehaviourUtil.RunOnMainThread(() => m_OnDone(false, null, $"queryProductDetailsAsync failed: {code}"));
                    return;
                }

                var parsed = new List<AndroidProductDetailRecord>();
                AndroidJavaObject ownedInnerList = null;
                try
                {
                    AndroidJavaObject list = queryResultOrList;
                    try
                    {
                        ownedInnerList = queryResultOrList?.Call<AndroidJavaObject>("getProductDetailsList");
                        if (ownedInnerList != null) list = ownedInnerList;
                    }
                    catch { }

                    int count = list != null ? list.Call<int>("size") : 0;
                    for (int i = 0; i < count; i++)
                    {
                        AndroidJavaObject details = list.Call<AndroidJavaObject>("get", i);
                        if (details == null) continue;

                        string pid = details.Call<string>("getProductId") ?? string.Empty;
                        string title = details.Call<string>("getTitle") ?? pid;
                        string desc = details.Call<string>("getDescription") ?? string.Empty;
                        string formattedPrice = "$0.00";
                        string currency = "USD";
                        decimal priceDec = 0m;
                        string subPeriod = null;
                        string freeTrialPeriod = null;
                        string introPrice = null;
                        string introPeriod = null;
                        int introCycles = 0;

                        using (var oneTime = details.Call<AndroidJavaObject>("getOneTimePurchaseOfferDetails"))
                        {
                            if (oneTime != null)
                            {
                                formattedPrice = oneTime.Call<string>("getFormattedPrice") ?? formattedPrice;
                                currency = oneTime.Call<string>("getPriceCurrencyCode") ?? currency;
                                priceDec = oneTime.Call<long>("getPriceAmountMicros") / 1000000m;
                            }
                            else
                            {
                                // Billing Library v5-v9 subscriptions use getSubscriptionOfferDetails() -> getPricingPhases().getPricingPhaseList()
                                using (var subOffers = details.Call<AndroidJavaObject>("getSubscriptionOfferDetails"))
                                {
                                    if (subOffers != null && subOffers.Call<int>("size") > 0)
                                    {
                                        using (var firstOffer = subOffers.Call<AndroidJavaObject>("get", 0))
                                        using (var pricingPhasesObj = firstOffer?.Call<AndroidJavaObject>("getPricingPhases"))
                                        using (var phaseList = pricingPhasesObj?.Call<AndroidJavaObject>("getPricingPhaseList"))
                                        {
                                            int phaseCount = phaseList != null ? phaseList.Call<int>("size") : 0;
                                            for (int p = 0; p < phaseCount; p++)
                                            {
                                                using (var phase = phaseList.Call<AndroidJavaObject>("get", p))
                                                {
                                                    if (phase == null) continue;
                                                    long micros = phase.Call<long>("getPriceAmountMicros");
                                                    string phasePrice = phase.Call<string>("getFormattedPrice") ?? "$0.00";
                                                    string phaseCurrency = phase.Call<string>("getPriceCurrencyCode") ?? "USD";
                                                    string billingPeriod = phase.Call<string>("getBillingPeriod");
                                                    int billingCycleCount = phase.Call<int>("getBillingCycleCount");

                                                    if (micros == 0 && string.IsNullOrEmpty(freeTrialPeriod))
                                                    {
                                                        freeTrialPeriod = billingPeriod;
                                                    }
                                                    else if (p < phaseCount - 1 && micros > 0 && string.IsNullOrEmpty(introPrice))
                                                    {
                                                        introPrice = phasePrice;
                                                        introPeriod = billingPeriod;
                                                        introCycles = billingCycleCount;
                                                    }
                                                    else
                                                    {
                                                        formattedPrice = phasePrice;
                                                        currency = phaseCurrency;
                                                        priceDec = micros / 1000000m;
                                                        subPeriod = billingPeriod;
                                                    }
                                                }
                                            }
                                        }
                                    }
                                }
                            }
                        }

                        parsed.Add(new AndroidProductDetailRecord(
                            pid,
                            details,
                            title,
                            desc,
                            formattedPrice,
                            currency,
                            priceDec,
                            subPeriod,
                            freeTrialPeriod,
                            introPrice,
                            introPeriod,
                            introCycles));
                    }
                }
                catch (Exception ex)
                {
                    for (int i = 0; i < parsed.Count; i++) parsed[i].DetailsObject?.Dispose();
                    MonoBehaviourUtil.RunOnMainThread(() => m_OnDone(false, null, ex.Message));
                    return;
                }
                finally
                {
                    ownedInnerList?.Dispose();
                }

                MonoBehaviourUtil.RunOnMainThread(() => m_OnDone(true, parsed, null));
            }
        }

        private sealed class PurchasesUpdatedProxy : AndroidJavaProxy
        {
            private readonly GooglePlayNativeStore m_Store;
            public PurchasesUpdatedProxy(GooglePlayNativeStore store)
                : base("com.android.billingclient.api.PurchasesUpdatedListener")
            {
                m_Store = store;
            }

            public void onPurchasesUpdated(AndroidJavaObject billingResult, AndroidJavaObject purchases)
            {
                int code = billingResult != null ? billingResult.Call<int>("getResponseCode") : (int)GoogleBillingResponseCode.FatalError;
                if (code != (int)GoogleBillingResponseCode.Ok)
                {
                    var reason = MapBillingError(code);
                    MonoBehaviourUtil.RunOnMainThread(() =>
                        m_Store.PurchaseCallback?.OnPurchaseFailed(new FailedOrder((ICart)null, reason, $"Google Play response: {code}")));
                    return;
                }

                var records = new List<AndroidPurchaseRecord>();
                if (purchases != null)
                {
                    int count = purchases.Call<int>("size");
                    for (int i = 0; i < count; i++)
                    {
                        using (var p = purchases.Call<AndroidJavaObject>("get", i))
                        {
                            if (p != null)
                                records.Add(ExtractPurchaseRecordOnJniThread(p));
                        }
                    }
                }

                MonoBehaviourUtil.RunOnMainThread(() =>
                {
                    for (int i = 0; i < records.Count; i++)
                    {
                        var ord = m_Store.BuildOrderOnMainThread(records[i]);
                        if (ord is DeferredOrder d)
                            m_Store.PurchaseCallback?.OnPurchaseDeferred(d);
                        else if (ord is PendingOrder p)
                            m_Store.PurchaseCallback?.OnPurchaseSucceeded(p);
                        else if (ord is ConfirmedOrder c)
                            m_Store.PurchaseCallback?.OnPurchaseSucceeded(new PendingOrder(c.CartOrdered, c.Info) { StoreName = c.StoreName });
                    }
                });
            }
        }

        private sealed class PurchasesResponseProxy : AndroidJavaProxy
        {
            private readonly Action<bool, List<AndroidPurchaseRecord>, string> m_OnDone;

            public PurchasesResponseProxy(Action<bool, List<AndroidPurchaseRecord>, string> onDone)
                : base("com.android.billingclient.api.PurchasesResponseListener")
            {
                m_OnDone = onDone;
            }

            public void onQueryPurchasesResponse(AndroidJavaObject billingResult, AndroidJavaObject purchases)
            {
                int code = billingResult != null ? billingResult.Call<int>("getResponseCode") : (int)GoogleBillingResponseCode.FatalError;
                if (code != (int)GoogleBillingResponseCode.Ok)
                {
                    MonoBehaviourUtil.RunOnMainThread(() => m_OnDone(false, null, $"queryPurchasesAsync failed: {code}"));
                    return;
                }

                var records = new List<AndroidPurchaseRecord>();
                if (purchases != null)
                {
                    int count = purchases.Call<int>("size");
                    for (int i = 0; i < count; i++)
                    {
                        using (var p = purchases.Call<AndroidJavaObject>("get", i))
                        {
                            if (p != null)
                                records.Add(ExtractPurchaseRecordOnJniThread(p));
                        }
                    }
                }

                MonoBehaviourUtil.RunOnMainThread(() => m_OnDone(true, records, null));
            }
        }

        private sealed class ConsumeResponseProxy : AndroidJavaProxy
        {
            private readonly GooglePlayNativeStore m_Store;
            private readonly PendingOrder m_PendingOrder;
            private readonly string m_TxId;

            public ConsumeResponseProxy(GooglePlayNativeStore store, PendingOrder order, string txId)
                : base("com.android.billingclient.api.ConsumeResponseListener")
            {
                m_Store = store;
                m_PendingOrder = order;
                m_TxId = txId;
            }

            public void onConsumeResponse(AndroidJavaObject billingResult, string purchaseToken)
            {
                int code = billingResult != null ? billingResult.Call<int>("getResponseCode") : (int)GoogleBillingResponseCode.FatalError;
                MonoBehaviourUtil.RunOnMainThread(() =>
                {
                    if (code == (int)GoogleBillingResponseCode.Ok)
                        m_Store.ConfirmCallback?.OnConfirmOrderSucceeded(m_TxId);
                    else
                        m_Store.ConfirmCallback?.OnConfirmOrderFailed(new FailedOrder(m_PendingOrder, MapBillingError(code), $"consumeAsync failed: {code}"));
                });
            }
        }

        private sealed class AcknowledgeResponseProxy : AndroidJavaProxy
        {
            private readonly GooglePlayNativeStore m_Store;
            private readonly PendingOrder m_PendingOrder;
            private readonly string m_TxId;

            public AcknowledgeResponseProxy(GooglePlayNativeStore store, PendingOrder order, string txId)
                : base("com.android.billingclient.api.AcknowledgePurchaseResponseListener")
            {
                m_Store = store;
                m_PendingOrder = order;
                m_TxId = txId;
            }

            public void onAcknowledgePurchaseResponse(AndroidJavaObject billingResult)
            {
                int code = billingResult != null ? billingResult.Call<int>("getResponseCode") : (int)GoogleBillingResponseCode.FatalError;
                MonoBehaviourUtil.RunOnMainThread(() =>
                {
                    if (code == (int)GoogleBillingResponseCode.Ok)
                        m_Store.ConfirmCallback?.OnConfirmOrderSucceeded(m_TxId);
                    else
                        m_Store.ConfirmCallback?.OnConfirmOrderFailed(new FailedOrder(m_PendingOrder, MapBillingError(code), $"acknowledgePurchase failed: {code}"));
                });
            }
        }
    }
#endif

#if (UNITY_IOS || UNITY_TVOS || UNITY_VISIONOS) && !UNITY_EDITOR
    internal sealed class AppleNativeStore : Store, IAppleStoreBridgeSink
    {
        private readonly IAppleNativeStoreBindings m_Bindings;
        private Guid m_AppAccountToken;
        public ConnectionState State { get; private set; } = ConnectionState.Disconnected;

        public AppleNativeStore(IAppleNativeStoreBindings bindings)
        {
            m_Bindings = bindings;
        }

        public bool CanMakePayments => m_Bindings != null && m_Bindings.IsNativePluginAvailable && m_Bindings.canMakePayments;
        public string AppReceipt => m_Bindings != null && m_Bindings.IsNativePluginAvailable ? m_Bindings.appReceipt : string.Empty;
        public bool SimulateAskToBuy
        {
            get => m_Bindings != null && m_Bindings.simulateAskToBuy;
            set { if (m_Bindings != null) m_Bindings.simulateAskToBuy = value; }
        }

        public void SetAppAccountToken(Guid appAccountToken) => m_AppAccountToken = appAccountToken;

        public void RefreshAppReceipt(Action<string> successCallback, Action<string> errorCallback)
        {
            if (m_Bindings == null || !m_Bindings.IsNativePluginAvailable)
            {
                errorCallback?.Invoke("Apple StoreKit native plugin is unavailable.");
                return;
            }
            m_Bindings.RefreshAppReceipt();
            successCallback?.Invoke(m_Bindings.appReceipt);
        }

        public void PresentCodeRedemptionSheet()
        {
            if (m_Bindings != null && m_Bindings.IsNativePluginAvailable)
                m_Bindings.PresentCodeRedemptionSheet();
        }

        public override void Connect()
        {
            if (m_Bindings == null || !m_Bindings.IsNativePluginAvailable)
            {
                State = ConnectionState.Unavailable;
                ConnectCallback?.OnStoreConnectionFailed(new StoreConnectionFailureDescription("Apple StoreKit native bridge is not loaded.", false));
                return;
            }
            m_Bindings.Connect();
            State = ConnectionState.Connected;
            ConnectCallback?.OnStoreConnectionSucceeded();
        }

        public override void FetchProducts(IReadOnlyCollection<ProductDefinition> products)
        {
            if (m_Bindings == null || !m_Bindings.IsNativePluginAvailable || State != ConnectionState.Connected)
            {
                ProductsCallback?.OnProductsFetchFailed(new ProductFetchFailureDescription(ProductFetchFailureReason.ProviderUnavailable, "Apple StoreKit is not connected.", false));
                return;
            }

            var list = new List<object>();
            if (products != null)
            {
                foreach (var def in products)
                {
                    if (def == null) continue;
                    list.Add(new Dictionary<string, object>
                    {
                        { "id", def.id },
                        { "storeSpecificId", def.storeSpecificId },
                        { "type", def.type.ToString() }
                    });
                }
            }
            m_Bindings.FetchProducts(MiniJson.JsonEncode(list));
        }

        public override void Purchase(ICart cart)
        {
            if (m_Bindings == null || !m_Bindings.IsNativePluginAvailable || State != ConnectionState.Connected)
            {
                PurchaseCallback?.OnPurchaseFailed(new FailedOrder(cart, PurchaseFailureReason.PurchasingUnavailable, "Apple StoreKit is unavailable."));
                return;
            }

            var items = cart?.Items();
            Product product = items != null && items.Count > 0 ? items[0]?.Product : null;
            string productJson = MiniJson.JsonEncode(new Dictionary<string, object>
            {
                { "id", product?.definition?.id ?? string.Empty },
                { "storeSpecificId", product?.definition?.storeSpecificId ?? string.Empty }
            });
            string optionsJson = MiniJson.JsonEncode(new Dictionary<string, object>
            {
                { "appAccountToken", m_AppAccountToken != Guid.Empty ? m_AppAccountToken.ToString() : string.Empty }
            });
            m_Bindings.Purchase(productJson, optionsJson);
        }

        public override void FinishTransaction(PendingOrder pendingOrder)
        {
            if (m_Bindings == null || !m_Bindings.IsNativePluginAvailable || State != ConnectionState.Connected)
            {
                ConfirmCallback?.OnConfirmOrderFailed(new FailedOrder(pendingOrder, PurchaseFailureReason.PurchasingUnavailable, "Apple StoreKit is unavailable."));
                return;
            }

            string txId = pendingOrder?.Info?.TransactionID ?? string.Empty;
            var items = pendingOrder?.CartOrdered?.Items();
            string productJson = MiniJson.JsonEncode(new Dictionary<string, object>
            {
                { "id", items != null && items.Count > 0 ? (items[0]?.Product?.definition?.id ?? string.Empty) : string.Empty }
            });
            m_Bindings.FinishTransaction(productJson, txId);
        }

        public override void FetchPurchases()
        {
            if (m_Bindings == null || !m_Bindings.IsNativePluginAvailable || State != ConnectionState.Connected)
            {
                PurchaseFetchCallback?.OnPurchasesRetrievalFailed(new PurchasesFetchFailureDescription(PurchasesFetchFailureReason.StoreNotConnected, "Apple StoreKit is not connected."));
                return;
            }
            m_Bindings.FetchExistingPurchases();
        }

        public override void CheckEntitlement(ProductDefinition product)
        {
            if (m_Bindings == null || !m_Bindings.IsNativePluginAvailable)
            {
                EntitlementCallback?.OnCheckEntitlement(product, EntitlementStatus.Unknown, "Apple StoreKit is unavailable.");
                return;
            }
            bool entitled = m_Bindings.CheckEntitlement(MiniJson.JsonEncode(new Dictionary<string, object>
            {
                { "id", product?.id ?? string.Empty },
                { "storeSpecificId", product?.storeSpecificId ?? string.Empty }
            }));
            EntitlementCallback?.OnCheckEntitlement(product, entitled ? EntitlementStatus.FullyEntitled : EntitlementStatus.NotEntitled, null);
        }
    }
#endif

#if UNITY_STANDALONE_OSX && !UNITY_EDITOR
    internal sealed class MacAppStoreNativeStore : Store, IAppleStoreBridgeSink
    {
        public ConnectionState State { get; private set; } = ConnectionState.Unavailable;
        public bool CanMakePayments => false;
        public string AppReceipt => string.Empty;
        public bool SimulateAskToBuy { get; set; }

        public void SetAppAccountToken(Guid appAccountToken) { }
        public void RefreshAppReceipt(Action<string> successCallback, Action<string> errorCallback) =>
            errorCallback?.Invoke("Mac App Store native StoreKit plugin is not loaded.");
        public void PresentCodeRedemptionSheet() { }

        public override void Connect()
        {
            State = ConnectionState.Unavailable;
            ConnectCallback?.OnStoreConnectionFailed(new StoreConnectionFailureDescription("Mac App Store native bridge is not loaded.", false));
        }

        public override void FetchProducts(IReadOnlyCollection<ProductDefinition> products)
        {
            ProductsCallback?.OnProductsFetchFailed(new ProductFetchFailureDescription(ProductFetchFailureReason.ProviderUnavailable, "Mac App Store is not connected.", false));
        }

        public override void Purchase(ICart cart)
        {
            PurchaseCallback?.OnPurchaseFailed(new FailedOrder(cart, PurchaseFailureReason.PurchasingUnavailable, "Mac App Store is unavailable."));
        }

        public override void FinishTransaction(PendingOrder pendingOrder)
        {
            ConfirmCallback?.OnConfirmOrderFailed(new FailedOrder(pendingOrder, PurchaseFailureReason.PurchasingUnavailable, "Mac App Store is unavailable."));
        }

        public override void FetchPurchases()
        {
            PurchaseFetchCallback?.OnPurchasesRetrievalFailed(new PurchasesFetchFailureDescription(PurchasesFetchFailureReason.StoreNotConnected, "Mac App Store is not connected."));
        }

        public override void CheckEntitlement(ProductDefinition product)
        {
            EntitlementCallback?.OnCheckEntitlement(product, EntitlementStatus.Unknown, "Mac App Store is unavailable.");
        }
    }
#endif
}
