// Copyright (c) Unbound Contributors. Licensed under the MIT License.

using System.Globalization;

namespace Unity.Services.Analytics.Internal
{
    internal static class Locale
    {
        public static string AnalyticsRegionLanguageCode()
        {
            string name = CultureInfo.CurrentCulture?.Name;
            return string.IsNullOrEmpty(name) ? "en_US" : name.Replace('-', '_');
        }
    }
}
