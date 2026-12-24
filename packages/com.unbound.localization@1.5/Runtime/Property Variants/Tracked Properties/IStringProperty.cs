// Copyright (c) Unbound Contributors. Licensed under the MIT License.
#pragma warning disable CS0067, CS0108, CS0109, CS0114, CS0169, CS0414, CS0618, CS0649, CS0659, CS0660, CS0661, CS1591
namespace UnityEngine.Localization.PropertyVariants.TrackedProperties
{
    public partial interface IStringProperty : global::UnityEngine.Localization.PropertyVariants.TrackedProperties.ITrackedProperty
    {
        string GetValueAsString(global::UnityEngine.Localization.LocaleIdentifier localeIdentifier);
        string GetValueAsString(global::UnityEngine.Localization.LocaleIdentifier localeIdentifier, global::UnityEngine.Localization.LocaleIdentifier fallback);
        void SetValueFromString(global::UnityEngine.Localization.LocaleIdentifier localeIdentifier, string value);
    }

}
