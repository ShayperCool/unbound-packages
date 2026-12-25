// Clean-room Unbound implementation of UnityEngine.Purchasing.AppleMacosStub (MIT License)

using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;

[assembly: InternalsVisibleTo("UnityEngine.Purchasing.Stores")]

namespace UnityEngine.Purchasing
{
    internal class OSXStoreBindings : INativeAppleStore
    {
        private UnityPurchasingCallback m_Callback;
        private string m_ApplicationUsername;
        private string m_PromotionOrderJson = "[]";
        private readonly Dictionary<string, string> m_PromotionVisibility = new Dictionary<string, string>(StringComparer.Ordinal);

        public string appReceipt => string.Empty;
        public double appReceiptModificationDate => 0.0;
        public bool canMakePayments => true;
        public bool simulateAskToBuy { get; set; }

        public void SetUnityPurchasingCallback(UnityPurchasingCallback asyncCallback) => m_Callback = asyncCallback;
        public void RetrieveProducts(string json) => m_Callback?.Invoke("OnProductsRetrieved", "[]", string.Empty, string.Empty, string.Empty, false);
        public void Purchase(string productJSON, string developerPayload) => m_Callback?.Invoke("OnPurchaseFailed", productJSON ?? string.Empty, string.Empty, string.Empty, string.Empty, false);
        public void FinishTransaction(string productJSON, string transactionID) { }
        public void RestoreTransactions() => m_Callback?.Invoke("OnTransactionsRestoredSuccess", string.Empty, string.Empty, string.Empty, string.Empty, false);
        public void RefreshAppReceipt() => m_Callback?.Invoke("OnAppReceiptRefreshed", appReceipt, string.Empty, string.Empty, string.Empty, false);
        public void AddTransactionObserver() { }
        public void SetApplicationUsername(string applicationUsername) => m_ApplicationUsername = applicationUsername;
        public void FetchStorePromotionOrder() => m_Callback?.Invoke("OnFetchStorePromotionOrderSucceeded", m_PromotionOrderJson, string.Empty, string.Empty, string.Empty, false);
        public void SetStorePromotionOrder(string json) => m_PromotionOrderJson = json ?? "[]";
        public void FetchStorePromotionVisibility(string productId)
        {
            string vis = m_PromotionVisibility.TryGetValue(productId ?? string.Empty, out string v) ? v : "Default";
            m_Callback?.Invoke("OnFetchStorePromotionVisibilitySucceeded", vis, string.Empty, string.Empty, string.Empty, false);
        }
        public void SetStorePromotionVisibility(string productId, string visibility)
        {
            if (!string.IsNullOrEmpty(productId))
                m_PromotionVisibility[productId] = visibility ?? "Default";
        }
        public string GetTransactionReceiptForProductId(string productId) => string.Empty;
        public void InterceptPromotionalPurchases() { }
        public void ContinuePromotionalPurchases() { }
        public void PresentCodeRedemptionSheet() { }
    }
}
