// Copyright (c) Unbound Contributors. Licensed under the MIT License.
using System;

namespace UnityEngine.Localization.Settings
{
    [Serializable]
    public partial class PlayerPrefLocaleSelector : IInitialize, IStartupLocaleSelector
    {
        [SerializeField]
        private string m_PlayerPreferenceKey = "selected-locale";

        [NonSerialized]
        private LocalizationSettings m_RegisteredSettings;

        public string PlayerPreferenceKey
        {
            get => string.IsNullOrEmpty(m_PlayerPreferenceKey) ? "selected-locale" : m_PlayerPreferenceKey;
            set => m_PlayerPreferenceKey = value;
        }

        public PlayerPrefLocaleSelector() { }

        public Locale GetStartupLocale(ILocalesProvider availableLocales)
        {
            if (availableLocales == null)
                return null;
            string key = PlayerPreferenceKey;
            if (!PlayerPrefs.HasKey(key))
                return null;
            string code = PlayerPrefs.GetString(key, string.Empty);
            if (string.IsNullOrEmpty(code))
                return null;
            return availableLocales.GetLocale(new LocaleIdentifier(code));
        }

        public void PostInitialization(LocalizationSettings settings)
        {
            if (settings == null)
                return;
            if (m_RegisteredSettings != null)
                m_RegisteredSettings.OnSelectedLocaleChanged -= OnSelectedLocaleChanged;
            m_RegisteredSettings = settings;
            settings.OnSelectedLocaleChanged += OnSelectedLocaleChanged;

            var selected = settings.GetSelectedLocale();
            if (selected != null)
                SaveLocale(selected);
        }

        private void OnSelectedLocaleChanged(Locale locale)
        {
            if (locale != null)
                SaveLocale(locale);
        }

        private void SaveLocale(Locale locale)
        {
            if (locale != null && !string.IsNullOrEmpty(locale.Identifier.Code))
                PlayerPrefs.SetString(PlayerPreferenceKey, locale.Identifier.Code);
        }
    }
}
