// Clean-room Unbound implementation of Unity.Purchasing.SecurityCore (MIT License)

using System;
using System.Runtime.CompilerServices;

[assembly: InternalsVisibleTo("Unity.Purchasing.Security")]
[assembly: InternalsVisibleTo("Unity.Purchasing.SecurityStub")]
[assembly: InternalsVisibleTo("Unity.Purchasing")]
[assembly: InternalsVisibleTo("Unity.Purchasing.Stores")]

namespace UnityEngine.Purchasing.Security
{
    public enum GooglePurchaseState
    {
        Purchased = 0,
        Cancelled = 1,
        Refunded = 2,
        Deferred = 4,
    }

    public interface IPurchaseReceipt
    {
        string transactionID { get; }
        string productID { get; }
        DateTime purchaseDate { get; }
    }

    public class IAPSecurityException : Exception
    {
        public IAPSecurityException() { }
        public IAPSecurityException(string message) : base(message) { }
    }

    public class InvalidSignatureException : IAPSecurityException
    {
        public InvalidSignatureException() { }
    }

    public class AppleInAppPurchaseReceipt : IPurchaseReceipt
    {
        public int quantity { get; internal set; }
        public string productID { get; internal set; }
        public string transactionID { get; internal set; }
        public string originalTransactionIdentifier { get; internal set; }
        public DateTime purchaseDate { get; internal set; }
        public DateTime originalPurchaseDate { get; internal set; }
        public DateTime subscriptionExpirationDate { get; internal set; }
        public DateTime cancellationDate { get; internal set; }
        public int isFreeTrial { get; internal set; }
        public int productType { get; internal set; }
        public int isIntroductoryPricePeriod { get; internal set; }

        public AppleInAppPurchaseReceipt() { }
    }

    public class AppleReceipt
    {
        public string bundleID { get; internal set; }
        public string appVersion { get; internal set; }
        public byte[] opaque { get; internal set; }
        public byte[] hash { get; internal set; }
        public string originalApplicationVersion { get; internal set; }
        public DateTime receiptCreationDate { get; internal set; }
        public DateTime expirationDate { get; internal set; }
        public AppleInAppPurchaseReceipt[] inAppPurchaseReceipts;

        public AppleReceipt() { }
    }

    public class GooglePlayReceipt : IPurchaseReceipt
    {
        public string productID { get; private set; }
        public string orderID { get; private set; }
        public string packageName { get; private set; }
        public string purchaseToken { get; private set; }
        public DateTime purchaseDate { get; private set; }
        public GooglePurchaseState purchaseState { get; private set; }
        public string transactionID => orderID;

        public GooglePlayReceipt(
            string productID,
            string orderID,
            string packageName,
            string purchaseToken,
            DateTime purchaseTime,
            GooglePurchaseState purchaseState)
        {
            this.productID = productID;
            this.orderID = orderID;
            this.packageName = packageName;
            this.purchaseToken = purchaseToken;
            this.purchaseDate = purchaseTime;
            this.purchaseState = purchaseState;
        }
    }
}
