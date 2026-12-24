// Copyright (c) Unbound Contributors. Licensed under the MIT License.
using System;

namespace UnityEngine.Localization.PropertyVariants.TrackedProperties
{
    [Serializable]
    public partial class LocalizedStringProperty : ITrackedProperty
    {
        [SerializeField]
        private LocalizedString m_Localized = new LocalizedString();

        [SerializeField]
        private string m_PropertyPath;

        public LocalizedString LocalizedString
        {
            get
            {
                if (m_Localized == null)
                    m_Localized = new LocalizedString();
                return m_Localized;
            }
            set => m_Localized = value;
        }

        public string PropertyPath
        {
            get => m_PropertyPath;
            set => m_PropertyPath = value;
        }

        public LocalizedStringProperty() { }

        public bool HasVariant(LocaleIdentifier localeIdentifier) => m_Localized != null && !m_Localized.IsEmpty;
    }
}
