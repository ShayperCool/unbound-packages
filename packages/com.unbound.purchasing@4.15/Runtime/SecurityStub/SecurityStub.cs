// Clean-room Unbound implementation of UnityEngine.Purchasing.SecurityStub (MIT License)
// Active on Editor / desktop / non-mobile platforms where Security is excluded by asmdef.

using System;

namespace UnityEngine.Purchasing.Security
{
    public enum GooglePurchaseState
    {
        Purchased = 0,
        Cancelled = 1,
        Refunded = 2,
        Deferred = 4,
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
            throw new NotImplementedException("GooglePlayReceipt validation is only supported on Android, iOS, macOS, and tvOS player targets.");
        }
    }

    public class AppleReceiptParser
    {
        public AppleReceiptParser() { }

        public AppleReceipt Parse(byte[] receiptData)
        {
            throw new NotImplementedException("AppleReceiptParser is only supported on Android, iOS, macOS, and tvOS player targets.");
        }
    }

    public class AppleValidator
    {
        public AppleValidator(byte[] appleRootCertificate)
        {
            throw new NotImplementedException("AppleValidator is only supported on Android, iOS, macOS, and tvOS player targets.");
        }

        public AppleReceipt Validate(byte[] receiptData)
        {
            throw new NotImplementedException("AppleValidator is only supported on Android, iOS, macOS, and tvOS player targets.");
        }
    }

    public class CrossPlatformValidator
    {
        public CrossPlatformValidator(byte[] googlePublicKey, byte[] appleRootCert, string appBundleId)
        {
            throw new NotImplementedException("CrossPlatformValidator is only supported on Android, iOS, macOS, and tvOS player targets.");
        }

        public CrossPlatformValidator(byte[] googlePublicKey, byte[] appleRootCert, string googleBundleId, string appleBundleId)
        {
            throw new NotImplementedException("CrossPlatformValidator is only supported on Android, iOS, macOS, and tvOS player targets.");
        }

        public IPurchaseReceipt[] Validate(string unityIAPReceipt)
        {
            throw new NotImplementedException("CrossPlatformValidator is only supported on Android, iOS, macOS, and tvOS player targets.");
        }
    }

    public static class Obfuscator
    {
        public static byte[] DeObfuscate(byte[] data, int[] order, int key)
        {
            throw new NotImplementedException("Obfuscator.DeObfuscate is only supported on Android, iOS, macOS, and tvOS player targets.");
        }
    }
}
