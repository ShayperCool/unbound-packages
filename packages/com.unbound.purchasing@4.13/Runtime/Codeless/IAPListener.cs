// Clean-room Unbound implementation of IAPListener (MIT License)

using System;
using UnityEngine.Events;
using UnityEngine.Purchasing.Extension;

namespace UnityEngine.Purchasing
{
    [AddComponentMenu("In-App Purchasing/IAP Listener")]
    [HelpURL("https://docs.unity3d.com/Packages/com.unity.purchasing@4.13/manual/IAPListener.html")]
    public class IAPListener : MonoBehaviour
    {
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
        public class OnPurchaseDetailedFailedEvent : UnityEvent<Product, PurchaseFailureDescription>
        {
            public OnPurchaseDetailedFailedEvent() { }
        }

        [Serializable]
        public class OnProductsFetchedEvent : UnityEvent<ProductCollection>
        {
            public OnProductsFetchedEvent() { }
        }

        [Tooltip("Consume successful purchases immediately.")]
        public bool consumePurchase = true;

        [Tooltip("Preserve this GameObject when a new scene is loaded.")]
        public bool dontDestroyOnLoad = true;

        [Tooltip("Event fired after fetching the products from the store.")]
        public OnProductsFetchedEvent onProductsFetched = new OnProductsFetchedEvent();

        [Tooltip("Event fired after a successful purchase of any product.")]
        public OnPurchaseCompletedEvent onPurchaseComplete = new OnPurchaseCompletedEvent();

        [Tooltip("Event fired after a failed purchase of any product.")]
        public OnPurchaseFailedEvent onPurchaseFailed = new OnPurchaseFailedEvent();

        [Tooltip("Event fired after a failed purchase of any product with detailed failure description.")]
        public OnPurchaseDetailedFailedEvent onPurchaseDetailedFailedEvent = new OnPurchaseDetailedFailedEvent();

        private bool m_Registered;

        public IAPListener() { }

        private void OnEnable()
        {
            if (dontDestroyOnLoad && Application.isPlaying && transform.parent == null)
                DontDestroyOnLoad(gameObject);

            if (!m_Registered)
            {
                CodelessIAPStoreListener.Instance.AddListener(this);
                m_Registered = true;
            }
        }

        private void OnDisable()
        {
            if (m_Registered)
            {
                CodelessIAPStoreListener.RemoveListenerIfInitialized(this);
                m_Registered = false;
            }
        }

        private void OnDestroy()
        {
            if (m_Registered)
            {
                CodelessIAPStoreListener.RemoveListenerIfInitialized(this);
                m_Registered = false;
            }
        }

        public PurchaseProcessingResult ProcessPurchase(PurchaseEventArgs e)
        {
            if (e != null && e.purchasedProduct != null)
                onPurchaseComplete?.Invoke(e.purchasedProduct);
            return consumePurchase ? PurchaseProcessingResult.Complete : PurchaseProcessingResult.Pending;
        }

        public void OnPurchaseFailed(Product product, PurchaseFailureReason reason)
        {
            onPurchaseFailed?.Invoke(product, reason);
        }

        public void OnPurchaseFailed(Product product, PurchaseFailureDescription description)
        {
            onPurchaseDetailedFailedEvent?.Invoke(product, description);
        }
    }
}
