// Clean-room Unbound implementation of UnityEngine.Purchasing.AppleMacos (MIT License)

using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

[assembly: InternalsVisibleTo("UnityEngine.Purchasing.Stores")]

namespace UnityEngine.Purchasing
{
    internal class OSXStoreBindings : INativeAppleStore
    {
#if UNITY_STANDALONE_OSX
        [DllImport("unitypurchasing")] private static extern void unityPurchasingRetrieveProducts(string json);
        [DllImport("unitypurchasing")] private static extern void unityPurchasingPurchase(string json, string developerPayload);
        [DllImport("unitypurchasing")] private static extern void unityPurchasingFinishTransaction(string productJSON, string transactionID);
        [DllImport("unitypurchasing")] private static extern void unityPurchasingRestoreTransactions();
        [DllImport("unitypurchasing")] private static extern void unityPurchasingAddTransactionObserver();
        [DllImport("unitypurchasing")] private static extern void unityPurchasingRefreshAppReceipt();
        [DllImport("unitypurchasing")] private static extern void unityPurchasingSetApplicationUsername(string username);
        [DllImport("unitypurchasing")] private static extern void setUnityPurchasingCallback(UnityPurchasingCallback asyncCallback);
        [DllImport("unitypurchasing")] private static extern string getUnityPurchasingAppReceipt();
        [DllImport("unitypurchasing")] private static extern double getUnityPurchasingAppReceiptModificationDate();
        [DllImport("unitypurchasing")] private static extern bool getUnityPurchasingCanMakePayments();
        [DllImport("unitypurchasing")] private static extern void setSimulateAskToBuyEnabled(bool enabled);
        [DllImport("unitypurchasing")] private static extern bool getSimulateAskToBuyEnabled();
        [DllImport("unitypurchasing")] private static extern void unityPurchasingFetchStorePromotionOrder();
        [DllImport("unitypurchasing")] private static extern void unityPurchasingUpdateStorePromotionOrder(string json);
        [DllImport("unitypurchasing")] private static extern void unityPurchasingFetchStorePromotionVisibility(string productId);
        [DllImport("unitypurchasing")] private static extern void unityPurchasingUpdateStorePromotionVisibility(string productId, string visibility);
        [DllImport("unitypurchasing")] private static extern string getUnityPurchasingTransactionReceiptForProductId(string productId);
        [DllImport("unitypurchasing")] private static extern void unityPurchasingInterceptPromotionalPurchases();
        [DllImport("unitypurchasing")] private static extern void unityPurchasingContinuePromotionalPurchases();
        [DllImport("unitypurchasing")] private static extern void unityPurchasingPresentCodeRedemptionSheet();
#endif

        private UnityPurchasingCallback m_Callback;

        public void SetUnityPurchasingCallback(UnityPurchasingCallback asyncCallback)
        {
            m_Callback = asyncCallback;
#if UNITY_STANDALONE_OSX
            setUnityPurchasingCallback(asyncCallback);
#endif
        }

        public string appReceipt
        {
            get
            {
#if UNITY_STANDALONE_OSX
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
#if UNITY_STANDALONE_OSX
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
#if UNITY_STANDALONE_OSX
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
#if UNITY_STANDALONE_OSX
                return getSimulateAskToBuyEnabled();
#else
                return false;
#endif
            }
            set
            {
#if UNITY_STANDALONE_OSX
                setSimulateAskToBuyEnabled(value);
#endif
            }
        }

        public void RetrieveProducts(string json)
        {
#if UNITY_STANDALONE_OSX
            unityPurchasingRetrieveProducts(json);
#endif
        }

        public void Purchase(string productJSON, string developerPayload)
        {
#if UNITY_STANDALONE_OSX
            unityPurchasingPurchase(productJSON, developerPayload);
#endif
        }

        public void FinishTransaction(string productJSON, string transactionID)
        {
#if UNITY_STANDALONE_OSX
            unityPurchasingFinishTransaction(productJSON, transactionID);
#endif
        }

        public void RestoreTransactions()
        {
#if UNITY_STANDALONE_OSX
            unityPurchasingRestoreTransactions();
#endif
        }

        public void RefreshAppReceipt()
        {
#if UNITY_STANDALONE_OSX
            unityPurchasingRefreshAppReceipt();
#endif
        }

        public void AddTransactionObserver()
        {
#if UNITY_STANDALONE_OSX
            unityPurchasingAddTransactionObserver();
#endif
        }

        public void SetApplicationUsername(string applicationUsername)
        {
#if UNITY_STANDALONE_OSX
            unityPurchasingSetApplicationUsername(applicationUsername);
#endif
        }

        public void FetchStorePromotionOrder()
        {
#if UNITY_STANDALONE_OSX
            unityPurchasingFetchStorePromotionOrder();
#endif
        }

        public void SetStorePromotionOrder(string json)
        {
#if UNITY_STANDALONE_OSX
            unityPurchasingUpdateStorePromotionOrder(json);
#endif
        }

        public void FetchStorePromotionVisibility(string productId)
        {
#if UNITY_STANDALONE_OSX
            unityPurchasingFetchStorePromotionVisibility(productId);
#endif
        }

        public void SetStorePromotionVisibility(string productId, string visibility)
        {
#if UNITY_STANDALONE_OSX
            unityPurchasingUpdateStorePromotionVisibility(productId, visibility);
#endif
        }

        public string GetTransactionReceiptForProductId(string productId)
        {
#if UNITY_STANDALONE_OSX
            return getUnityPurchasingTransactionReceiptForProductId(productId);
#else
            return string.Empty;
#endif
        }

        public void InterceptPromotionalPurchases()
        {
#if UNITY_STANDALONE_OSX
            unityPurchasingInterceptPromotionalPurchases();
#endif
        }

        public void ContinuePromotionalPurchases()
        {
#if UNITY_STANDALONE_OSX
            unityPurchasingContinuePromotionalPurchases();
#endif
        }

        public void PresentCodeRedemptionSheet()
        {
#if UNITY_STANDALONE_OSX
            unityPurchasingPresentCodeRedemptionSheet();
#endif
        }
    }
}
