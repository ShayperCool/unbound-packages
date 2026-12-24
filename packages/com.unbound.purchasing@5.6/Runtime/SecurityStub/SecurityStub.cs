// Clean-room Unbound implementation of Unity.Purchasing.SecurityStub (MIT License)
// Complementary platform guard to Unity.Purchasing.Security per IAP 5.6 contract.

#if !((UNITY_ANDROID || UNITY_IOS || UNITY_TVOS || UNITY_VISIONOS || UNITY_STANDALONE_OSX) && !UNITY_EDITOR)

using System;

namespace UnityEngine.Purchasing.Security
{
    public class AppleReceiptParser
    {
        public AppleReceiptParser() { }

        public AppleReceipt Parse(byte[] receiptData)
        {
            throw new NotImplementedException("Receipt validation is only supported on Android, iOS, tvOS, visionOS, and macOS players.");
        }
    }

    [Obsolete("AppleValidator is a stub and does not perform any validation. Do not use this class. Use UnityEngine.Purchasing.Security.CrossPlatformValidator with a valid Apple certificate for receipt validation.", false)]
    public class AppleValidator
    {
        public AppleValidator(byte[] appleRootCertificate)
        {
            throw new NotImplementedException("Receipt validation is only supported on Android, iOS, tvOS, visionOS, and macOS players.");
        }

        public AppleReceipt Validate(byte[] receiptData)
        {
            throw new NotImplementedException("Receipt validation is only supported on Android, iOS, tvOS, visionOS, and macOS players.");
        }
    }

    public class CrossPlatformValidator
    {
        public CrossPlatformValidator(byte[] googlePublicKey, byte[] appleRootCert, string appBundleId)
        {
            throw new NotImplementedException("Receipt validation is only supported on Android, iOS, tvOS, visionOS, and macOS players.");
        }

        public CrossPlatformValidator(byte[] googlePublicKey, byte[] appleRootCert, string googleBundleId, string appleBundleId)
        {
            throw new NotImplementedException("Receipt validation is only supported on Android, iOS, tvOS, visionOS, and macOS players.");
        }

        public CrossPlatformValidator(byte[] googlePublicKey, string googleBundleId)
        {
            throw new NotImplementedException("Receipt validation is only supported on Android, iOS, tvOS, visionOS, and macOS players.");
        }

        public IPurchaseReceipt[] Validate(string unityIAPReceipt)
        {
            throw new NotImplementedException("Receipt validation is only supported on Android, iOS, tvOS, visionOS, and macOS players.");
        }
    }

    public static class Obfuscator
    {
        public static byte[] DeObfuscate(byte[] data, int[] order, int key)
        {
            throw new NotImplementedException("Obfuscator.DeObfuscate is only supported on Android, iOS, tvOS, visionOS, and macOS players.");
        }
    }
}

#endif
