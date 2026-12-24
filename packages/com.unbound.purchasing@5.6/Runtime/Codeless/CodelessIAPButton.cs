// Clean-room Unbound implementation of CodelessIAPButton (MIT License)

using System;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.Serialization;
using UnityEngine.UI;

namespace UnityEngine.Purchasing
{
    public enum CodelessButtonType
    {
        Purchase = 0,
        Restore = 1,
    }

    [AddComponentMenu("In-App Purchasing/IAP Button")]
    [HelpURL("https://docs.unity.com/ugs/en-us/manual/iap/manual/overview")]
    public class CodelessIAPButton : MonoBehaviour
    {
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

        [Obsolete]
        [Serializable]
        public class OnPurchaseCompletedLegacyEvent : UnityEvent<Product> { }

        [Obsolete]
        [Serializable]
        public class OnPurchaseFailedLegacyEvent : UnityEvent<Product, PurchaseFailureDescription> { }

        [HideInInspector]
        public string productId;

        [Tooltip("The type of this button, can be either a purchase or a restore button.")]
        public CodelessButtonType buttonType;

        [FormerlySerializedAs("consumePurchase")]
        [Tooltip("Automatically confirm the transaction immediately after a successful purchase.")]
        public bool automaticallyConfirmTransaction = true;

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

        [Obsolete]
        [Header("Obsolete Events (for backward compatibility only)")]
        [FormerlySerializedAs("onPurchaseComplete")]
        [Tooltip("Event fired after a successful purchase of this product.")]
        public OnPurchaseCompletedLegacyEvent onPurchaseCompleteLegacy;

        [Obsolete]
        [FormerlySerializedAs("onPurchaseFailed")]
        [Tooltip("Event fired after failing to purchase an order.")]
        public OnPurchaseFailedLegacyEvent onPurchaseFailedLegacy;

        [Tooltip("Button that triggers purchase.")]
        public Button button;

        private bool m_Registered;

        public CodelessIAPButton() { }

        private void OnEnable()
        {
            if (button != null)
                button.onClick.AddListener(HandleClick);

            if (!m_Registered && Application.isPlaying)
            {
                CodelessIAPStoreListener.TryAddButton(this);
                m_Registered = true;
            }
        }

        private void OnDisable()
        {
            if (button != null)
                button.onClick.RemoveListener(HandleClick);

            if (m_Registered)
            {
                CodelessIAPStoreListener.TryRemoveButton(this);
                m_Registered = false;
            }
        }

        private void OnDestroy()
        {
            if (button != null)
                button.onClick.RemoveListener(HandleClick);

            if (m_Registered)
            {
                CodelessIAPStoreListener.TryRemoveButton(this);
                m_Registered = false;
            }
        }

        private void HandleClick()
        {
            if (buttonType == CodelessButtonType.Purchase)
            {
                if (!string.IsNullOrEmpty(productId))
                    CodelessIAPStoreListener.Instance.InitiatePurchase(productId);
            }
            else if (buttonType == CodelessButtonType.Restore)
            {
                CodelessIAPStoreListener.Instance.RestoreTransactions(OnTransactionsRestored);
            }
        }

        public void OnProductFetched(Product product) => onProductFetched?.Invoke(product);
        public void OnProductFetchFailed(ProductDefinition product, string failureReason) => onProductFetchFailed?.Invoke(product, failureReason);
        public void OnPurchaseFetched(Order order) => onPurchaseFetched?.Invoke(order);
        public void OnTransactionsRestored(bool success, string error) => onTransactionsRestored?.Invoke(success, error);

        public void OnOrderPending(PendingOrder order)
        {
            onOrderPending?.Invoke(order);
#pragma warning disable 0618
            var items = order?.CartOrdered?.Items();
            if (items != null && items.Count > 0 && items[0]?.Product != null)
                onPurchaseCompleteLegacy?.Invoke(items[0].Product);
#pragma warning restore 0618
        }

        public void OnOrderConfirmed(ConfirmedOrder order) => onOrderConfirmed?.Invoke(order);

        public void OnPurchaseFailed(FailedOrder failedOrder)
        {
            onPurchaseFailed?.Invoke(failedOrder);
#pragma warning disable 0618
            var items = failedOrder?.CartOrdered?.Items();
            CartItem item = items != null && items.Count > 0 ? items[0] : null;
            onPurchaseFailedLegacy?.Invoke(item?.Product, new PurchaseFailureDescription(item, failedOrder?.FailureReason ?? PurchaseFailureReason.Unknown, failedOrder?.Details));
#pragma warning restore 0618
        }

        public void OnOrderDeferred(DeferredOrder deferredOrder) => onOrderDeferred?.Invoke(deferredOrder);
    }
}
