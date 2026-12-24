// Copyright (c) Unbound Contributors. Licensed under the MIT License.
#pragma warning disable CS0067, CS0108, CS0109, CS0114, CS0169, CS0414, CS0618, CS0649, CS0659, CS0660, CS0661, CS1591
namespace UnityEditor.Localization.Plugins.Google
{
    [global::System.Serializable]
    public partial class SheetsServiceProvider : global::UnityEngine.ScriptableObject, global::UnityEditor.Localization.Plugins.Google.IGoogleSheetsService, global::UnityEngine.ISerializationCallbackReceiver
    {
        [global::UnityEngine.SerializeField]
        private string m_ApiKey;
        [global::UnityEngine.SerializeField]
        private string m_ClientId;
        [global::UnityEngine.SerializeField]
        private string m_ClientSecret;
        [global::UnityEngine.SerializeField]
        private global::UnityEditor.Localization.Plugins.Google.AuthenticationType m_AuthenticationType;
        [global::UnityEngine.SerializeField]
        private string m_ApplicationName;
        [global::UnityEngine.SerializeField]
        private global::UnityEditor.Localization.Plugins.Google.NewSheetProperties m_NewSheetProperties;
        public string ApiKey { get => default; }
        public string ApplicationName { get; set; }
        public global::UnityEditor.Localization.Plugins.Google.AuthenticationType Authentication { get => default; }
        public string ClientId { get => default; }
        public string ClientSecret { get => default; }
        public global::Google.Apis.Util.Store.IDataStore DataStore { get; set; }
        public global::UnityEditor.Localization.Plugins.Google.NewSheetProperties NewSheetProperties { get; set; }
        public virtual global::Google.Apis.Sheets.v4.SheetsService Service { get => default; }
        public SheetsServiceProvider() {}
        public void AuthoizeOAuth() {  }
        public global::System.Threading.Tasks.Task<global::Google.Apis.Auth.OAuth2.UserCredential> AuthorizeOAuthAsync(global::System.Threading.CancellationToken cancellationToken) { return default; }
        public global::Google.Apis.Auth.OAuth2.UserCredential AuthorizeOAuth() { return default; }
        public void SetApiKey(string apiKey) {  }
        public void SetOAuthCredentials(string credentialsJson) {  }
        public void SetOAuthCredentials(string clientId, string clientSecret) {  }
        public void SetOAuthCrendtials(string credentialsJson) {  }
        public void SetOAuthCrendtials(string clientId, string clientSecret) {  }
        void UnityEngine.ISerializationCallbackReceiver.OnAfterDeserialize() {  }
        void UnityEngine.ISerializationCallbackReceiver.OnBeforeSerialize() {  }
    }

}
