// Copyright (c) Unbound Contributors. Licensed under the MIT License.
using System;

namespace UnityEngine.Localization.PropertyVariants.TrackedProperties
{
    [Serializable]
    public partial class LocalizedAssetProperty : ITrackedProperty
    {
        [SerializeField]
        [SerializeReference]
        private LocalizedAssetBase m_Localized;

        [SerializeField]
        private string m_PropertyPath;

        public LocalizedAssetBase LocalizedObject
        {
            get => m_Localized;
            set => m_Localized = value;
        }

        public string PropertyPath
        {
            get => m_PropertyPath;
            set => m_PropertyPath = value;
        }

        public LocalizedAssetProperty() { }

        public bool HasVariant(LocaleIdentifier localeIdentifier) => m_Localized != null && !m_Localized.IsEmpty;
    }
}
