// Clean-room Unbound implementation of UnityEngine.Purchasing.Apple (MIT License)

using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

[assembly: InternalsVisibleTo("UnityEngine.Purchasing.Stores")]

namespace UnityEngine.Purchasing
{
    internal class iOSStoreBindings : INativeAppleStore
    {
#if UNITY_IOS || UNITY_TVOS
        [DllImport("__Internal")] private static extern void unityPurchasingRetrieveProducts(string json);
        [DllImport("__Internal")] private static extern void unityPurchasingPurchase(string json, string developerPayload);
        [DllImport("__Internal")] private static extern void unityPurchasingFinishTransaction(string productJSON, string transactionID);
        [DllImport("__Internal")] private static extern void unityPurchasingRestoreTransactions();
        [DllImport("__Internal")] private static extern void unityPurchasingAddTransactionObserver();
        [DllImport("__Internal")] private static extern void unityPurchasingRefreshAppReceipt();
        [DllImport("__Internal")] private static extern void unityPurchasingSetApplicationUsername(string username);
        [DllImport("__Internal")] private static extern void setUnityPurchasingCallback(UnityPurchasingCallback asyncCallback);
        [DllImport("__Internal")] private static extern string getUnityPurchasingAppReceipt();
        [DllImport("__Internal")] private static extern double getUnityPurchasingAppReceiptModificationDate();
        [DllImport("__Internal")] private static extern bool getUnityPurchasingCanMakePayments();
        [DllImport("__Internal")] private static extern void setSimulateAskToBuyEnabled(bool enabled);
        [DllImport("__Internal")] private static extern bool getSimulateAskToBuyEnabled();
        [DllImport("__Internal")] private static extern void unityPurchasingFetchStorePromotionOrder();
        [DllImport("__Internal")] private static extern void unityPurchasingUpdateStorePromotionOrder(string json);
        [DllImport("__Internal")] private static extern void unityPurchasingFetchStorePromotionVisibility(string productId);
        [DllImport("__Internal")] private static extern void unityPurchasingUpdateStorePromotionVisibility(string productId, string visibility);
        [DllImport("__Internal")] private static extern string getUnityPurchasingTransactionReceiptForProductId(string productId);
        [DllImport("__Internal")] private static extern void unityPurchasingInterceptPromotionalPurchases();
        [DllImport("__Internal")] private static extern void unityPurchasingContinuePromotionalPurchases();
        [DllImport("__Internal")] private static extern void unityPurchasingPresentCodeRedemptionSheet();
#endif

        private UnityPurchasingCallback m_Callback;

        public void SetUnityPurchasingCallback(UnityPurchasingCallback asyncCallback)
        {
            m_Callback = asyncCallback;
#if UNITY_IOS || UNITY_TVOS
            setUnityPurchasingCallback(asyncCallback);
#endif
        }

        public string appReceipt
        {
            get
            {
#if UNITY_IOS || UNITY_TVOS
                return getUnityPurchasingAppReceipt();
#else
                return string.Empty;
#endif
            }
        }

        public double appReceiptModificationDate
        {
            get
            {
#if UNITY_IOS || UNITY_TVOS
                return getUnityPurchasingAppReceiptModificationDate();
#else
                return 0.0;
#endif
            }
        }

        public bool canMakePayments
        {
            get
            {
#if UNITY_IOS || UNITY_TVOS
                return getUnityPurchasingCanMakePayments();
#else
                return false;
#endif
            }
        }

        public bool simulateAskToBuy
        {
            get
            {
#if UNITY_IOS || UNITY_TVOS
                return getSimulateAskToBuyEnabled();
#else
                return false;
#endif
            }
            set
            {
#if UNITY_IOS || UNITY_TVOS
                setSimulateAskToBuyEnabled(value);
#endif
            }
        }

        public void RetrieveProducts(string json)
        {
#if UNITY_IOS || UNITY_TVOS
            unityPurchasingRetrieveProducts(json);
#endif
        }

        public void Purchase(string productJSON, string developerPayload)
        {
#if UNITY_IOS || UNITY_TVOS
            unityPurchasingPurchase(productJSON, developerPayload);
#endif
        }

        public void FinishTransaction(string productJSON, string transactionID)
        {
#if UNITY_IOS || UNITY_TVOS
            unityPurchasingFinishTransaction(productJSON, transactionID);
#endif
        }

        public void RestoreTransactions()
        {
#if UNITY_IOS || UNITY_TVOS
            unityPurchasingRestoreTransactions();
#endif
        }

        public void RefreshAppReceipt()
        {
#if UNITY_IOS || UNITY_TVOS
            unityPurchasingRefreshAppReceipt();
#endif
        }

        public void AddTransactionObserver()
        {
#if UNITY_IOS || UNITY_TVOS
            unityPurchasingAddTransactionObserver();
#endif
        }

        public void SetApplicationUsername(string applicationUsername)
        {
#if UNITY_IOS || UNITY_TVOS
            unityPurchasingSetApplicationUsername(applicationUsername);
#endif
        }

        public void FetchStorePromotionOrder()
        {
#if UNITY_IOS || UNITY_TVOS
            unityPurchasingFetchStorePromotionOrder();
#endif
        }

        public void SetStorePromotionOrder(string json)
        {
#if UNITY_IOS || UNITY_TVOS
            unityPurchasingUpdateStorePromotionOrder(json);
#endif
        }

        public void FetchStorePromotionVisibility(string productId)
        {
#if UNITY_IOS || UNITY_TVOS
            unityPurchasingFetchStorePromotionVisibility(productId);
#endif
        }

        public void SetStorePromotionVisibility(string productId, string visibility)
        {
#if UNITY_IOS || UNITY_TVOS
            unityPurchasingUpdateStorePromotionVisibility(productId, visibility);
#endif
        }

        public string GetTransactionReceiptForProductId(string productId)
        {
#if UNITY_IOS || UNITY_TVOS
            return getUnityPurchasingTransactionReceiptForProductId(productId);
#else
            return string.Empty;
#endif
        }

        public void InterceptPromotionalPurchases()
        {
#if UNITY_IOS || UNITY_TVOS
            unityPurchasingInterceptPromotionalPurchases();
#endif
        }

        public void ContinuePromotionalPurchases()
        {
#if UNITY_IOS || UNITY_TVOS
            unityPurchasingContinuePromotionalPurchases();
#endif
        }

        public void PresentCodeRedemptionSheet()
        {
#if UNITY_IOS || UNITY_TVOS
            unityPurchasingPresentCodeRedemptionSheet();
#endif
        }
    }
}
