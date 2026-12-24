// Copyright (c) Unbound Contributors. Licensed under the MIT License.
using System;
using System.Collections.Generic;
using System.Globalization;

namespace UnityEngine.Localization.PropertyVariants.TrackedProperties
{
    [Serializable]
    public partial class TrackedProperty<TPrimitive> :
        ISerializationCallbackReceiver,
        IStringProperty,
        ITrackedPropertyRemoveVariant,
        ITrackedPropertyValue<TPrimitive>
    {
        [Serializable]
        internal partial class LocaleIdentifierValuePair
        {
            [SerializeField]
            public LocaleIdentifier localeIdentifier;

            [SerializeField]
            public TPrimitive value;
        }

        [SerializeField]
        private string m_PropertyPath;

        [SerializeField]
        private List<LocaleIdentifierValuePair> m_VariantData = new List<LocaleIdentifierValuePair>();

        [NonSerialized]
        private Dictionary<LocaleIdentifier, TPrimitive> m_Lookup;

        public string PropertyPath
        {
            get => m_PropertyPath;
            set => m_PropertyPath = value;
        }

        public TrackedProperty() { }

        private Dictionary<LocaleIdentifier, TPrimitive> EnsureLookup()
        {
            if (m_Lookup == null)
            {
                int cap = m_VariantData != null ? m_VariantData.Count : 0;
                m_Lookup = new Dictionary<LocaleIdentifier, TPrimitive>(cap);
                if (m_VariantData != null)
                {
                    for (int i = 0; i < m_VariantData.Count; i++)
                    {
                        var pair = m_VariantData[i];
                        if (pair != null && !string.IsNullOrEmpty(pair.localeIdentifier.Code))
                            m_Lookup[pair.localeIdentifier] = pair.value;
                    }
                }
            }
            return m_Lookup;
        }

        protected virtual string ConvertToString(TPrimitive value)
        {
            return value is IFormattable fmt
                ? fmt.ToString(null, CultureInfo.InvariantCulture)
                : (value != null ? value.ToString() : string.Empty);
        }

        protected virtual TPrimitive ConvertFromString(string value)
        {
            if (typeof(TPrimitive) == typeof(string))
                return (TPrimitive)(object)value;
            try
            {
                return (TPrimitive)Convert.ChangeType(value, typeof(TPrimitive), CultureInfo.InvariantCulture);
            }
            catch
            {
                return default;
            }
        }

        public bool HasVariant(LocaleIdentifier localeIdentifier) => EnsureLookup().ContainsKey(localeIdentifier);

        public bool GetValue(LocaleIdentifier localeIdentifier, out TPrimitive foundValue)
        {
            return EnsureLookup().TryGetValue(localeIdentifier, out foundValue);
        }

        public bool GetValue(LocaleIdentifier localeIdentifier, LocaleIdentifier fallback, out TPrimitive foundValue)
        {
            var lookup = EnsureLookup();
            if (lookup.TryGetValue(localeIdentifier, out foundValue))
                return true;
            if (!string.IsNullOrEmpty(fallback.Code) && lookup.TryGetValue(fallback, out foundValue))
                return true;
            foundValue = default;
            return false;
        }

        public void SetValue(LocaleIdentifier localeIdentifier, TPrimitive value)
        {
            EnsureLookup()[localeIdentifier] = value;
            if (m_VariantData == null)
                m_VariantData = new List<LocaleIdentifierValuePair>();
            for (int i = 0; i < m_VariantData.Count; i++)
            {
                if (m_VariantData[i] != null && m_VariantData[i].localeIdentifier == localeIdentifier)
                {
                    m_VariantData[i].value = value;
                    return;
                }
            }
            m_VariantData.Add(new LocaleIdentifierValuePair { localeIdentifier = localeIdentifier, value = value });
        }

        public void RemoveVariant(LocaleIdentifier localeIdentifier)
        {
            EnsureLookup().Remove(localeIdentifier);
            if (m_VariantData != null)
            {
                for (int i = m_VariantData.Count - 1; i >= 0; i--)
                {
                    if (m_VariantData[i] != null && m_VariantData[i].localeIdentifier == localeIdentifier)
                        m_VariantData.RemoveAt(i);
                }
            }
        }

        public string GetValueAsString(LocaleIdentifier localeIdentifier)
        {
            return GetValue(localeIdentifier, out var v) ? ConvertToString(v) : null;
        }

        public string GetValueAsString(LocaleIdentifier localeIdentifier, LocaleIdentifier fallback)
        {
            return GetValue(localeIdentifier, fallback, out var v) ? ConvertToString(v) : null;
        }

        public void SetValueFromString(LocaleIdentifier localeIdentifier, string stringValue)
        {
            SetValue(localeIdentifier, ConvertFromString(stringValue));
        }

        public void OnBeforeSerialize() { }

        public void OnAfterDeserialize()
        {
            m_Lookup = null;
        }

        public override string ToString() => $"{m_PropertyPath} ({EnsureLookup().Count} variants)";
    }
}
