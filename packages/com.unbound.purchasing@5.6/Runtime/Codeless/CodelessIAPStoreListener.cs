// Clean-room Unbound implementation of CodelessIAPStoreListener & CodelessCatalogProvider (MIT License)

using System;
using System.Collections.Generic;
using Purchasing.Utilities;
using UnityEngine;
using UnityEngine.Purchasing.Extension;

namespace UnityEngine.Purchasing
{
    public static class CodelessCatalogProvider
    {
        public static CatalogProvider PopulateCatalogProvider(ProductCatalog catalog)
        {
            var provider = new CatalogProvider();
            if (catalog == null)
                return provider;

            foreach (var item in catalog.allValidProducts)
            {
                var ids = new StoreSpecificIds();
                if (item.allStoreIDs != null)
                {
                    foreach (var sid in item.allStoreIDs)
                    {
                        if (sid != null && !string.IsNullOrEmpty(sid.store) && !string.IsNullOrEmpty(sid.id))
                            ids.Add(sid.id, sid.store);
                    }
                }

                List<PayoutDefinition> payouts = null;
                if (item.Payouts != null && item.Payouts.Count > 0)
                {
                    payouts = new List<PayoutDefinition>(item.Payouts.Count);
                    for (int i = 0; i < item.Payouts.Count; i++)
                    {
                        var p = item.Payouts[i];
                        if (p != null)
                            payouts.Add(new PayoutDefinition((PayoutType)(int)p.type, p.subtype, p.quantity, p.data));
                    }
                }

                provider.AddProduct(item.id, item.type, ids, payouts);
            }

            return provider;
        }
    }

#pragma warning disable 0618
    internal sealed class CodelessLegacyStoreControllerAdapter : IStoreController
    {
        private readonly StoreController m_V5Controller;
        private readonly Dictionary<string, PendingOrder> m_PendingByProductId = new Dictionary<string, PendingOrder>(StringComparer.Ordinal);
        private Action m_PendingAdditionalSuccess;
        private Action<InitializationFailureReason, string> m_PendingAdditionalFail;

        public ProductCollection products { get; private set; } = new ProductCollection();

        public CodelessLegacyStoreControllerAdapter(StoreController controller)
        {
            m_V5Controller = controller;
        }

        internal void RefreshProductsAndResolveAdditional()
        {
            if (m_V5Controller != null)
            {
                var all = m_V5Controller.GetProducts();
                var arr = new Product[all.Count];
                for (int i = 0; i < all.Count; i++) arr[i] = all[i];
                products = new ProductCollection(arr);
            }

            if (m_PendingAdditionalSuccess != null)
            {
                var cb = m_PendingAdditionalSuccess;
                m_PendingAdditionalSuccess = null;
                m_PendingAdditionalFail = null;
                cb();
            }
        }

        internal void NotifyAdditionalProductsFailed(string reason)
        {
            if (m_PendingAdditionalFail != null)
            {
                var cb = m_PendingAdditionalFail;
                m_PendingAdditionalSuccess = null;
                m_PendingAdditionalFail = null;
                cb(InitializationFailureReason.NoProductsAvailable, reason ?? "Failed to fetch additional products.");
            }
        }

        internal void TrackPending(string productId, PendingOrder order)
        {
            if (!string.IsNullOrEmpty(productId) && order != null)
                m_PendingByProductId[productId] = order;
        }

        public void InitiatePurchase(Product product, string payload) => m_V5Controller?.PurchaseProduct(product);
        public void InitiatePurchase(string productId, string payload) => m_V5Controller?.PurchaseProduct(productId);
        public void InitiatePurchase(Product product) => m_V5Controller?.PurchaseProduct(product);
        public void InitiatePurchase(string productId) => m_V5Controller?.PurchaseProduct(productId);

        public void FetchAdditionalProducts(HashSet<ProductDefinition> additionalProducts, Action successCallback, Action<InitializationFailureReason, string> failCallback)
        {
            if (m_V5Controller == null)
            {
                failCallback?.Invoke(InitializationFailureReason.PurchasingUnavailable, "StoreController unavailable.");
                return;
            }
            m_PendingAdditionalSuccess = successCallback;
            m_PendingAdditionalFail = failCallback;
            var defs = additionalProducts != null ? new List<ProductDefinition>(additionalProducts) : new List<ProductDefinition>();
            m_V5Controller.FetchProducts(defs);
        }

