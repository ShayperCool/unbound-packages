// Copyright (c) Unbound Contributors. Licensed under the MIT License.
using System;

namespace UnityEngine.Localization.Metadata
{
    [Serializable]
    public partial class FallbackLocale : IMetadata
    {
        [SerializeField]
        private Locale m_Locale;

        public Locale Locale
        {
            get => m_Locale;
            set => m_Locale = value;
        }

        public FallbackLocale() { }

        public FallbackLocale(Locale fallback)
        {
            m_Locale = fallback;
        }
    }
}
