// Clean-room Unbound implementation of ConfigurationBuilder, PurchasingManager, and UnityPurchasing (MIT License)

using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using Unity.Services.Core;
using UnityEngine.Purchasing.Extension;

namespace UnityEngine.Purchasing
{
    internal interface IPurchaseFailureRecorder
    {
        void RecordPurchaseFailure(PurchaseFailureDescription description);
    }

    internal sealed class PurchasingFactory : IPurchasingBinder, IExtensionProvider
    {
        private readonly Dictionary<Type, IStoreConfiguration> m_ConfigMap = new Dictionary<Type, IStoreConfiguration>();
        private readonly Dictionary<Type, IStoreExtension> m_ExtensionMap = new Dictionary<Type, IStoreExtension>();
        private Type m_LastExtensionType;
        private IStoreExtension m_LastExtensionValue;
        private IPurchaseFailureRecorder m_FailureRecorder;
        private IStore m_Store;
        private ICatalogProvider m_CatalogProvider;

        public string storeName { get; private set; }

        public IStore service
        {
            get
            {
                if (m_Store == null)
                    throw new InvalidOperationException("No store has been registered in PurchasingFactory.");
                return m_Store;
            }
            set => m_Store = value;
        }

        public PurchasingFactory(IPurchasingModule first, params IPurchasingModule[] remainingModules)
        {
            first?.Configure(this);
            if (remainingModules != null)
            {
                for (int i = 0; i < remainingModules.Length; i++)
                    remainingModules[i]?.Configure(this);
            }
        }

        public void RegisterStore(string name, IStore store)
        {
            if (m_Store == null && store != null)
            {
                m_Store = store;
                storeName = name;
            }
        }

        public void RegisterExtension<T>(T instance) where T : IStoreExtension
        {
            Type key = typeof(T);
            m_ExtensionMap[key] = instance;
            m_LastExtensionType = key;
            m_LastExtensionValue = instance;
            if (instance is IPurchaseFailureRecorder recorder)
                m_FailureRecorder = recorder;
        }

        internal void NotifyPurchaseFailed(PurchaseFailureDescription description)
        {
            m_FailureRecorder?.RecordPurchaseFailure(description);
        }

        public void RegisterConfiguration<T>(T instance) where T : IStoreConfiguration
        {
            m_ConfigMap[typeof(T)] = instance;
        }

        public T GetConfig<T>() where T : IStoreConfiguration
        {
            if (m_ConfigMap.TryGetValue(typeof(T), out IStoreConfiguration config))
                return (T)config;
            throw new ArgumentException($"No configuration registered for type {typeof(T).FullName}.");
        }

        public T GetExtension<T>() where T : IStoreExtension
        {
            Type key = typeof(T);
            if (ReferenceEquals(key, m_LastExtensionType))
                return (T)m_LastExtensionValue;
            if (m_ExtensionMap.TryGetValue(key, out IStoreExtension ext))
            {
                m_LastExtensionType = key;
                m_LastExtensionValue = ext;
                return (T)ext;
            }
            return default;
        }

        public void SetCatalogProvider(ICatalogProvider provider)
        {
            m_CatalogProvider = provider;
        }

        public void SetCatalogProviderFunction(Action<Action<HashSet<ProductDefinition>>> func)
        {
            m_CatalogProvider = func != null ? new SimpleCatalogProvider(func) : null;
        }

        internal ICatalogProvider GetCatalogProvider() => m_CatalogProvider;

        private sealed class SimpleCatalogProvider : ICatalogProvider
        {
            private readonly Action<Action<HashSet<ProductDefinition>>> m_Func;

            public SimpleCatalogProvider(Action<Action<HashSet<ProductDefinition>>> func)
            {
                m_Func = func;
            }

            public void FetchProducts(Action<HashSet<ProductDefinition>> callback)
            {
                m_Func(callback);
            }
        }
    }

    public class ConfigurationBuilder
    {
        private readonly PurchasingFactory m_Factory;
        private readonly HashSet<ProductDefinition> m_Products = new HashSet<ProductDefinition>();

        public bool useCatalogProvider { get; set; }
        public bool logUnavailableProducts { get; set; } = true;
        public HashSet<ProductDefinition> products => m_Products;

