// Copyright (c) Unbound Contributors. Licensed under the MIT License.

using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Reflection;
using System.Threading.Tasks;
using NUnit.Framework;
using UnityEngine.Profiling;
using UnityEngine.Purchasing;

namespace UnityEngine.Purchasing.RegressionTests
{
    /// <summary>
    /// Verifies that consumer implementations targeting IAP 5.0-5.3 service interfaces
    /// compile cleanly against 5.6 without implementing the additive 5.6 members
    /// (preventing CS0535) while concrete 5.6 implementations retain full 5.6 behavior.
    /// </summary>
    public class V53InterfaceCompatRegressionTests
    {
        private static readonly Func<bool, long> s_GetTotalAllocatedBytes = ResolveGetTotalAllocatedBytes();

        private static Func<bool, long> ResolveGetTotalAllocatedBytes()
        {
            MethodInfo mi = typeof(GC).GetMethod(
                "GetTotalAllocatedBytes",
                BindingFlags.Public | BindingFlags.Static,
                null,
                new[] { typeof(bool) },
                null);
            return mi != null ? (Func<bool, long>)Delegate.CreateDelegate(typeof(Func<bool, long>), mi) : null;
        }

        private static long MeasureCurrentThreadAllocations(Action action)
        {
            if (s_GetTotalAllocatedBytes != null)
            {
                long before = s_GetTotalAllocatedBytes(true);
                action();
                return s_GetTotalAllocatedBytes(true) - before;
            }

            Recorder recorder = Recorder.Get("GC.Alloc");
            recorder.FilterToCurrentThread();
            recorder.enabled = false;
            recorder.enabled = true;
            action();
            recorder.enabled = false;
            return recorder.sampleBlockCount;
        }

        private static Product CreateTestProduct(string productId, ProductType type)
        {
            var controller = UnityIAPServices.StoreController("compat_regression_seed_store");
            controller.Connect();
            controller.FetchProducts(new List<ProductDefinition>
            {
                new ProductDefinition(productId, type)
            });
            Product product = controller.GetProductById(productId);
            Assert.IsNotNull(product, $"Expected FakeStore to produce Product '{productId}'.");
            return product;
        }

        // Minimal 5.3-era IStoreService implementation: intentionally omits
        // GetConnectionState(), PaymentProviders, and OnAuthAccountChanged.
        private sealed class Legacy53StoreService : IStoreService
        {
            public IAppleStoreExtendedService Apple => null;
            public IGooglePlayStoreExtendedService Google => null;

            public event Action OnStoreConnected { add { } remove { } }
            public event Action<StoreConnectionFailureDescription> OnStoreDisconnected { add { } remove { } }

            public Task Connect() => Task.CompletedTask;
            public void SetStoreReconnectionRetryPolicyOnDisconnection(IRetryPolicy retryPolicy) { }
        }

        // Minimal 5.3-era IProductService implementation: intentionally omits
        // GetProductByCatalogListingId(string).
        private sealed class Legacy53ProductService : IProductService
        {
            private readonly Dictionary<string, Product> m_ById = new Dictionary<string, Product>(StringComparer.Ordinal);
            private readonly ReadOnlyObservableCollection<Product> m_Products =
                new ReadOnlyObservableCollection<Product>(new ObservableCollection<Product>());

            public int GetProductByIdCallCount { get; private set; }
            public IAppleStoreExtendedProductService Apple => null;

            public event Action<List<Product>> OnProductsFetched { add { } remove { } }
            public event Action<ProductFetchFailed> OnProductsFetchFailed { add { } remove { } }

            public void Register(Product product) => m_ById[product.definition.id] = product;

            public void FetchProducts(List<ProductDefinition> productDefinitions, IRetryPolicy retryPolicy = null) { }
            public void FetchProductsWithNoRetries(List<ProductDefinition> productDefinitions) { }
            public ReadOnlyObservableCollection<Product> GetProducts() => m_Products;

            public Product GetProductById(string productId)
            {
                GetProductByIdCallCount++;
                return productId != null && m_ById.TryGetValue(productId, out Product product) ? product : null;
            }
        }

        // Minimal 5.3-era IPurchaseService implementation: intentionally omits
        // PurchaseProduct(string) and PaymentProviders.
        private sealed class Legacy53PurchaseService : IPurchaseService
        {
            private readonly ReadOnlyObservableCollection<Order> m_Orders =
                new ReadOnlyObservableCollection<Order>(new ObservableCollection<Order>());

