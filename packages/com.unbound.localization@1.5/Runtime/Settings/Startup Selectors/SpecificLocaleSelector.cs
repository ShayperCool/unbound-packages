// Copyright (c) Unbound Contributors. Licensed under the MIT License.
using System;

namespace UnityEngine.Localization.Settings
{
    [Serializable]
    public partial class SpecificLocaleSelector : IStartupLocaleSelector
    {
        [SerializeField]
        private LocaleIdentifier m_LocaleId;

        public LocaleIdentifier LocaleId
        {
            get => m_LocaleId;
            set => m_LocaleId = value;
        }

        public SpecificLocaleSelector() { }

        public Locale GetStartupLocale(ILocalesProvider availableLocales)
        {
            return availableLocales?.GetLocale(m_LocaleId);
        }
    }
}