        internal PurchasingFactory factory => m_Factory;

        internal ConfigurationBuilder(PurchasingFactory factory)
        {
            m_Factory = factory;
        }

        public T Configure<T>() where T : IStoreConfiguration
        {
            return m_Factory.GetConfig<T>();
        }

        public static ConfigurationBuilder Instance(IPurchasingModule first, params IPurchasingModule[] rest)
        {
            var factory = new PurchasingFactory(first, rest);
            return new ConfigurationBuilder(factory);
        }

        public ConfigurationBuilder AddProduct(string id, ProductType type)
        {
            return AddProduct(id, type, null, (IEnumerable<PayoutDefinition>)null);
        }

        public ConfigurationBuilder AddProduct(string id, ProductType type, IDs storeIDs)
        {
            return AddProduct(id, type, storeIDs, (IEnumerable<PayoutDefinition>)null);
        }

        public ConfigurationBuilder AddProduct(string id, ProductType type, IDs storeIDs, PayoutDefinition payout)
        {
            string storeSpecificId = storeIDs != null ? storeIDs.SpecificIDForStore(m_Factory.storeName, id) : id;
            var def = new ProductDefinition(id, storeSpecificId, type, true, payout);
            m_Products.Add(def);
            return this;
        }

        public ConfigurationBuilder AddProduct(string id, ProductType type, IDs storeIDs, IEnumerable<PayoutDefinition> payouts)
        {
            string storeSpecificId = storeIDs != null ? storeIDs.SpecificIDForStore(m_Factory.storeName, id) : id;
            var def = new ProductDefinition(id, storeSpecificId, type, true, payouts);
            m_Products.Add(def);
            return this;
        }

        public ConfigurationBuilder AddProducts(IEnumerable<ProductDefinition> products)
        {
            if (products != null)
            {
                foreach (ProductDefinition p in products)
                {
                    if (p != null)
                        m_Products.Add(p);
                }
            }
            return this;
        }
    }

    internal sealed class TransactionLog
    {
        private readonly string m_PersistentDataPath;
        private readonly HashSet<string> m_InMemoryRecords = new HashSet<string>(StringComparer.Ordinal);

        public TransactionLog(string persistentDataPath)
        {
            m_PersistentDataPath = persistentDataPath;
        }

        public void Clear()
        {
            m_InMemoryRecords.Clear();
            string dir = GetDirectoryPath();
            if (!string.IsNullOrEmpty(dir) && Directory.Exists(dir))
            {
                try
                {
                    Directory.Delete(dir, true);
                }
                catch
                {
                    // Ignore file-system cleanup errors in read-only sandboxes.
                }
            }
        }

        public bool HasRecordOf(string transactionID)
        {
            if (string.IsNullOrEmpty(transactionID))
                return false;
            if (m_InMemoryRecords.Contains(transactionID))
                return true;
            string path = GetRecordPath(transactionID);
            return !string.IsNullOrEmpty(path) && Directory.Exists(path);
        }

        public void Record(string transactionID)
        {
            if (string.IsNullOrEmpty(transactionID))
                return;
            m_InMemoryRecords.Add(transactionID);
            string path = GetRecordPath(transactionID);
            if (!string.IsNullOrEmpty(path))
            {
                try
                {
                    Directory.CreateDirectory(path);
                }
                catch
                {
                    // Non-fatal in headless or read-only storage; in-memory set remains authoritative.
                }
            }
        }

        private string GetDirectoryPath()
        {
            if (string.IsNullOrEmpty(m_PersistentDataPath))
                return null;
            return Path.Combine(m_PersistentDataPath, "Unity", "UnityPurchasing", "TransactionLog");
        }

        private string GetRecordPath(string transactionID)
        {
            string dir = GetDirectoryPath();
            if (string.IsNullOrEmpty(dir))
                return null;
            return Path.Combine(dir, ComputeStableHash(transactionID));
        }

        private static string ComputeStableHash(string input)
        {
            ulong hash = 14695981039346656037UL;
            for (int i = 0; i < input.Length; i++)
            {
                hash ^= input[i];
                hash *= 1099511628211UL;
            }
            return hash.ToString("x16");
        }
    }