            public int PurchaseProductObjectCallCount { get; private set; }
            public IAppleStoreExtendedPurchaseService Apple => null;
            public IGooglePlayStoreExtendedPurchaseService Google => null;

            public event Action<Orders> OnPurchasesFetched { add { } remove { } }
            public event Action<PurchasesFetchFailureDescription> OnPurchasesFetchFailed { add { } remove { } }
            public event Action<PendingOrder> OnPurchasePending { add { } remove { } }
            public event Action<Order> OnPurchaseConfirmed { add { } remove { } }
            public event Action<FailedOrder> OnPurchaseFailed { add { } remove { } }
            public event Action<DeferredOrder> OnPurchaseDeferred { add { } remove { } }
            public event Action<Entitlement> OnCheckEntitlement { add { } remove { } }

            public void FetchPurchases() { }
            public ReadOnlyObservableCollection<Order> GetPurchases() => m_Orders;
            public void PurchaseProduct(Product product) => PurchaseProductObjectCallCount++;
            public void Purchase(ICart cart) { }
            public void ConfirmPurchase(PendingOrder order) { }
            public void CheckEntitlement(Product product) { }
            public void RestoreTransactions(Action<bool, string> callback) { }
            public void ProcessPendingOrdersOnPurchasesFetched(bool shouldProcess) { }
        }

        // Combined 5.3-era implementation omitting all six 5.6 additive members.
        private sealed class Legacy53CombinedService : IStoreService, IProductService, IPurchaseService
        {
            private readonly Dictionary<string, Product> m_ById = new Dictionary<string, Product>(StringComparer.Ordinal);
            private readonly ReadOnlyObservableCollection<Product> m_Products =
                new ReadOnlyObservableCollection<Product>(new ObservableCollection<Product>());
            private readonly ReadOnlyObservableCollection<Order> m_Orders =
                new ReadOnlyObservableCollection<Order>(new ObservableCollection<Order>());

            public int LookupCalls { get; private set; }
            public Product LastPurchasedProduct { get; set; }

            public void Register(Product product) => m_ById[product.definition.id] = product;

            IAppleStoreExtendedService IStoreService.Apple => null;
            IGooglePlayStoreExtendedService IStoreService.Google => null;
            public event Action OnStoreConnected { add { } remove { } }
            public event Action<StoreConnectionFailureDescription> OnStoreDisconnected { add { } remove { } }
            public Task Connect() => Task.CompletedTask;
            public void SetStoreReconnectionRetryPolicyOnDisconnection(IRetryPolicy retryPolicy) { }

            IAppleStoreExtendedProductService IProductService.Apple => null;
            public event Action<List<Product>> OnProductsFetched { add { } remove { } }
            public event Action<ProductFetchFailed> OnProductsFetchFailed { add { } remove { } }
            public void FetchProducts(List<ProductDefinition> productDefinitions, IRetryPolicy retryPolicy = null) { }
            public void FetchProductsWithNoRetries(List<ProductDefinition> productDefinitions) { }
            public ReadOnlyObservableCollection<Product> GetProducts() => m_Products;

            public Product GetProductById(string productId)
            {
                LookupCalls++;
                return productId != null && m_ById.TryGetValue(productId, out Product product) ? product : null;
            }

            IAppleStoreExtendedPurchaseService IPurchaseService.Apple => null;
            IGooglePlayStoreExtendedPurchaseService IPurchaseService.Google => null;
            public event Action<Orders> OnPurchasesFetched { add { } remove { } }
            public event Action<PurchasesFetchFailureDescription> OnPurchasesFetchFailed { add { } remove { } }
            public event Action<PendingOrder> OnPurchasePending { add { } remove { } }
            public event Action<Order> OnPurchaseConfirmed { add { } remove { } }
            public event Action<FailedOrder> OnPurchaseFailed { add { } remove { } }
            public event Action<DeferredOrder> OnPurchaseDeferred { add { } remove { } }
            public event Action<Entitlement> OnCheckEntitlement { add { } remove { } }
            public void FetchPurchases() { }
            public ReadOnlyObservableCollection<Order> GetPurchases() => m_Orders;
            public void PurchaseProduct(Product product) => LastPurchasedProduct = product;
            public void Purchase(ICart cart) { }
            public void ConfirmPurchase(PendingOrder order) { }
            public void CheckEntitlement(Product product) { }
            public void RestoreTransactions(Action<bool, string> callback) { }
            public void ProcessPendingOrdersOnPurchasesFetched(bool shouldProcess) { }
        }

