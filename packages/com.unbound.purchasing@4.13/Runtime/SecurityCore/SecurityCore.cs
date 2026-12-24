// Clean-room Unbound implementation of UnityEngine.Purchasing.SecurityCore (MIT License)

using System;
using System.Runtime.CompilerServices;

[assembly: InternalsVisibleTo("UnityEngine.Purchasing.Security")]
[assembly: InternalsVisibleTo("UnityEngine.Purchasing.SecurityStub")]
[assembly: InternalsVisibleTo("UnityEngine.Purchasing.Stores")]
[assembly: InternalsVisibleTo("UnityEditor.Purchasing")]

namespace UnityEngine.Purchasing.Security
{
    public interface IPurchaseReceipt
    {
        string transactionID { get; }
        string productID { get; }
        DateTime purchaseDate { get; }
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

    public class IAPSecurityException : Exception
    {
        public IAPSecurityException() { }

        public IAPSecurityException(string message) : base(message) { }
    }

    public class InvalidSignatureException : IAPSecurityException
    {
        public InvalidSignatureException() { }
    }
}
