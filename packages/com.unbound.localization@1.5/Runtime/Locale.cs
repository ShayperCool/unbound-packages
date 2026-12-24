// Copyright (c) Unbound Contributors. Licensed under the MIT License.
using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine.Localization.Metadata;

namespace UnityEngine.Localization
{
    [Serializable]
    public partial class Locale : ScriptableObject, IComparable<Locale>, IEquatable<Locale>, IFormatProvider, ISerializationCallbackReceiver
    {
        [SerializeField]
        private LocaleIdentifier m_Identifier;

        [SerializeField]
        private MetadataCollection m_Metadata = new MetadataCollection();

        [SerializeField]
        private string m_LocaleName;

        [SerializeField]
        private string m_CustomFormatCultureCode;

        [SerializeField]
        private bool m_UseCustomFormatter;

        [SerializeField]
        private ushort m_SortOrder = 1;

        [NonSerialized]
        private IFormatProvider m_Formatter;

        [NonSerialized]
        private string m_CachedCustomFormatterCode;

        public LocaleIdentifier Identifier
        {
            get => m_Identifier;
            set
            {
                m_Identifier = value;
                if (!m_UseCustomFormatter)
                    m_Formatter = null;
            }
        }

        public MetadataCollection Metadata
        {
            get
            {
                if (m_Metadata == null)
                    m_Metadata = new MetadataCollection();
                return m_Metadata;
            }
            set => m_Metadata = value ?? new MetadataCollection();
        }

        public string LocaleName
        {
            get => string.IsNullOrEmpty(m_LocaleName) ? m_Identifier.ToString() : m_LocaleName;
            set => m_LocaleName = value;
        }

        public string CustomFormatterCode
        {
            get => m_CustomFormatCultureCode;
            set
            {
                if (m_CustomFormatCultureCode != value)
                {
                    m_CustomFormatCultureCode = value;
                    if (m_UseCustomFormatter)
                        m_Formatter = null;
                }
            }
        }

        public bool UseCustomFormatter
        {
            get => m_UseCustomFormatter;
            set
            {
                if (m_UseCustomFormatter != value)
                {
                    m_UseCustomFormatter = value;
                    m_Formatter = null;
                }
            }
        }

        public ushort SortOrder
        {
            get => m_SortOrder;
            set => m_SortOrder = value;
        }

        public virtual IFormatProvider Formatter
        {
            get
            {
                if (m_UseCustomFormatter)
                {
                    if (m_Formatter != null && m_CachedCustomFormatterCode == m_CustomFormatCultureCode)
                        return m_Formatter;
                    m_CachedCustomFormatterCode = m_CustomFormatCultureCode;
                    if (!string.IsNullOrEmpty(m_CustomFormatCultureCode))
                    {
                        try
                        {
                            m_Formatter = CultureInfo.GetCultureInfo(m_CustomFormatCultureCode);
                            return m_Formatter;
                        }
                        catch (CultureNotFoundException)
                        {
                        }
                    }
                }
                if (m_Formatter != null && !m_UseCustomFormatter)
                    return m_Formatter;
                var ci = m_Identifier.CultureInfo;
                return ci ?? CultureInfo.InvariantCulture;
            }
            set => m_Formatter = value;
        }

        public static Locale CreateLocale(LocaleIdentifier identifier)
        {
            var locale = CreateInstance<Locale>();
            locale.m_Identifier = identifier;
            locale.m_LocaleName = identifier.ToString();
            locale.name = locale.m_LocaleName;
            locale.m_Metadata = new MetadataCollection();
            return locale;
        }

        public static Locale CreateLocale(string code) => CreateLocale(new LocaleIdentifier(code));
        public static Locale CreateLocale(CultureInfo cultureInfo) => CreateLocale(new LocaleIdentifier(cultureInfo));
        public static Locale CreateLocale(SystemLanguage language) => CreateLocale(new LocaleIdentifier(language));

        public int CompareTo(Locale other)
        {
            if (ReferenceEquals(this, other))
                return 0;
            if (other == null)
                return 1;
            int cmp = m_SortOrder.CompareTo(other.m_SortOrder);
            if (cmp != 0)
                return cmp;
            cmp = m_Identifier.CompareTo(other.m_Identifier);
            if (cmp != 0)
                return cmp;
            return string.CompareOrdinal(LocaleName, other.LocaleName);
        }

        public bool Equals(Locale other)
        {
            if (ReferenceEquals(this, other))
                return true;
            if (other == null)
                return false;
            return m_Identifier.Equals(other.m_Identifier);
        }

        public virtual Locale GetFallback()
        {
            if (m_Metadata == null)
                return null;
            var fb = m_Metadata.GetMetadata<FallbackLocale>();
            return fb != null ? fb.Locale : null;
        }

        public IEnumerable<Locale> GetFallbacks()
        {
            if (m_Metadata == null)
                yield break;
            var entries = m_Metadata.MetadataEntries;
            if (entries == null)
                yield break;
            for (int i = 0; i < entries.Count; i++)
            {
                if (entries[i] is FallbackLocale fb && fb.Locale != null)
                    yield return fb.Locale;
            }
        }

        public void OnBeforeSerialize() { }

        public void OnAfterDeserialize()
        {
            m_Formatter = null;
            m_CachedCustomFormatterCode = null;
            if (m_Metadata == null)
                m_Metadata = new MetadataCollection();
        }

        public override string ToString() => LocaleName;

        object IFormatProvider.GetFormat(Type formatType)
        {
            var fmt = Formatter;
            return fmt != null && !ReferenceEquals(fmt, this) ? fmt.GetFormat(formatType) : null;
        }
    }
}
