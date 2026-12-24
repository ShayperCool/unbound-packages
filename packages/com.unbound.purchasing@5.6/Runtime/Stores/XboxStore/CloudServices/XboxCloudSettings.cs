// Clean-room Unbound implementation of Unity.Purchasing.Stores.XboxCloudServices (MIT License)

using UnityEngine;

namespace UnityEngine.Purchasing
{
    public class XboxCloudSettings : ScriptableObject
    {
        public const string k_AssetName = "XboxCloudSettings";

        [SerializeField]
        private bool m_EnablePurchaseValidation;

        [SerializeField]
        private string m_CloudCodeModuleName = string.Empty;

        [SerializeField]
        private string m_ServiceTicketFunctionName = string.Empty;

        [SerializeField]
        private string m_ValidatePurchaseFunctionName = string.Empty;

        public bool EnablePurchaseValidation => m_EnablePurchaseValidation;
        public string CloudCodeModuleName => m_CloudCodeModuleName;
        public string ServiceTicketFunctionName => m_ServiceTicketFunctionName;
        public string ValidatePurchaseFunctionName => m_ValidatePurchaseFunctionName;

        public XboxCloudSettings() { }
    }
}
