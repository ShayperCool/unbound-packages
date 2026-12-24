// Clean-room Unbound implementation of UnityEngine.Purchasing.AppleCore (MIT License)

using System.Runtime.CompilerServices;

[assembly: InternalsVisibleTo("UnityEngine.Purchasing.Stores")]
[assembly: InternalsVisibleTo("UnityEngine.Purchasing.Apple")]
[assembly: InternalsVisibleTo("UnityEngine.Purchasing.AppleStub")]
[assembly: InternalsVisibleTo("UnityEngine.Purchasing.AppleMacos")]
[assembly: InternalsVisibleTo("UnityEngine.Purchasing.AppleMacosStub")]

namespace UnityEngine.Purchasing
{
    internal delegate void UnityPurchasingCallback(string subject, string payload, string receipt, string transactionId, string originalTransactionId, bool isRestored);

    internal interface INativeAppleStore : INativeStore
    {
        void SetUnityPurchasingCallback(UnityPurchasingCallback AsyncCallback);
        void RestoreTransactions();
        void RefreshAppReceipt();
        void AddTransactionObserver();
        void SetApplicationUsername(string applicationUsername);
        string appReceipt { get; }
        double appReceiptModificationDate { get; }
        bool canMakePayments { get; }
        bool simulateAskToBuy { get; set; }
        void FetchStorePromotionOrder();
        void SetStorePromotionOrder(string json);
        void FetchStorePromotionVisibility(string productId);
        void SetStorePromotionVisibility(string productId, string visibility);
        string GetTransactionReceiptForProductId(string productId);
        void InterceptPromotionalPurchases();
        void ContinuePromotionalPurchases();
        void PresentCodeRedemptionSheet();
    }
}
