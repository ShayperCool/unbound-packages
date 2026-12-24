// Clean-room Unbound implementation of Unity.Purchasing.AppleStub (MIT License)

namespace UnityEngine.Purchasing
{
    internal sealed class iOSStoreBindingsStub : INativeStore
    {
        public void Connect() { }
        public void FetchProducts(string json) { }
        public void Purchase(string productJson, string optionsJson) { }
        public void FinishTransaction(string productJSON, string transactionID) { }
        public void FetchExistingPurchases() { }
        public bool CheckEntitlement(string productJSON) => false;
    }
}