    internal sealed class PurchasingManager : IStoreCallback, IStoreController
    {
        private readonly IStore m_Store;
        private readonly string m_StoreName;
        private readonly TransactionLog m_TransactionLog;
        private readonly bool m_LogUnavailableProducts;
        private readonly PurchasingFactory m_Factory;

        private IStoreListener m_Listener;
        private bool m_Initialized;
        private bool m_SetupFailed;
        private Action m_AdditionalProductsCallback;
        private Action<InitializationFailureReason, string> m_AdditionalProductsFailCallback;

        public ProductCollection products { get; private set; }
        public bool useTransactionLog { get; set; }

        public PurchasingManager(
            TransactionLog transactionLog,
            IStore store,
            string storeName,
            PurchasingFactory factory,
            bool logUnavailableProducts)
        {
            m_TransactionLog = transactionLog;
            m_Store = store;
            m_StoreName = storeName ?? string.Empty;
            m_Factory = factory;
            m_LogUnavailableProducts = logUnavailableProducts;
            useTransactionLog = true;
            products = new ProductCollection(Array.Empty<Product>());
        }

        public void Initialize(IStoreListener listener, HashSet<ProductDefinition> productDefinitions)
        {
            m_Listener = listener;
            m_Initialized = false;
            m_SetupFailed = false;

            var initialProducts = new Product[productDefinitions != null ? productDefinitions.Count : 0];
            var defList = new List<ProductDefinition>(initialProducts.Length);
            int idx = 0;
            if (productDefinitions != null)
            {
                foreach (ProductDefinition def in productDefinitions)
                {
                    if (def == null) continue;
                    defList.Add(def);
                    initialProducts[idx++] = new Product(def, new ProductMetadata());
                }
            }
            if (idx < initialProducts.Length)
                Array.Resize(ref initialProducts, idx);

            products = new ProductCollection(initialProducts);
            m_Store.Initialize(this);

            if (m_SetupFailed)
                return;

            if (defList.Count == 0)
            {
                OnSetupFailed(InitializationFailureReason.NoProductsAvailable, "No product returned from the store.");
                return;
            }

            m_Store.RetrieveProducts(new ReadOnlyCollection<ProductDefinition>(defList));
        }

        public void InitiatePurchase(Product product)
        {
            InitiatePurchase(product, string.Empty);
        }

        public void InitiatePurchase(string productId)
        {
            InitiatePurchase(productId, string.Empty);
        }

        public void InitiatePurchase(string productId, string payload)
        {
            Product product = productId != null ? products.WithID(productId) : null;
            if (product == null)
            {
                Debug.LogWarning($"Unable to purchase unknown product with id: {productId}");
                return;
            }
            InitiatePurchase(product, payload);
        }

        public void InitiatePurchase(Product product, string payload)
        {
            if (product == null)
            {
                Debug.LogWarning("Trying to purchase null Product");
                return;
            }
            if (!product.availableToPurchase)
            {
                OnPurchaseFailed(new PurchaseFailureDescription(
                    product.definition.storeSpecificId,
                    PurchaseFailureReason.ProductUnavailable,
                    "Product is not available for purchase."));
                return;
            }

            m_Store.Purchase(product.definition, payload ?? string.Empty);
        }

        public void ConfirmPendingPurchase(Product product)
        {
            if (product == null)
            {
                Debug.LogWarning("Unable to confirm purchase with null Product");
                return;
            }
            if (string.IsNullOrEmpty(product.transactionID))
            {
                Debug.LogWarning("Unable to confirm purchase; Product has missing or empty transactionID");
                return;
            }

            if (useTransactionLog)
                m_TransactionLog.Record(product.transactionID);

            m_Store.FinishTransaction(product.definition, product.transactionID);
        }

        public void FetchAdditionalProducts(
            HashSet<ProductDefinition> additionalProducts,
            Action successCallback,
            Action<InitializationFailureReason> failCallback)
        {
            FetchAdditionalProducts(
                additionalProducts,
                successCallback,
                failCallback != null ? (Action<InitializationFailureReason, string>)((r, _) => failCallback(r)) : null);
        }

