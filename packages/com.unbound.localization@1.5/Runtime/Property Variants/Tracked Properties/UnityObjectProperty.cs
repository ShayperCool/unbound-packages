// Copyright (c) Unbound Contributors. Licensed under the MIT License.
using System;
using System.Collections.Generic;

namespace UnityEngine.Localization.PropertyVariants.TrackedProperties
{
    [Serializable]
    public partial class UnityObjectProperty : ISerializationCallbackReceiver, ITrackedPropertyValue<Object>
    {
        [Serializable]
        internal partial class LocaleIdentifierValuePair
        {
            public LocaleIdentifier localeIdentifier;

            public LazyLoadReference<Object> value;
        }

        [SerializeField]
        private string m_PropertyPath;

        [SerializeField]
        private string m_TypeString;

        [SerializeField]
        private List<LocaleIdentifierValuePair> m_VariantData = new List<LocaleIdentifierValuePair>();

        [NonSerialized]
        private Dictionary<LocaleIdentifier, Object> m_Lookup;

        [NonSerialized]
        private Type m_PropertyType;

        public string PropertyPath
        {
            get => m_PropertyPath;
            set => m_PropertyPath = value;
        }

        public Type PropertyType
        {
            get
            {
                if (m_PropertyType == null && !string.IsNullOrEmpty(m_TypeString))
                    m_PropertyType = Type.GetType(m_TypeString);
                return m_PropertyType;
            }
            set
            {
                m_PropertyType = value;
                m_TypeString = value != null ? value.AssemblyQualifiedName : string.Empty;
            }
        }

        public UnityObjectProperty() { }

        private Dictionary<LocaleIdentifier, Object> EnsureLookup()
        {
            if (m_Lookup == null)
            {
                int cap = m_VariantData != null ? m_VariantData.Count : 0;
                m_Lookup = new Dictionary<LocaleIdentifier, Object>(cap);
                if (m_VariantData != null)
                {
                    for (int i = 0; i < m_VariantData.Count; i++)
                    {
                        var pair = m_VariantData[i];
                        if (pair != null && !string.IsNullOrEmpty(pair.localeIdentifier.Code))
                            m_Lookup[pair.localeIdentifier] = pair.value.isSet ? pair.value.asset : null;
                    }
                }
            }
            return m_Lookup;
        }

        public bool HasVariant(LocaleIdentifier localeIdentifier) => EnsureLookup().ContainsKey(localeIdentifier);

        public bool GetValue(LocaleIdentifier localeIdentifier, out Object foundValue)
        {
            return EnsureLookup().TryGetValue(localeIdentifier, out foundValue);
        }

        public bool GetValue(LocaleIdentifier localeIdentifier, LocaleIdentifier fallback, out Object foundValue)
        {
            var lookup = EnsureLookup();
            if (lookup.TryGetValue(localeIdentifier, out foundValue))
                return true;
            if (!string.IsNullOrEmpty(fallback.Code) && lookup.TryGetValue(fallback, out foundValue))
                return true;
            foundValue = null;
            return false;
        }

        public void SetValue(LocaleIdentifier localeIdentifier, Object newValue)
        {
            EnsureLookup()[localeIdentifier] = newValue;
            if (m_VariantData == null)
                m_VariantData = new List<LocaleIdentifierValuePair>();
            var lazyRef = new LazyLoadReference<Object>(newValue != null ? newValue.GetInstanceID() : 0);
            for (int i = 0; i < m_VariantData.Count; i++)
            {
                if (m_VariantData[i] != null && m_VariantData[i].localeIdentifier == localeIdentifier)
                {
                    m_VariantData[i].value = lazyRef;
                    return;
                }
            }
            m_VariantData.Add(new LocaleIdentifierValuePair { localeIdentifier = localeIdentifier, value = lazyRef });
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

        public void OnBeforeSerialize()
        {
            if (m_PropertyType != null)
                m_TypeString = m_PropertyType.AssemblyQualifiedName;
        }

        public void OnAfterDeserialize()
        {
            m_Lookup = null;
            m_PropertyType = null;
        }
    }
}
