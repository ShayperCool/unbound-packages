// Copyright (c) Unbound Contributors. Licensed under the MIT License.
using System;
using System.Collections.Generic;
using UnityEngine.Localization.PropertyVariants.TrackedProperties;
using UnityEngine.ResourceManagement.AsyncOperations;

namespace UnityEngine.Localization.PropertyVariants.TrackedObjects
{
    [Serializable]
    public abstract partial class TrackedObject : ISerializationCallbackReceiver
    {
        [Serializable]
        internal partial class TrackedPropertiesCollection
        {
            [SerializeField]
            [SerializeReference]
            public List<ITrackedProperty> items = new List<ITrackedProperty>();
        }

        [SerializeField]
        private Object m_Target;

        [SerializeField]
        private TrackedPropertiesCollection m_TrackedProperties = new TrackedPropertiesCollection();

        [NonSerialized]
        private Dictionary<string, ITrackedProperty> m_PropertyLookup;

        public Object Target
        {
            get => m_Target;
            set => m_Target = value;
        }

        public IList<ITrackedProperty> TrackedProperties
        {
            get
            {
                EnsureCollection();
                return m_TrackedProperties.items;
            }
        }

        private void EnsureCollection()
        {
            if (m_TrackedProperties == null)
                m_TrackedProperties = new TrackedPropertiesCollection();
            if (m_TrackedProperties.items == null)
                m_TrackedProperties.items = new List<ITrackedProperty>();
        }

        private Dictionary<string, ITrackedProperty> EnsureLookup()
        {
            if (m_PropertyLookup == null)
            {
                EnsureCollection();
                m_PropertyLookup = new Dictionary<string, ITrackedProperty>(m_TrackedProperties.items.Count, StringComparer.Ordinal);
                for (int i = 0; i < m_TrackedProperties.items.Count; i++)
                {
                    var p = m_TrackedProperties.items[i];
                    if (p != null && !string.IsNullOrEmpty(p.PropertyPath))
                        m_PropertyLookup[p.PropertyPath] = p;
                }
            }
            return m_PropertyLookup;
        }

        public virtual void AddTrackedProperty(ITrackedProperty trackedProperty)
        {
            if (trackedProperty == null || string.IsNullOrEmpty(trackedProperty.PropertyPath))
                return;
            EnsureCollection();
            var lookup = EnsureLookup();
            if (lookup.TryGetValue(trackedProperty.PropertyPath, out var existing))
                m_TrackedProperties.items.Remove(existing);
            m_TrackedProperties.items.Add(trackedProperty);
            lookup[trackedProperty.PropertyPath] = trackedProperty;
        }

        public T AddTrackedProperty<T>(string propertyPath) where T : ITrackedProperty, new()
        {
            var prop = new T { PropertyPath = propertyPath };
            AddTrackedProperty(prop);
            return prop;
        }

        public virtual bool RemoveTrackedProperty(ITrackedProperty trackedProperty)
        {
            if (trackedProperty == null)
                return false;
            EnsureCollection();
            bool removed = m_TrackedProperties.items.Remove(trackedProperty);
            if (removed && !string.IsNullOrEmpty(trackedProperty.PropertyPath))
                m_PropertyLookup?.Remove(trackedProperty.PropertyPath);
            return removed;
        }

        public virtual ITrackedProperty GetTrackedProperty(string propertyPath)
        {
            if (string.IsNullOrEmpty(propertyPath))
                return null;
            return EnsureLookup().TryGetValue(propertyPath, out var prop) ? prop : null;
        }

        public T GetTrackedProperty<T>(string propertyPath, bool create = true) where T : ITrackedProperty, new()
        {
            var existing = GetTrackedProperty(propertyPath);
            if (existing is T typed)
                return typed;
            if (!create || string.IsNullOrEmpty(propertyPath))
                return default;
            return AddTrackedProperty<T>(propertyPath);
        }

        public virtual bool CanTrackProperty(string propertyPath) => !string.IsNullOrEmpty(propertyPath);

        public virtual ITrackedProperty CreateCustomTrackedProperty(string propertyPath) => null;

        public abstract AsyncOperationHandle ApplyLocale(Locale variantLocale, Locale defaultLocale);

        protected virtual void PostApplyTrackedProperties() { }

        public void OnBeforeSerialize() { }

        public void OnAfterDeserialize()
        {
            m_PropertyLookup = null;
        }
    }
}