        public void FetchAdditionalProducts(
            HashSet<ProductDefinition> additionalProducts,
            Action successCallback,
            Action<InitializationFailureReason, string> failCallback)
        {
            m_AdditionalProductsCallback = successCallback;
            m_AdditionalProductsFailCallback = failCallback;

            var defs = new List<ProductDefinition>();
            var newProducts = new List<Product>();
            if (additionalProducts != null)
            {
                foreach (ProductDefinition def in additionalProducts)
                {
                    if (def == null) continue;
                    defs.Add(def);
                    if (products.WithID(def.id) == null)
                        newProducts.Add(new Product(def, new ProductMetadata()));
                }
            }

            if (newProducts.Count > 0)
                products.AddProducts(newProducts);

            m_Store.RetrieveProducts(new ReadOnlyCollection<ProductDefinition>(defs));
        }

        public void OnSetupFailed(InitializationFailureReason reason)
        {
            OnSetupFailed(reason, string.Empty);
        }

        public void OnSetupFailed(InitializationFailureReason reason, string message)
        {
            if (m_Initialized)
            {
                Action<InitializationFailureReason, string> failCb = m_AdditionalProductsFailCallback;
                m_AdditionalProductsCallback = null;
                m_AdditionalProductsFailCallback = null;
                failCb?.Invoke(reason, message);
                return;
            }

            m_SetupFailed = true;
            if (m_Listener != null)
            {
                m_Listener.OnInitializeFailed(reason, message ?? string.Empty);
            }
        }

        public void OnProductsRetrieved(List<ProductDescription> retrievedProducts)
        {
            var newlyAvailable = new List<Product>();
            bool anyAvailable = false;

            if (retrievedProducts != null)
            {
                for (int i = 0; i < retrievedProducts.Count; i++)
                {
                    ProductDescription desc = retrievedProducts[i];
                    if (desc == null) continue;

                    Product product = products.WithStoreSpecificID(desc.storeSpecificId);
                    if (product == null && desc.storeSpecificId != null)
                        product = products.WithID(desc.storeSpecificId);

                    if (product == null)
                    {
                        var def = new ProductDefinition(desc.storeSpecificId, desc.storeSpecificId, desc.type);
                        product = new Product(def, desc.metadata);
                        newlyAvailable.Add(product);
                    }

                    product.availableToPurchase = true;
                    product.metadata = desc.metadata ?? new ProductMetadata();
                    if (!string.IsNullOrEmpty(desc.transactionId))
                        product.transactionID = desc.transactionId;
                    if (!string.IsNullOrEmpty(desc.receipt))
                        product.receipt = FormatUnifiedReceipt(desc.receipt, desc.transactionId);

                    anyAvailable = true;
                }
            }

            if (newlyAvailable.Count > 0)
                products.AddProducts(newlyAvailable);

            if (m_AdditionalProductsCallback != null || m_AdditionalProductsFailCallback != null)
            {
                Action cb = m_AdditionalProductsCallback;
                m_AdditionalProductsCallback = null;
                m_AdditionalProductsFailCallback = null;
                cb?.Invoke();
                return;
            }

            if (!m_Initialized)
            {
                if (!anyAvailable)
                {
                    OnSetupFailed(InitializationFailureReason.NoProductsAvailable, "No product returned from the store.");
                    return;
                }

                if (m_LogUnavailableProducts)
                {
                    Product[] all = products.all;
                    for (int i = 0; i < all.Length; i++)
                    {
                        if (!all[i].availableToPurchase)
                            Debug.LogWarning($"Product '{all[i].definition.id}' is unavailable for purchase in store '{m_StoreName}'.");
                    }
                }

                m_Initialized = true;
                m_Listener?.OnInitialized(this, m_Factory);
            }
        }

