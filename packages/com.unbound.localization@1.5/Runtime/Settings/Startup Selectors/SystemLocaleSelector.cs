// Copyright (c) Unbound Contributors. Licensed under the MIT License.
using System;
using System.Globalization;

namespace UnityEngine.Localization.Settings
{
    [Serializable]
    public partial class SystemLocaleSelector : IStartupLocaleSelector
    {
        public SystemLocaleSelector() { }

        protected virtual SystemLanguage GetApplicationSystemLanguage() => Application.systemLanguage;

        protected virtual CultureInfo GetSystemCulture() => CultureInfo.CurrentCulture;

        public Locale GetStartupLocale(ILocalesProvider availableLocales)
        {
            if (availableLocales == null)
                return null;

            var culture = GetSystemCulture();
            if (culture != null && !string.IsNullOrEmpty(culture.Name))
            {
                var locale = availableLocales.GetLocale(new LocaleIdentifier(culture));
                if (locale != null)
                    return locale;
            }

            var lang = GetApplicationSystemLanguage();
            return availableLocales.GetLocale(new LocaleIdentifier(lang));
        }
    }
}