        public void ConfirmPendingPurchase(Product product)
        {
            if (product?.definition == null) return;
            if (m_PendingByProductId.TryGetValue(product.definition.id, out PendingOrder pending))
            {
                m_PendingByProductId.Remove(product.definition.id);
                m_V5Controller?.ConfirmPurchase(pending);
            }
        }
    }
#pragma warning restore 0618

    public class CodelessIAPStoreListener
    {
        private static CodelessIAPStoreListener s_Instance;
        private static readonly List<CodelessIAPButton> s_PendingButtons = new List<CodelessIAPButton>();
        private static readonly List<IAPListener> s_PendingListeners = new List<IAPListener>();
#pragma warning disable 0618
        private static readonly List<IAPButton> s_PendingLegacyButtons = new List<IAPButton>();
        private readonly List<IAPButton> m_LegacyButtons = new List<IAPButton>();
        private readonly Stack<List<IAPButton>> m_LegacyButtonPool = new Stack<List<IAPButton>>();
        private CodelessLegacyStoreControllerAdapter m_LegacyAdapter;
#pragma warning restore 0618

        private readonly List<CodelessIAPButton> m_Buttons = new List<CodelessIAPButton>();
        private readonly Stack<List<CodelessIAPButton>> m_ButtonPool = new Stack<List<CodelessIAPButton>>();
        private readonly List<IAPListener> m_Listeners = new List<IAPListener>();
        private readonly Stack<List<IAPListener>> m_ListenerPool = new Stack<List<IAPListener>>();
        private readonly HashSet<string> m_CatalogIds = new HashSet<string>(StringComparer.Ordinal);
        private ProductCatalog m_Catalog;
        private StoreController m_V5Controller;
        private bool m_EventsBound;

#pragma warning disable 0618
        [Obsolete("This API is deprecated. Please upgrade to the new APIs introduced in IAP v5. For more information, visit the IAP manual: https://docs.unity.com/ugs/en-us/manual/iap/manual/upgrade-to-iap-v5", false)]
        public IStoreController controller;

        [Obsolete("This API is deprecated. Please upgrade to the new APIs introduced in IAP v5. For more information, visit the IAP manual: https://docs.unity.com/ugs/en-us/manual/iap/manual/upgrade-to-iap-v5", false)]
        public IExtensionProvider extensions;

        [Obsolete("This API is deprecated. Please upgrade to the new APIs introduced in IAP v5. For more information, visit the IAP manual: https://docs.unity.com/ugs/en-us/manual/iap/manual/upgrade-to-iap-v5", false)]
        public static bool initializationComplete;

        public IStoreController StoreController => controller;
#pragma warning restore 0618

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticState()
        {
            if (s_Instance != null)
                s_Instance.UnbindControllerEvents();
            s_Instance = null;
            s_PendingButtons.Clear();
            s_PendingListeners.Clear();
#pragma warning disable 0618
            s_PendingLegacyButtons.Clear();
            initializationComplete = false;
#pragma warning restore 0618
        }

        [RuntimeInitializeOnLoadMethod]
        private static void InitializeCodelessPurchasingOnLoad()
        {
            var catalog = ProductCatalog.LoadDefaultCatalog();
            if (catalog != null && catalog.enableCodelessAutoInitialization && !catalog.IsEmpty())
            {
                Instance.InitializePurchasing();
            }
        }

        public static CodelessIAPStoreListener Instance
        {
            get
            {
                if (s_Instance == null)
                    s_Instance = new CodelessIAPStoreListener();
                return s_Instance;
            }
        }

        public CodelessIAPStoreListener()
        {
            m_Catalog = ProductCatalog.LoadDefaultCatalog();
            RebuildCatalogIndex();
            DrainPendingRegistrations();
        }

        private void DrainPendingRegistrations()
        {
            for (int i = 0; i < s_PendingButtons.Count; i++)
            {
                if (s_PendingButtons[i] != null && !m_Buttons.Contains(s_PendingButtons[i]))
                    m_Buttons.Add(s_PendingButtons[i]);
            }
            s_PendingButtons.Clear();

            for (int i = 0; i < s_PendingListeners.Count; i++)
            {
                if (s_PendingListeners[i] != null && !m_Listeners.Contains(s_PendingListeners[i]))
                    m_Listeners.Add(s_PendingListeners[i]);
            }
            s_PendingListeners.Clear();

#pragma warning disable 0618
            for (int i = 0; i < s_PendingLegacyButtons.Count; i++)
            {
                if (s_PendingLegacyButtons[i] != null && !m_LegacyButtons.Contains(s_PendingLegacyButtons[i]))
                    m_LegacyButtons.Add(s_PendingLegacyButtons[i]);
            }
            s_PendingLegacyButtons.Clear();
#pragma warning restore 0618
        }

