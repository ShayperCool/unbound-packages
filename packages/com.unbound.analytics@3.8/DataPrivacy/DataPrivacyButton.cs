// Copyright (c) Unbound Contributors. Licensed under the MIT License.

#if ENABLE_CLOUD_SERVICES_ANALYTICS
namespace UnityEngine.Analytics
{
    public class DataPrivacyButton : UnityEngine.UI.Button
    {
        private bool m_UrlOpened;

        protected DataPrivacyButton()
        {
        }

        protected override void Start()
        {
            base.Start();
            onClick.AddListener(OpenDataPrivacyUrl);
        }

        protected override void OnDestroy()
        {
            onClick.RemoveListener(OpenDataPrivacyUrl);
            base.OnDestroy();
        }

        private void OpenDataPrivacyUrl()
        {
            if (m_UrlOpened)
                return;

            m_UrlOpened = true;
            interactable = false;
            DataPrivacy.FetchPrivacyUrl(OnUrlReceived, OnFailure);
        }

        private void OnFailure(string reason)
        {
            m_UrlOpened = false;
            if (this != null)
                interactable = true;
        }

        private void OnUrlReceived(string url)
        {
            m_UrlOpened = false;
            if (!string.IsNullOrEmpty(url))
                Application.OpenURL(url);
            if (this != null)
                interactable = true;
        }
    }
}
#endif
