// Clean-room Unbound implementation of Unity.Purchasing.Apple (MIT License)
// Compiles and links cleanly on iOS/tvOS/visionOS AOT builds without dangling __Internal P/Invoke symbols;
// a native StoreKit 2/1 bridge plugin can plug in via AppleNativeBindingsRegistry.Register().

using System;
using System.Runtime.CompilerServices;

[assembly: InternalsVisibleTo("Unity.Purchasing.Stores")]

namespace UnityEngine.Purchasing
{
    internal interface IAppleNativeStoreBindings : INativeStore
    {
        bool IsNativePluginAvailable { get; }
        string appReceipt { get; }
        bool canMakePayments { get; }
        bool simulateAskToBuy { get; set; }
        void RestoreTransactions();
        void RefreshAppReceipt();
        void PresentCodeRedemptionSheet();
    }

    internal static class AppleNativeBindingsRegistry
    {
        private static IAppleNativeStoreBindings s_CustomBindings;

        internal static void Register(IAppleNativeStoreBindings bindings)
        {
            s_CustomBindings = bindings;
        }

        internal static IAppleNativeStoreBindings GetOrDefault()
        {
            return s_CustomBindings ?? new iOSStoreBindings();
        }
    }

    internal sealed class iOSStoreBindings : IAppleNativeStoreBindings
    {
        public bool IsNativePluginAvailable => false;
        public string appReceipt => string.Empty;
        public bool canMakePayments => false;
        public bool simulateAskToBuy { get; set; }

        public void Connect() { }
        public void FetchProducts(string json) { }
        public void Purchase(string productJson, string optionsJson) { }
        public void FinishTransaction(string productJSON, string transactionID) { }
        public void FetchExistingPurchases() { }
        public bool CheckEntitlement(string productJSON) => false;
        public void RestoreTransactions() { }
        public void RefreshAppReceipt() { }
        public void PresentCodeRedemptionSheet() { }
    }
}