        private void RebuildCatalogIndex()
        {
            m_CatalogIds.Clear();
            if (m_Catalog == null)
                return;
            foreach (var item in m_Catalog.allProducts)
            {
                if (item != null && !string.IsNullOrEmpty(item.id))
                    m_CatalogIds.Add(item.id);
            }
        }

        internal static void TryAddButton(CodelessIAPButton button)
        {
            if (button == null) return;
            if (s_Instance != null)
                s_Instance.AddButton(button);
            else if (!s_PendingButtons.Contains(button))
                s_PendingButtons.Add(button);
        }

        internal static void TryRemoveButton(CodelessIAPButton button)
        {
            if (button == null) return;
            s_PendingButtons.Remove(button);
            if (s_Instance != null)
                s_Instance.RemoveButton(button);
        }

#pragma warning disable 0618
        internal static void TryAddLegacyButton(IAPButton button)
        {
            if (button == null) return;
            if (s_Instance != null)
                s_Instance.AddLegacyButton(button);
            else if (!s_PendingLegacyButtons.Contains(button))
                s_PendingLegacyButtons.Add(button);
        }

        internal static void TryRemoveLegacyButton(IAPButton button)
        {
            if (button == null) return;
            s_PendingLegacyButtons.Remove(button);
            if (s_Instance != null)
                s_Instance.m_LegacyButtons.Remove(button);
        }

        private void AddLegacyButton(IAPButton button)
        {
            if (button == null) return;
            if (!m_LegacyButtons.Contains(button))
                m_LegacyButtons.Add(button);
            if (IsInitialized() && !string.IsNullOrEmpty(button.productId))
            {
                var prod = GetProduct(button.productId);
                if (prod != null) button.OnProductFetched(prod);
            }
        }
#pragma warning restore 0618

        internal static void TryAddListener(IAPListener listener)
        {
            if (listener == null) return;
            if (s_Instance != null)
                s_Instance.AddListener(listener);
            else if (!s_PendingListeners.Contains(listener))
                s_PendingListeners.Add(listener);
        }

        internal static void TryRemoveListener(IAPListener listener)
        {
            if (listener == null) return;
            s_PendingListeners.Remove(listener);
            if (s_Instance != null)
                s_Instance.RemoveListener(listener);
        }

        public void AddButton(CodelessIAPButton button)
        {
            if (button == null) return;
            if (!m_Buttons.Contains(button))
                m_Buttons.Add(button);
            if (IsInitialized() && !string.IsNullOrEmpty(button.productId))
            {
                var prod = GetProduct(button.productId);
                if (prod != null) button.OnProductFetched(prod);
            }
        }

        public void RemoveButton(CodelessIAPButton button)
        {
            m_Buttons.Remove(button);
        }

        public void AddListener(IAPListener listener)
        {
            if (listener != null && !m_Listeners.Contains(listener))
                m_Listeners.Add(listener);
        }

        public void RemoveListener(IAPListener listener)
        {
            m_Listeners.Remove(listener);
        }

        public ProductCatalog GetProductCatalog() => m_Catalog;

        public bool HasProductInCatalog(string productID)
        {
            return !string.IsNullOrEmpty(productID) && m_CatalogIds.Contains(productID);
        }

        public bool IsInitialized()
        {
#pragma warning disable 0618
            return initializationComplete || (m_V5Controller != null && m_V5Controller.GetConnectionState() == ConnectionState.Connected);
#pragma warning restore 0618
        }

        public Product GetProduct(string productID)
        {
            if (string.IsNullOrEmpty(productID))
                return null;
            if (m_V5Controller != null)
                return m_V5Controller.GetProductById(productID);
#pragma warning disable 0618
            return controller?.products?.WithID(productID);
#pragma warning restore 0618
        }

        public void InitiatePurchase(string productID)
        {
            if (string.IsNullOrEmpty(productID))
                return;
            EnsureController();
            m_V5Controller?.PurchaseProduct(productID);
        }

