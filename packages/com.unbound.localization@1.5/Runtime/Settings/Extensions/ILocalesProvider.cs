// Copyright (c) Unbound Contributors. Licensed under the MIT License.
#pragma warning disable CS0067, CS0108, CS0109, CS0114, CS0169, CS0414, CS0618, CS0649, CS0659, CS0660, CS0661, CS1591
namespace UnityEngine.Localization.Settings
{
    public partial interface ILocalesProvider
    {
        global::System.Collections.Generic.List<global::UnityEngine.Localization.Locale> Locales { get; }
        void AddLocale(global::UnityEngine.Localization.Locale locale);
        global::UnityEngine.Localization.Locale GetLocale(global::UnityEngine.Localization.LocaleIdentifier id);
        bool RemoveLocale(global::UnityEngine.Localization.Locale locale);
    }

}
