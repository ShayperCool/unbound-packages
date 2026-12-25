// Clean-room Unbound implementation of UnityEngine.Purchasing interfaces and extensions (MIT License)

using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using UnityEngine.Purchasing.Extension;

namespace UnityEngine.Purchasing
{
    public interface IStoreExtension { }

    public interface IExtensionProvider
    {
        T GetExtension<T>() where T : IStoreExtension;
    }

    public interface IStoreController
    {
        ProductCollection products { get; }
        void InitiatePurchase(Product product, string payload);
        void InitiatePurchase(string productId, string payload);
        void InitiatePurchase(Product product);
        void InitiatePurchase(string productId);
        void FetchAdditionalProducts(HashSet<ProductDefinition> additionalProducts, Action successCallback, Action<InitializationFailureReason, string> failCallback);
        [Obsolete("Use FetchAdditionalProducts(HashSet<ProductDefinition>, Action, Action<InitializationFailureReason, string>) instead.", false)]
        void FetchAdditionalProducts(HashSet<ProductDefinition> additionalProducts, Action successCallback, Action<InitializationFailureReason> failCallback);
        void ConfirmPendingPurchase(Product product);
    }

    public interface IStoreListener
    {
        [Obsolete("Use OnInitializeFailed(InitializationFailureReason, string) instead.", false)]
        void OnInitializeFailed(InitializationFailureReason error);
        void OnInitializeFailed(InitializationFailureReason error, string message);
        PurchaseProcessingResult ProcessPurchase(PurchaseEventArgs purchaseEvent);
        [Obsolete("Use IDetailedStoreListener.OnPurchaseFailed(Product, PurchaseFailureDescription) instead.", false)]
        void OnPurchaseFailed(Product product, PurchaseFailureReason failureReason);
        void OnInitialized(IStoreController controller, IExtensionProvider extensions);
    }

    public interface IDetailedStoreListener : IStoreListener
    {
        void OnPurchaseFailed(Product product, PurchaseFailureDescription failureDescription);
    }
}

namespace UnityEngine.Purchasing.Extension
{
    public interface IStoreConfiguration { }

    public interface ICatalogProvider
    {
        void FetchProducts(Action<HashSet<ProductDefinition>> callback);
    }

    public interface IPurchasingBinder
    {
        void RegisterStore(string name, IStore store);
        void RegisterExtension<T>(T instance) where T : IStoreExtension;
        void RegisterConfiguration<T>(T instance) where T : IStoreConfiguration;
        void SetCatalogProvider(ICatalogProvider provider);
        void SetCatalogProviderFunction(Action<Action<HashSet<ProductDefinition>>> func);
    }

    public interface IPurchasingModule
    {
        void Configure(IPurchasingBinder binder);
    }

    public interface IStore
    {
        void Initialize(IStoreCallback callback);
        void RetrieveProducts(ReadOnlyCollection<ProductDefinition> products);
        void Purchase(ProductDefinition product, string developerPayload);
        void FinishTransaction(ProductDefinition product, string transactionId);
    }

    public interface IStoreCallback
    {
        ProductCollection products { get; }
        bool useTransactionLog { get; set; }
        [Obsolete("Use OnSetupFailed(InitializationFailureReason, string) instead.", false)]
        void OnSetupFailed(InitializationFailureReason reason);
        void OnSetupFailed(InitializationFailureReason reason, string message);
        void OnProductsRetrieved(List<ProductDescription> products);
        void OnPurchaseSucceeded(string storeSpecificId, string receipt, string transactionIdentifier);
        void OnAllPurchasesRetrieved(List<Product> purchasedProducts);
        void OnPurchaseFailed(PurchaseFailureDescription desc);
    }

    public abstract class AbstractStore : IStore
    {
        public abstract void Initialize(IStoreCallback callback);
        public abstract void RetrieveProducts(ReadOnlyCollection<ProductDefinition> products);
        public abstract void Purchase(ProductDefinition product, string developerPayload);
        public abstract void FinishTransaction(ProductDefinition product, string transactionId);
    }

    public abstract class AbstractPurchasingModule : IPurchasingModule
    {
        protected IPurchasingBinder m_Binder;

        public void Configure(IPurchasingBinder binder)
        {
            m_Binder = binder;
            Configure();
        }

        public abstract void Configure();

        protected void RegisterStore(string name, IStore store)
        {
            m_Binder.RegisterStore(name, store);
        }

        protected void BindExtension<T>(T instance) where T : IStoreExtension
        {
            m_Binder.RegisterExtension(instance);
        }

        protected void BindConfiguration<T>(T instance) where T : IStoreConfiguration
        {
            m_Binder.RegisterConfiguration(instance);
        }
    }

    public class ProductDescription
    {
        public string storeSpecificId { get; private set; }
        public ProductType type;
        public ProductMetadata metadata { get; private set; }
        public string receipt { get; private set; }
        public string transactionId { get; set; }

        public ProductDescription(string id, ProductMetadata metadata)
            : this(id, metadata, null, null, ProductType.Consumable)
        {
        }

        public ProductDescription(string id, ProductMetadata metadata, string receipt, string transactionId)
            : this(id, metadata, receipt, transactionId, ProductType.Consumable)
        {
        }

        public ProductDescription(string id, ProductMetadata metadata, string receipt, string transactionId, ProductType type)
        {
            storeSpecificId = id;
            this.metadata = metadata;
            this.receipt = receipt;
            this.transactionId = transactionId;
            this.type = type;
        }
    }

    public class PurchaseFailureDescription
    {
        public string productId { get; private set; }
        public PurchaseFailureReason reason { get; private set; }
        public string message { get; private set; }

        public PurchaseFailureDescription(string productId, PurchaseFailureReason reason, string message)
        {
            this.productId = productId;
            this.reason = reason;
            this.message = message;
        }
    }
}