        internal void RestoreTransactions(Action<bool, string> callback)
        {
            EnsureController();
            m_V5Controller?.RestoreTransactions(callback);
        }

#pragma warning disable 0618
        public T GetStoreExtensions<T>() where T : IStoreExtension
        {
            EnsureController();
            return extensions != null ? extensions.GetExtension<T>() : default;
        }

        public T GetStoreConfiguration<T>() where T : IStoreConfiguration
        {
            return default;
        }
#pragma warning restore 0618

        private void InitializePurchasing()
        {
            EnsureController();
            if (m_V5Controller == null) return;
            var provider = CodelessCatalogProvider.PopulateCatalogProvider(m_Catalog);
            var defs = provider.GetProducts();

            void Proceed()
            {
                if (m_V5Controller.GetConnectionState() == ConnectionState.Connected)
                    m_V5Controller.FetchProducts(defs);
            }

            var task = m_V5Controller.Connect();
            if (task.IsCompleted)
                Proceed();
            else
                task.ContinueWith(_ => MonoBehaviourUtil.RunOnMainThread(Proceed));
        }

        private void EnsureController()
        {
            if (m_V5Controller != null)
                return;
            m_V5Controller = UnityIAPServices.StoreController();
#pragma warning disable 0618
            m_LegacyAdapter = new CodelessLegacyStoreControllerAdapter(m_V5Controller);
            controller = m_LegacyAdapter;
            extensions = new LegacyExtensionProvider(m_V5Controller);
#pragma warning restore 0618
            BindControllerEvents();
        }

        private void BindControllerEvents()
        {
            if (m_V5Controller == null || m_EventsBound)
                return;
            m_EventsBound = true;
            m_V5Controller.OnProductsFetched += HandleProductsFetched;
            m_V5Controller.OnProductsFetchFailed += HandleProductsFetchFailed;
            m_V5Controller.OnPurchasesFetched += HandlePurchasesFetched;
            m_V5Controller.OnPurchasesFetchFailed += HandlePurchasesFetchFailed;
            m_V5Controller.OnPurchasePending += HandleOrderPending;
            m_V5Controller.OnPurchaseConfirmed += HandleOrderConfirmed;
            m_V5Controller.OnPurchaseFailed += HandlePurchaseFailed;
            m_V5Controller.OnPurchaseDeferred += HandleOrderDeferred;
        }

        private void UnbindControllerEvents()
        {
            if (m_V5Controller == null || !m_EventsBound)
                return;
            m_EventsBound = false;
            m_V5Controller.OnProductsFetched -= HandleProductsFetched;
            m_V5Controller.OnProductsFetchFailed -= HandleProductsFetchFailed;
            m_V5Controller.OnPurchasesFetched -= HandlePurchasesFetched;
            m_V5Controller.OnPurchasesFetchFailed -= HandlePurchasesFetchFailed;
            m_V5Controller.OnPurchasePending -= HandleOrderPending;
            m_V5Controller.OnPurchaseConfirmed -= HandleOrderConfirmed;
            m_V5Controller.OnPurchaseFailed -= HandlePurchaseFailed;
            m_V5Controller.OnPurchaseDeferred -= HandleOrderDeferred;
        }

        private static List<T> RentSnapshot<T>(List<T> source, Stack<List<T>> pool) where T : UnityEngine.Object
        {
            var dest = pool.Count > 0 ? pool.Pop() : new List<T>(source.Count);
            dest.Clear();
            for (int i = source.Count - 1; i >= 0; i--)
            {
                if (source[i] == null)
                    source.RemoveAt(i);
            }
            for (int i = 0; i < source.Count; i++)
                dest.Add(source[i]);
            return dest;
        }

        private static void ReturnSnapshot<T>(List<T> snapshot, Stack<List<T>> pool)
        {
            if (snapshot == null) return;
            snapshot.Clear();
            if (pool.Count < 8)
                pool.Push(snapshot);
        }

