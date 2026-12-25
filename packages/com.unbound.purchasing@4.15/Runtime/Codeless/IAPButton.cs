// Clean-room Unbound implementation of IAPButton (MIT License)

using System;
using UnityEngine.Events;
using UnityEngine.UI;

namespace UnityEngine.Purchasing
{
    [Obsolete("Use CodelessIAPButton instead.", false)]
    [AddComponentMenu("In-App Purchasing/IAP Button")]
    [HelpURL("https://docs.unity3d.com/Packages/com.unity.purchasing@4.15/manual/IAPButton.html")]
    [RequireComponent(typeof(Button))]
    public class IAPButton : BaseIAPButton
    {
        public enum ButtonType
        {
            Purchase = 0,
            Restore = 1,
        }

        [Serializable]
        public class OnPurchaseCompletedEvent : UnityEvent<Product>
        {
            public OnPurchaseCompletedEvent() { }
        }

        [Serializable]
        public class OnPurchaseFailedEvent : UnityEvent<Product, PurchaseFailureReason>
        {
            public OnPurchaseFailedEvent() { }
        }

        [Serializable]
        public class OnTransactionsRestoredEvent : UnityEvent<bool, string>
        {
            public OnTransactionsRestoredEvent() { }
        }

        [HideInInspector]
        public string productId = string.Empty;

        [Tooltip("The type of this button, can be either a purchase or a restore button.")]
        public ButtonType buttonType = ButtonType.Purchase;

        [Tooltip("Consume the product immediately after a successful purchase.")]
        public bool consumePurchase = true;

        [Tooltip("Event fired after a restore transactions.")]
        public OnTransactionsRestoredEvent onTransactionsRestored = new OnTransactionsRestoredEvent();

        [Tooltip("Event fired after a successful purchase of this product.")]
        public OnPurchaseCompletedEvent onPurchaseComplete = new OnPurchaseCompletedEvent();

        [Tooltip("Event fired after a failed purchase of this product.")]
        public OnPurchaseFailedEvent onPurchaseFailed = new OnPurchaseFailedEvent();

        [Tooltip("[Optional] Displays the localized title from the app store.")]
        public Text titleText;

        [Tooltip("[Optional] Displays the localized description from the app store.")]
        public Text descriptionText;

        [Tooltip("[Optional] Displays the localized price from the app store.")]
        public Text priceText;

        public IAPButton() { }

        internal void UpdateText()
        {
            if (string.IsNullOrEmpty(productId))
                return;
            Product product = CodelessIAPStoreListener.Instance.GetProduct(productId);
            if (product == null || product.metadata == null)
                return;

            if (titleText != null)
                titleText.text = product.metadata.localizedTitle;
            if (descriptionText != null)
                descriptionText.text = product.metadata.localizedDescription;
            if (priceText != null)
                priceText.text = product.metadata.localizedPriceString;
        }

        internal override void PurchaseProduct()
        {
            if (buttonType == ButtonType.Purchase && !string.IsNullOrEmpty(productId))
                CodelessIAPStoreListener.Instance.InitiatePurchase(productId);
        }

        public PurchaseProcessingResult ProcessPurchase(PurchaseEventArgs e)
        {
            return ProcessPurchaseInternal(e);
        }

        public void OnPurchaseFailed(Product product, PurchaseFailureReason reason)
        {
            onPurchaseFailed?.Invoke(product, reason);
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
            if (CodelessIAPStoreListener.initializationComplete)
                UpdateText();
        }

        protected override void RemoveButtonToCodelessListener()
        {
            CodelessIAPStoreListener.RemoveButtonIfInitialized(this);
        }

        protected override bool IsARestoreButton() => buttonType == ButtonType.Restore;

        protected override Button GetPurchaseButton() => GetComponent<Button>();
    }
}
