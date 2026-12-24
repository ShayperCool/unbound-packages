// Clean-room Unbound implementation of legacy IAPButton (MIT License)

using System;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace UnityEngine.Purchasing
{
    [Obsolete("This API is deprecated. Please upgrade to the new APIs introduced in IAP v5. For more information, visit the IAP manual: https://docs.unity.com/ugs/en-us/manual/iap/manual/upgrade-to-iap-v5", false)]
    [AddComponentMenu("In-App Purchasing/IAP Button")]
    [HelpURL("https://docs.unity.com/ugs/en-us/manual/iap/manual/overview")]
    [RequireComponent(typeof(Button))]
    public class IAPButton : MonoBehaviour
    {
        public enum ButtonType
        {
            Purchase = 0,
            Restore = 1,
        }

        [Serializable]
        public class OnProductFetchedEvent : UnityEvent<Product> { }

        [Serializable]
        public class OnProductFetchFailedEvent : UnityEvent<ProductDefinition, string> { }

        [Serializable]
        public class OnPurchaseFetchedEvent : UnityEvent<Order> { }

        [Serializable]
        public class OnTransactionsRestoredEvent : UnityEvent<bool, string> { }

        [Serializable]
        public class OnOrderPendingEvent : UnityEvent<PendingOrder> { }

        [Serializable]
        public class OnOrderConfirmedEvent : UnityEvent<ConfirmedOrder> { }

        [Serializable]
        public class OnPurchaseFailedEvent : UnityEvent<FailedOrder> { }

        [Serializable]
        public class OnOrderDeferredEvent : UnityEvent<DeferredOrder> { }

        [HideInInspector]
        public string productId;

        [Tooltip("The type of this button, can be either a purchase or a restore button.")]
        public ButtonType buttonType;

        [Tooltip("Consume the product immediately after a successful purchase.")]
        public bool consumePurchase = true;

        [Tooltip("Event fired after fetching a product.")]
        public OnProductFetchedEvent onProductFetched;

        [Tooltip("Event fired after failing to fetch a product.")]
        public OnProductFetchFailedEvent onProductFetchFailed;

        [Tooltip("Event fired after fetching a purchase.")]
        public OnPurchaseFetchedEvent onPurchaseFetched;

        [Tooltip("Event fired after a restore transactions.")]
        public OnTransactionsRestoredEvent onTransactionsRestored;

        [Tooltip("Event fired after a pending order.")]
        public OnOrderPendingEvent onOrderPending;

        [Tooltip("Event fired after a confirmed order.")]
        public OnOrderConfirmedEvent onOrderConfirmed;

        [Tooltip("Event fired after a failed purchase of this product.")]
        public OnPurchaseFailedEvent onPurchaseFailed;

        [Tooltip("Event fired after the payment of a purchase was delayed or postponed for this product.")]
        public OnOrderDeferredEvent onOrderDeferred;

        [Tooltip("[Optional] Displays the localized title from the app store.")]
        public Text titleText;

        [Tooltip("[Optional] Displays the localized description from the app store.")]
        public Text descriptionText;

        [Tooltip("[Optional] Displays the localized price from the app store.")]
        public Text priceText;

        private Button m_Button;
        private bool m_Registered;

        public IAPButton() { }

        private void OnEnable()
        {
            m_Button = GetComponent<Button>();
            if (m_Button != null)
                m_Button.onClick.AddListener(HandleClick);

            if (!m_Registered && Application.isPlaying)
            {
                CodelessIAPStoreListener.TryAddLegacyButton(this);
                m_Registered = true;
            }
        }

        private void OnDisable()
        {
            if (m_Button != null)
                m_Button.onClick.RemoveListener(HandleClick);

            if (m_Registered)
            {
                CodelessIAPStoreListener.TryRemoveLegacyButton(this);
                m_Registered = false;
            }
        }

        private void OnDestroy()
        {
            if (m_Button != null)
                m_Button.onClick.RemoveListener(HandleClick);

            if (m_Registered)
            {
                CodelessIAPStoreListener.TryRemoveLegacyButton(this);
                m_Registered = false;
            }
        }

        private void HandleClick()
        {
            if (buttonType == ButtonType.Purchase)
            {
                if (!string.IsNullOrEmpty(productId))
                    CodelessIAPStoreListener.Instance.InitiatePurchase(productId);
            }
            else if (buttonType == ButtonType.Restore)
            {
                CodelessIAPStoreListener.Instance.RestoreTransactions((ok, err) => onTransactionsRestored?.Invoke(ok, err));
            }
        }

        public void OnProductFetched(Product product)
        {
            if (product?.metadata != null)
            {
                if (titleText != null) titleText.text = product.metadata.localizedTitle;
                if (descriptionText != null) descriptionText.text = product.metadata.localizedDescription;
                if (priceText != null) priceText.text = product.metadata.localizedPriceString;
            }
            onProductFetched?.Invoke(product);
        }

        public void OnProductFetchFailed(ProductDefinition product, string failureReason) => onProductFetchFailed?.Invoke(product, failureReason);
        public void OnPurchaseFetched(Order order) => onPurchaseFetched?.Invoke(order);
        public void OnOrderPending(PendingOrder order) => onOrderPending?.Invoke(order);
        public void OnOrderConfirmed(ConfirmedOrder order) => onOrderConfirmed?.Invoke(order);
        public void OnPurchaseFailed(FailedOrder failedOrder) => onPurchaseFailed?.Invoke(failedOrder);
        public void OnOrderDeferred(DeferredOrder deferredOrder) => onOrderDeferred?.Invoke(deferredOrder);
    }
}