        private void HandleProductsFetched(List<Product> products)
        {
#pragma warning disable 0618
            initializationComplete = true;
            m_LegacyAdapter?.RefreshProductsAndResolveAdditional();
#pragma warning restore 0618

            var listeners = RentSnapshot(m_Listeners, m_ListenerPool);
            try
            {
                for (int i = 0; i < listeners.Count; i++)
                {
                    var listener = listeners[i];
                    if (listener != null)
                        listener.OnProductsFetched(products);
                }
            }
            finally { ReturnSnapshot(listeners, m_ListenerPool); }

            if (products == null) return;

            var buttons = RentSnapshot(m_Buttons, m_ButtonPool);
            try
            {
                for (int i = 0; i < buttons.Count; i++)
                {
                    var btn = buttons[i];
                    if (btn == null) continue;
                    for (int j = 0; j < products.Count; j++)
                    {
                        if (products[j]?.definition != null && string.Equals(products[j].definition.id, btn.productId, StringComparison.Ordinal))
                        {
                            btn.OnProductFetched(products[j]);
                            break;
                        }
                    }
                }
            }
            finally { ReturnSnapshot(buttons, m_ButtonPool); }

#pragma warning disable 0618
            var legacyButtons = RentSnapshot(m_LegacyButtons, m_LegacyButtonPool);
            try
            {
                for (int i = 0; i < legacyButtons.Count; i++)
                {
                    var btn = legacyButtons[i];
                    if (btn == null) continue;
                    for (int j = 0; j < products.Count; j++)
                    {
                        if (products[j]?.definition != null && string.Equals(products[j].definition.id, btn.productId, StringComparison.Ordinal))
                        {
                            btn.OnProductFetched(products[j]);
                            break;
                        }
                    }
                }
            }
            finally { ReturnSnapshot(legacyButtons, m_LegacyButtonPool); }
#pragma warning restore 0618
        }

        private void HandleProductsFetchFailed(ProductFetchFailed failed)
        {
#pragma warning disable 0618
            m_LegacyAdapter?.NotifyAdditionalProductsFailed(failed?.FailureReason);
#pragma warning restore 0618

            var listeners = RentSnapshot(m_Listeners, m_ListenerPool);
            try
            {
                for (int i = 0; i < listeners.Count; i++)
                {
                    var listener = listeners[i];
                    if (listener != null)
                        listener.OnProductsFetchFailed(failed);
                }
            }
            finally { ReturnSnapshot(listeners, m_ListenerPool); }

            var failedDefs = failed?.FailedFetchProducts;
            if (failedDefs == null || failedDefs.Count == 0)
                return;

            var buttons = RentSnapshot(m_Buttons, m_ButtonPool);
            try
            {
                for (int i = 0; i < buttons.Count; i++)
                {
                    var btn = buttons[i];
                    if (btn == null) continue;
                    for (int j = 0; j < failedDefs.Count; j++)
                    {
                        if (failedDefs[j] != null && string.Equals(failedDefs[j].id, btn.productId, StringComparison.Ordinal))
                        {
                            btn.OnProductFetchFailed(failedDefs[j], failed.FailureReason);
                            break;
                        }
                    }
                }
            }
            finally { ReturnSnapshot(buttons, m_ButtonPool); }

#pragma warning disable 0618
            var legacyButtons = RentSnapshot(m_LegacyButtons, m_LegacyButtonPool);
            try
            {
                for (int i = 0; i < legacyButtons.Count; i++)
                {
                    var btn = legacyButtons[i];
                    if (btn == null) continue;
                    for (int j = 0; j < failedDefs.Count; j++)
                    {
                        if (failedDefs[j] != null && string.Equals(failedDefs[j].id, btn.productId, StringComparison.Ordinal))
                        {
                            btn.OnProductFetchFailed(failedDefs[j], failed.FailureReason);
                            break;
                        }
                    }
                }
            }
            finally { ReturnSnapshot(legacyButtons, m_LegacyButtonPool); }
#pragma warning restore 0618
        }

        private void HandlePurchasesFetched(Orders orders)
        {
            var listeners = RentSnapshot(m_Listeners, m_ListenerPool);
            try
            {
                for (int i = 0; i < listeners.Count; i++)
                {
                    var listener = listeners[i];
                    if (listener != null)
                        listener.OnPurchasesFetched(orders);
                }
            }
            finally { ReturnSnapshot(listeners, m_ListenerPool); }

            if (orders == null) return;
            DispatchPurchaseFetchedOrders(orders.ConfirmedOrders);
            DispatchPurchaseFetchedOrders(orders.PendingOrders);
            DispatchPurchaseFetchedOrders(orders.DeferredOrders);
        }