        public void OnPurchaseSucceeded(string storeSpecificId, string receipt, string transactionIdentifier)
        {
            Product product = products.WithStoreSpecificID(storeSpecificId);
            if (product == null && storeSpecificId != null)
                product = products.WithID(storeSpecificId);

            if (product == null)
            {
                var def = new ProductDefinition(storeSpecificId, storeSpecificId, ProductType.NonConsumable);
                product = new Product(def, new ProductMetadata());
                products.AddProducts(new[] { product });
            }

            product.transactionID = transactionIdentifier;
            product.receipt = FormatUnifiedReceipt(receipt, transactionIdentifier);

            if (useTransactionLog && m_TransactionLog.HasRecordOf(transactionIdentifier))
            {
                m_Store.FinishTransaction(product.definition, transactionIdentifier);
                return;
            }

            if (m_Listener != null)
            {
                PurchaseProcessingResult result = m_Listener.ProcessPurchase(new PurchaseEventArgs(product));
                if (result == PurchaseProcessingResult.Complete)
                {
                    if (useTransactionLog)
                        m_TransactionLog.Record(transactionIdentifier);
                    m_Store.FinishTransaction(product.definition, transactionIdentifier);
                }
            }
        }

        public void OnAllPurchasesRetrieved(List<Product> purchasedProducts)
        {
            // Hook for stores that report full purchase snapshots after initialization.
        }

        public void OnPurchaseFailed(PurchaseFailureDescription desc)
        {
            if (desc == null)
                return;

            m_Factory.NotifyPurchaseFailed(desc);

            Product product = products.WithStoreSpecificID(desc.productId);
            if (product == null && desc.productId != null)
                product = products.WithID(desc.productId);

            if (product == null)
            {
                Debug.LogWarning($"Purchase failed for unknown product '{desc.productId}': {desc.reason} ({desc.message})");
                return;
            }

            if (m_Listener is IDetailedStoreListener detailedListener)
            {
                detailedListener.OnPurchaseFailed(product, desc);
            }
            else if (m_Listener != null)
            {
#pragma warning disable CS0618
                m_Listener.OnPurchaseFailed(product, desc.reason);
#pragma warning restore CS0618
            }
        }

        private string FormatUnifiedReceipt(string platformReceipt, string transactionId)
        {
            var dict = new Dictionary<string, object>(3)
            {
                ["Store"] = m_StoreName,
                ["TransactionID"] = transactionId ?? string.Empty,
                ["Payload"] = platformReceipt ?? string.Empty,
            };
            return MiniJson.JsonEncode(dict);
        }
    }

    public abstract class UnityPurchasing
    {
        private static TransactionLog s_LastTransactionLog;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticState()
        {
            s_LastTransactionLog = null;
        }

        public static void Initialize(IDetailedStoreListener listener, ConfigurationBuilder builder)
        {
            InitializeInternal(listener, builder);
        }

        [Obsolete("Use Initialize(IDetailedStoreListener, ConfigurationBuilder) instead.", false)]
        public static void Initialize(IStoreListener listener, ConfigurationBuilder builder)
        {
            InitializeInternal(listener, builder);
        }

        public static void ClearTransactionLog()
        {
            var log = s_LastTransactionLog ?? new TransactionLog(Application.persistentDataPath);
            log.Clear();
        }

        private static void InitializeInternal(IStoreListener listener, ConfigurationBuilder builder)
        {
            if (listener == null)
                throw new ArgumentNullException(nameof(listener));
            if (builder == null)
                throw new ArgumentNullException(nameof(builder));

            try
            {
                if (UnityServices.State == ServicesInitializationState.Uninitialized)
                {
                    Debug.LogWarning("Unity Gaming Services has not been initialized. Initialize UnityServices before initializing In-App Purchasing for full telemetry and cloud features.");
                }
            }
            catch
            {
                // Ignore if UnityServices is unavailable in minimal test contexts.
            }

            var transactionLog = new TransactionLog(Application.persistentDataPath);
            s_LastTransactionLog = transactionLog;

            PurchasingFactory factory = builder.factory;
            var manager = new PurchasingManager(
                transactionLog,
                factory.service,
                factory.storeName,
                factory,
                builder.logUnavailableProducts);

            ICatalogProvider catalogProvider = builder.useCatalogProvider ? factory.GetCatalogProvider() : null;
            if (catalogProvider != null)
            {
                catalogProvider.FetchProducts(fetched =>
                {
                    var merged = new HashSet<ProductDefinition>(builder.products);
                    if (fetched != null)
                    {
                        foreach (ProductDefinition def in fetched)
                        {
                            if (def != null)
                                merged.Add(def);
                        }
                    }
                    manager.Initialize(listener, merged);
                });
            }
            else
            {
                manager.Initialize(listener, builder.products);
            }
        }
    }
}
