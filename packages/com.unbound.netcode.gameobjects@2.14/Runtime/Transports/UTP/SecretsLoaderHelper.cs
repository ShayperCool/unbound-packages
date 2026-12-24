using UnityEngine;

namespace Unity.Netcode.Transports.UTP
{
    [HelpURL("https://docs.unity3d.com/Packages/com.unity.netcode.gameobjects@latest/?subfolder=/api/Unity.Netcode.Transports.UTP.SecretsLoaderHelper.html")]
    public class SecretsLoaderHelper : MonoBehaviour
    {
        [SerializeField] private string m_ServerCommonName;
        [SerializeField] private string m_ClientCAFilePath;
        [SerializeField] private string m_ClientCAOverride;
        [SerializeField] private string m_ServerCertificateFilePath;
        [SerializeField] private string m_ServerPrivateFilePath;

        public string ClientCA { get; set; }
        public string ClientCAFilePath
        {
            get => m_ClientCAFilePath;
            set => m_ClientCAFilePath = value;
        }
        public string ClientCAOverride
        {
            get => m_ClientCAOverride;
            set => m_ClientCAOverride = value;
        }
        public string ServerCertificate { get; set; }
        public string ServerCertificateFilePath
        {
            get => m_ServerCertificateFilePath;
            set => m_ServerCertificateFilePath = value;
        }
        public string ServerCommonName
        {
            get => m_ServerCommonName;
            set => m_ServerCommonName = value;
        }
        public string ServerPrivate { get; set; }
        public string ServerPrivateFilePath
        {
            get => m_ServerPrivateFilePath;
            set => m_ServerPrivateFilePath = value;
        }

        public SecretsLoaderHelper() { }
    }
}
