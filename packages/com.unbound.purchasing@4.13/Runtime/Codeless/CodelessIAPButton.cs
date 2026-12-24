// Clean-room Unbound implementation of CodelessIAPButton and CodelessButtonType (MIT License)

using System;
using UnityEngine.Events;
using UnityEngine.Purchasing.Extension;
using UnityEngine.UI;

namespace UnityEngine.Purchasing
{
    public enum CodelessButtonType
    {
        Purchase = 0,
        Restore = 1,
    }

    [AddComponentMenu("In-App Purchasing/Codeless IAP Button")]
    [HelpURL("https://docs.unity3d.com/Packages/com.unity.purchasing@4.13/manual/CodelessIAPButton.html")]
    public class CodelessIAPButton : BaseIAPButton
    {
        [Serializable]
        public class OnPurchaseCompletedEvent : UnityEvent<Product>
        {
            public OnPurchaseCompletedEvent() { }
        }

        [Serializable]
        public class OnPurchaseFailedEvent : UnityEvent<Product, PurchaseFailureDescription>
        {
            public OnPurchaseFailedEvent() { }
        }

        [Serializable]
        public class OnTransactionsRestoredEvent : UnityEvent<bool, string>
        {
            public OnTransactionsRestoredEvent() { }
        }

        [Serializable]
        public class OnProductFetchedEvent : UnityEvent<Product>
        {
            public OnProductFetchedEvent() { }
        }

        [HideInInspector]
        public string productId;

        [Tooltip("The type of this button, can be either a purchase or a restore button.")]
        public CodelessButtonType buttonType = CodelessButtonType.Purchase;

        [Tooltip("Consume the product immediately after a successful purchase.")]
        public bool consumePurchase = true;

        [Tooltip("Event fired after a restore transactions.")]
        public OnTransactionsRestoredEvent onTransactionsRestored = new OnTransactionsRestoredEvent();

        [Tooltip("Event fired after a successful purchase of this product.")]
        public OnPurchaseCompletedEvent onPurchaseComplete = new OnPurchaseCompletedEvent();

        [Tooltip("Event fired after a failed purchase of this product.")]
        public OnPurchaseFailedEvent onPurchaseFailed = new OnPurchaseFailedEvent();

        [Tooltip("Event fired after fetching the product information from the store.")]
        public OnProductFetchedEvent onProductFetched = new OnProductFetchedEvent();

        [Tooltip("Button that triggers purchase.")]
        public Button button;

        public CodelessIAPButton() { }

        internal void NotifyProductFetched(Product product)
        {
            if (product != null)
                onProductFetched?.Invoke(product);
        }

        internal override void PurchaseProduct()
        {
            if (buttonType == CodelessButtonType.Purchase && !string.IsNullOrEmpty(productId))
                CodelessIAPStoreListener.Instance.InitiatePurchase(productId);
        }

        public PurchaseProcessingResult ProcessPurchase(PurchaseEventArgs args)
        {
            return ProcessPurchaseInternal(args);
        }

        public void OnPurchaseFailed(Product product, PurchaseFailureDescription failureDescription)
        {
            onPurchaseFailed?.Invoke(product, failureDescription);
        }

        protected override bool ShouldConsumePurchase() => consumePurchase;

        protected override void OnPurchaseComplete(Product purchasedProduct)
        {
            onPurchaseComplete?.Invoke(purchasedProduct);
        }

        protected override void OnTransactionsRestored(bool success, string error)
        {
            onTransactionsRestored?.Invoke(success, error);
        }

        protected override void AddButtonToCodelessListener()
        {
            CodelessIAPStoreListener.Instance.AddButton(this);
            if (CodelessIAPStoreListener.initializationComplete && !string.IsNullOrEmpty(productId))
            {
                Product p = CodelessIAPStoreListener.Instance.GetProduct(productId);
                if (p != null)
                    NotifyProductFetched(p);
            }
        }

        protected override void RemoveButtonToCodelessListener()
        {
            CodelessIAPStoreListener.RemoveButtonIfInitialized(this);
        }

        protected override bool IsARestoreButton() => buttonType == CodelessButtonType.Restore;

        protected override Button GetPurchaseButton() => button;
    }
}