        private void DispatchPurchaseFetchedOrders<TOrder>(IReadOnlyList<TOrder> list) where TOrder : Order
        {
            if (list == null || list.Count == 0) return;

            var buttons = RentSnapshot(m_Buttons, m_ButtonPool);
            try
            {
                for (int o = 0; o < list.Count; o++)
                {
                    var order = list[o];
                    string pid = GetOrderProductId(order);
                    if (string.IsNullOrEmpty(pid)) continue;
                    for (int i = 0; i < buttons.Count; i++)
                    {
                        var btn = buttons[i];
                        if (btn != null && string.Equals(btn.productId, pid, StringComparison.Ordinal))
                            btn.OnPurchaseFetched(order);
                    }
                }
            }
            finally { ReturnSnapshot(buttons, m_ButtonPool); }

#pragma warning disable 0618
            var legacyButtons = RentSnapshot(m_LegacyButtons, m_LegacyButtonPool);
            try
            {
                for (int o = 0; o < list.Count; o++)
                {
                    var order = list[o];
                    string pid = GetOrderProductId(order);
                    if (string.IsNullOrEmpty(pid)) continue;
                    for (int i = 0; i < legacyButtons.Count; i++)
                    {
                        var btn = legacyButtons[i];
                        if (btn != null && string.Equals(btn.productId, pid, StringComparison.Ordinal))
                            btn.OnPurchaseFetched(order);
                    }
                }
            }
            finally { ReturnSnapshot(legacyButtons, m_LegacyButtonPool); }
#pragma warning restore 0618
        }

        private void HandlePurchasesFetchFailed(PurchasesFetchFailureDescription desc)
        {
            var listeners = RentSnapshot(m_Listeners, m_ListenerPool);
            try
            {
                for (int i = 0; i < listeners.Count; i++)
                {
                    var listener = listeners[i];
                    if (listener != null)
                        listener.OnPurchasesFetchFailure(desc);
                }
            }
            finally { ReturnSnapshot(listeners, m_ListenerPool); }
        }

        private void HandleOrderPending(PendingOrder order)
        {
            bool shouldConfirm = false;
            string pid = GetOrderProductId(order);
#pragma warning disable 0618
            m_LegacyAdapter?.TrackPending(pid, order);
#pragma warning restore 0618

            var listeners = RentSnapshot(m_Listeners, m_ListenerPool);
            try
            {
                for (int i = 0; i < listeners.Count; i++)
                {
                    var listener = listeners[i];
                    if (listener == null) continue;
                    bool autoConfirm = listener.automaticallyConfirmTransaction;
                    listener.OnOrderPending(order);
                    if (autoConfirm)
                        shouldConfirm = true;
                }
            }
            finally { ReturnSnapshot(listeners, m_ListenerPool); }

            var buttons = RentSnapshot(m_Buttons, m_ButtonPool);
            try
            {
                for (int i = 0; i < buttons.Count; i++)
                {
                    var btn = buttons[i];
                    if (btn == null) continue;
                    if (string.Equals(btn.productId, pid, StringComparison.Ordinal))
                    {
                        bool autoConfirm = btn.automaticallyConfirmTransaction;
                        btn.OnOrderPending(order);
                        if (autoConfirm)
                            shouldConfirm = true;
                    }
                }
            }
            finally { ReturnSnapshot(buttons, m_ButtonPool); }

#pragma warning disable 0618
            var legacyButtons = RentSnapshot(m_LegacyButtons, m_LegacyButtonPool);
            try
            {
                for (int i = 0; i < legacyButtons.Count; i++)
                {
                    var btn = legacyButtons[i];
                    if (btn == null) continue;
                    if (string.Equals(btn.productId, pid, StringComparison.Ordinal))
                    {
                        bool autoConfirm = btn.consumePurchase;
                        btn.OnOrderPending(order);
                        if (autoConfirm)
                            shouldConfirm = true;
                    }
                }
            }
            finally { ReturnSnapshot(legacyButtons, m_LegacyButtonPool); }
#pragma warning restore 0618

            if (shouldConfirm)
                m_V5Controller?.ConfirmPurchase(order);
        }

