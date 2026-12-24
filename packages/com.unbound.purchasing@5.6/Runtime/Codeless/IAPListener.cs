// Clean-room Unbound implementation of IAPListener (MIT License)

using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.Serialization;

namespace UnityEngine.Purchasing
{
    [AddComponentMenu("In-App Purchasing/IAP Listener")]
    [HelpURL("https://docs.unity.com/ugs/en-us/manual/iap/manual/overview")]
    public class IAPListener : MonoBehaviour
    {
        [Serializable]
        public class OnProductsFetchedEvent : UnityEvent<List<Product>> { }

        [Serializable]
        public class OnProductsFetchFailedEvent : UnityEvent<ProductFetchFailed> { }

        [Serializable]
        public class OnPurchasesFetchedEvent : UnityEvent<Orders> { }

        [Serializable]
        public class OnPurchasesFetchFailureEvent : UnityEvent<PurchasesFetchFailureDescription> { }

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
        public class OnProductsFetchedLegacyEvent : UnityEvent<ProductCollection> { }

        [Obsolete]
        [Serializable]
        public class OnPurchaseCompletedLegacyEvent : UnityEvent<Product> { }

        [Obsolete]
        [Serializable]
        public class OnPurchaseFailedLegacyEvent : UnityEvent<Product, PurchaseFailureReason> { }

        [Obsolete]
        [Serializable]
        public class OnPurchaseDetailedFailedLegacyEvent : UnityEvent<Product, PurchaseFailureDescription> { }

        [Tooltip("Automatically confirm the transaction immediately after a successful purchase.")]
        public bool automaticallyConfirmTransaction = true;

        [Tooltip("Preserve this GameObject when a new scene is loaded.")]
        public bool dontDestroyOnLoad = true;

        [Tooltip("Event fired after fetching products.")]
        public OnProductsFetchedEvent onProductsFetched;

        [Tooltip("Event fired after failing to fetch products.")]
        public OnProductsFetchFailedEvent onProductsFetchFailed;

        [Tooltip("Event fired after fetching purchases.")]
        public OnPurchasesFetchedEvent onPurchasesFetched;

        [Tooltip("Event fired after failing to fetch purchases.")]
        public OnPurchasesFetchFailureEvent onPurchasesFetchFailure;

        [Tooltip("Event fired after updating a pending order.")]
        public OnOrderPendingEvent onOrderPending;

        [Tooltip("Event fired after updating a confirmed order.")]
        public OnOrderConfirmedEvent onOrderConfirmed;

        [Tooltip("Event fired after failing to purchase an order.")]
        public OnPurchaseFailedEvent onPurchaseFailed;

        [Tooltip("Event fired after the payment of a purchase was delayed or postponed.")]
        public OnOrderDeferredEvent onOrderDeferred;

        [Obsolete]
        [Header("Obsolete Events (for backward compatibility only)")]
        [FormerlySerializedAs("onProductsFetched")]
        [Tooltip("Event fired after a successful fetching the products from the store.")]
        public OnProductsFetchedLegacyEvent onProductsFetchedLegacy;

        [Obsolete]
        [FormerlySerializedAs("onPurchaseComplete")]
        [Tooltip("Event fired after a successful purchase of this product.")]
        public OnPurchaseCompletedLegacyEvent onPurchaseCompleteLegacy;

        [Obsolete]
        [FormerlySerializedAs("onPurchaseFailed")]
        [Tooltip("Event fired after failing to purchase an order.")]
        public OnPurchaseFailedLegacyEvent onPurchaseFailedLegacy;

        [Obsolete]
        [FormerlySerializedAs("onPurchaseDetailedFailedEvent")]
        [Tooltip("Event fired after failing to purchase an order.")]
        public OnPurchaseDetailedFailedLegacyEvent onPurchaseDetailedFailedLegacy;

        private bool m_Registered;

        public IAPListener() { }

        private void OnEnable()
        {
            if (dontDestroyOnLoad && Application.isPlaying)
                DontDestroyOnLoad(gameObject);

            if (!m_Registered && Application.isPlaying)
            {
                CodelessIAPStoreListener.TryAddListener(this);
                m_Registered = true;
            }
        }

        private void OnDisable()
        {
            if (m_Registered)
            {
                CodelessIAPStoreListener.TryRemoveListener(this);
                m_Registered = false;
            }
        }

        private void OnDestroy()
        {
            if (m_Registered)
            {
                CodelessIAPStoreListener.TryRemoveListener(this);
                m_Registered = false;
            }
        }

        public void OnProductsFetched(List<Product> products)
        {
            onProductsFetched?.Invoke(products);
#pragma warning disable 0618
            if (onProductsFetchedLegacy != null && products != null)
                onProductsFetchedLegacy.Invoke(new ProductCollection(products.ToArray()));
#pragma warning restore 0618
        }
        public void OnProductsFetchFailed(ProductFetchFailed productFetchFailed) => onProductsFetchFailed?.Invoke(productFetchFailed);
        public void OnPurchasesFetched(Orders orders) => onPurchasesFetched?.Invoke(orders);
        public void OnPurchasesFetchFailure(PurchasesFetchFailureDescription purchasesFetchFailureDescription) => onPurchasesFetchFailure?.Invoke(purchasesFetchFailureDescription);

        public void OnOrderPending(PendingOrder pendingOrder)
        {
            onOrderPending?.Invoke(pendingOrder);
#pragma warning disable 0618
            var items = pendingOrder?.CartOrdered?.Items();
            if (items != null && items.Count > 0 && items[0]?.Product != null)
                onPurchaseCompleteLegacy?.Invoke(items[0].Product);
#pragma warning restore 0618
        }

        public void OnOrderConfirmed(ConfirmedOrder confirmedOrder) => onOrderConfirmed?.Invoke(confirmedOrder);

        public void OnPurchaseFailed(FailedOrder failedOrder)
        {
            onPurchaseFailed?.Invoke(failedOrder);
#pragma warning disable 0618
            var items = failedOrder?.CartOrdered?.Items();
            CartItem item = items != null && items.Count > 0 ? items[0] : null;
            onPurchaseFailedLegacy?.Invoke(item?.Product, failedOrder?.FailureReason ?? PurchaseFailureReason.Unknown);
            onPurchaseDetailedFailedLegacy?.Invoke(item?.Product, new PurchaseFailureDescription(item, failedOrder?.FailureReason ?? PurchaseFailureReason.Unknown, failedOrder?.Details));
#pragma warning restore 0618
        }

        public void OnOrderDeferred(DeferredOrder deferredOrder) => onOrderDeferred?.Invoke(deferredOrder);
    }
}