        [Test]
        public void Legacy53StoreService_DefaultMembersBehaveCleanlyWithoutThrowing()
        {
            IStoreService store = new Legacy53StoreService();
            Assert.AreEqual(ConnectionState.Disconnected, store.GetConnectionState());
            Assert.IsNull(store.PaymentProviders);

            Action handler = () => { };
            Assert.DoesNotThrow(() =>
            {
                store.OnAuthAccountChanged += handler;
                store.OnAuthAccountChanged -= handler;
            });
        }

        [Test]
        public void Legacy53ProductService_GetProductByCatalogListingIdDelegatesToGetProductById()
        {
            var impl = new Legacy53ProductService();
            Product product = CreateTestProduct("sku_coins_50", ProductType.Consumable);
            impl.Register(product);

            IProductService service = impl;
            Assert.AreSame(product, service.GetProductByCatalogListingId("sku_coins_50"));
            Assert.IsNull(service.GetProductByCatalogListingId("sku_missing"));
            Assert.AreEqual(2, impl.GetProductByIdCallCount);
        }

        [Test]
        public void Legacy53PurchaseService_DefaultMembersAreSafeAndCombinedDispatchesToProduct()
        {
            var standaloneImpl = new Legacy53PurchaseService();
            IPurchaseService standalone = standaloneImpl;
            Assert.IsNull(standalone.PaymentProviders);
            Assert.DoesNotThrow(() => standalone.PurchaseProduct("sku_missing"));
            Assert.AreEqual(0, standaloneImpl.PurchaseProductObjectCallCount);

            var combinedImpl = new Legacy53CombinedService();
            Product product = CreateTestProduct("sku_starter_pack", ProductType.NonConsumable);
            combinedImpl.Register(product);

            IPurchaseService combinedPurchase = combinedImpl;
            combinedPurchase.PurchaseProduct("sku_starter_pack");
            Assert.AreSame(product, combinedImpl.LastPurchasedProduct);
            Assert.AreEqual(1, combinedImpl.LookupCalls);

            combinedImpl.LastPurchasedProduct = null;
            combinedPurchase.PurchaseProduct("sku_not_found");
            Assert.IsNull(combinedImpl.LastPurchasedProduct);
            Assert.AreEqual(2, combinedImpl.LookupCalls, "Miss should perform a single lookup.");
        }

        [Test]
        public void ConcreteStoreController_PreservesFull56Overrides()
        {
            var controller = UnityIAPServices.StoreController("compat_regression_store");
            Assert.IsNotNull(controller.PaymentProvidersExtendedService);
            Assert.IsNotNull(controller.PaymentProvidersExtendedPurchaseService);

            Assert.AreEqual(ConnectionState.Disconnected, controller.GetConnectionState());
            var connectTask = controller.Connect();
            Assert.IsTrue(connectTask.IsCompleted);
            Assert.AreEqual(ConnectionState.Connected, controller.GetConnectionState());

            FailedOrder capturedFailure = null;
            Action<FailedOrder> onFailed = f => capturedFailure = f;
            controller.OnPurchaseFailed += onFailed;
            try
            {
                controller.PurchaseProduct("unknown_catalog_listing_id");
                Assert.IsNotNull(capturedFailure);
                Assert.AreEqual(PurchaseFailureReason.ProductUnavailable, capturedFailure.FailureReason);
            }
            finally
            {
                controller.OnPurchaseFailed -= onFailed;
            }
        }

        [Test]
        public void DefaultInterfaceMembers_AllocateZeroBytesInSteadyState()
        {
            var combinedImpl = new Legacy53CombinedService();
            Product product = CreateTestProduct("sku_zero_alloc", ProductType.Consumable);
            combinedImpl.Register(product);

            IStoreService store = combinedImpl;
            IProductService products = combinedImpl;
            IPurchaseService purchases = combinedImpl;
            Action noop = () => { };

            ConnectionState state = ConnectionState.Disconnected;
            Product found = null;
            object ext = null;

            Action run = () =>
            {
                for (int i = 0; i < 1000; i++)
                {
                    state = store.GetConnectionState();
                    ext = store.PaymentProviders;
                    store.OnAuthAccountChanged += noop;
                    store.OnAuthAccountChanged -= noop;
                    found = products.GetProductByCatalogListingId("sku_zero_alloc");
                    ext = purchases.PaymentProviders;
                    purchases.PurchaseProduct("sku_zero_alloc");
                }
            };

            // Warmup JIT
            run();

            long allocated = MeasureCurrentThreadAllocations(run);
            Assert.AreEqual(0L, allocated, $"Default interface members must allocate 0 B, got {allocated} B (state={state}, found={found != null}, ext={ext != null})");
        }
    }
}