        private void HandleOrderConfirmed(Order order)
        {
            if (!(order is ConfirmedOrder confirmed)) return;
            string pid = GetOrderProductId(confirmed);

            var listeners = RentSnapshot(m_Listeners, m_ListenerPool);
            try
            {
                for (int i = 0; i < listeners.Count; i++)
                {
                    var listener = listeners[i];
                    if (listener != null)
                        listener.OnOrderConfirmed(confirmed);
                }
            }
            finally { ReturnSnapshot(listeners, m_ListenerPool); }

            var buttons = RentSnapshot(m_Buttons, m_ButtonPool);
            try
            {
                for (int i = 0; i < buttons.Count; i++)
                {
                    var btn = buttons[i];
                    if (btn != null && string.Equals(btn.productId, pid, StringComparison.Ordinal))
                        btn.OnOrderConfirmed(confirmed);
                }
            }
            finally { ReturnSnapshot(buttons, m_ButtonPool); }

#pragma warning disable 0618
            var legacyButtons = RentSnapshot(m_LegacyButtons, m_LegacyButtonPool);
            try
            {
                for (int i = 0; i < legacyButtons.Count; i++)
                {
                    var btn = legacyButtons[i];
                    if (btn != null && string.Equals(btn.productId, pid, StringComparison.Ordinal))
                        btn.OnOrderConfirmed(confirmed);
                }
            }
            finally { ReturnSnapshot(legacyButtons, m_LegacyButtonPool); }
#pragma warning restore 0618
        }

        private void HandlePurchaseFailed(FailedOrder failed)
        {
            string pid = GetOrderProductId(failed);

            var listeners = RentSnapshot(m_Listeners, m_ListenerPool);
            try
            {
                for (int i = 0; i < listeners.Count; i++)
                {
                    var listener = listeners[i];
                    if (listener != null)
                        listener.OnPurchaseFailed(failed);
                }
            }
            finally { ReturnSnapshot(listeners, m_ListenerPool); }

            var buttons = RentSnapshot(m_Buttons, m_ButtonPool);
            try
            {
                for (int i = 0; i < buttons.Count; i++)
                {
                    var btn = buttons[i];
                    if (btn != null && string.Equals(btn.productId, pid, StringComparison.Ordinal))
                        btn.OnPurchaseFailed(failed);
                }
            }
            finally { ReturnSnapshot(buttons, m_ButtonPool); }

#pragma warning disable 0618
            var legacyButtons = RentSnapshot(m_LegacyButtons, m_LegacyButtonPool);
            try
            {
                for (int i = 0; i < legacyButtons.Count; i++)
                {
                    var btn = legacyButtons[i];
                    if (btn != null && string.Equals(btn.productId, pid, StringComparison.Ordinal))
                        btn.OnPurchaseFailed(failed);
                }
            }
            finally { ReturnSnapshot(legacyButtons, m_LegacyButtonPool); }
#pragma warning restore 0618
        }

        private void HandleOrderDeferred(DeferredOrder deferred)
        {
            string pid = GetOrderProductId(deferred);

            var listeners = RentSnapshot(m_Listeners, m_ListenerPool);
            try
            {
                for (int i = 0; i < listeners.Count; i++)
                {
                    var listener = listeners[i];
                    if (listener != null)
                        listener.OnOrderDeferred(deferred);
                }
            }
            finally { ReturnSnapshot(listeners, m_ListenerPool); }

            var buttons = RentSnapshot(m_Buttons, m_ButtonPool);
            try
            {
                for (int i = 0; i < buttons.Count; i++)
                {
                    var btn = buttons[i];
                    if (btn != null && string.Equals(btn.productId, pid, StringComparison.Ordinal))
                        btn.OnOrderDeferred(deferred);
                }
            }
            finally { ReturnSnapshot(buttons, m_ButtonPool); }

#pragma warning disable 0618
            var legacyButtons = RentSnapshot(m_LegacyButtons, m_LegacyButtonPool);
            try
            {
                for (int i = 0; i < legacyButtons.Count; i++)
                {
                    var btn = legacyButtons[i];
                    if (btn != null && string.Equals(btn.productId, pid, StringComparison.Ordinal))
                        btn.OnOrderDeferred(deferred);
                }
            }
            finally { ReturnSnapshot(legacyButtons, m_LegacyButtonPool); }
#pragma warning restore 0618
        }

        private static string GetOrderProductId(Order order)
        {
            var items = order?.CartOrdered?.Items();
            return items != null && items.Count > 0 ? items[0]?.Product?.definition?.id : null;
        }
    }
}
