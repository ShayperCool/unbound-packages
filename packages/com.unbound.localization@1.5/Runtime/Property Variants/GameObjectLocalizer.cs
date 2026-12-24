// Copyright (c) Unbound Contributors. Licensed under the MIT License.
using System;
using System.Collections.Generic;
using UnityEngine.AddressableAssets;
using UnityEngine.Localization.PropertyVariants.TrackedObjects;
using UnityEngine.Localization.Settings;
using UnityEngine.ResourceManagement.AsyncOperations;

namespace UnityEngine.Localization.PropertyVariants
{
    [Serializable]
    [DisallowMultipleComponent]
    [ExecuteAlways]
    public partial class GameObjectLocalizer : MonoBehaviour
    {
        [SerializeField]
        [SerializeReference]
        private List<TrackedObject> m_TrackedObjects = new List<TrackedObject>();

        [NonSerialized]
        private bool m_RegisteredToLocaleChanges;

        public List<TrackedObject> TrackedObjects
        {
            get
            {
                if (m_TrackedObjects == null)
                    m_TrackedObjects = new List<TrackedObject>();
                return m_TrackedObjects;
            }
        }

        public GameObjectLocalizer() { }

        private void OnEnable()
        {
            if (!m_RegisteredToLocaleChanges)
            {
                m_RegisteredToLocaleChanges = true;
                LocalizationSettings.SelectedLocaleChanged += OnSelectedLocaleChanged;
            }

            if (LocalizationSettings.HasSettings)
            {
                var current = LocalizationSettings.SelectedLocale;
                if (current != null)
                    ApplyLocaleVariant(current);
            }
        }

        private void OnDisable()
        {
            if (m_RegisteredToLocaleChanges)
            {
                m_RegisteredToLocaleChanges = false;
                LocalizationSettings.SelectedLocaleChanged -= OnSelectedLocaleChanged;
            }
        }

        private void OnDestroy()
        {
            OnDisable();
        }

        private void OnSelectedLocaleChanged(Locale locale)
        {
            if (this != null && isActiveAndEnabled && locale != null)
                ApplyLocaleVariant(locale);
        }

        public AsyncOperationHandle ApplyLocaleVariant(Locale locale)
        {
            return ApplyLocaleVariant(locale, LocalizationSettings.HasSettings ? LocalizationSettings.ProjectLocale : null);
        }

        public AsyncOperationHandle ApplyLocaleVariant(Locale locale, Locale fallback)
        {
            if (m_TrackedObjects != null && locale != null)
            {
                List<AsyncOperationHandle> pending = null;
                for (int i = 0; i < m_TrackedObjects.Count; i++)
                {
                    var tracked = m_TrackedObjects[i];
                    if (tracked == null || tracked.Target == null)
                        continue;
                    var op = tracked.ApplyLocale(locale, fallback);
                    if (op.IsValid() && !op.IsDone)
                    {
                        if (pending == null)
                            pending = new List<AsyncOperationHandle>();
                        pending.Add(op);
                    }
                }

                if (pending != null && pending.Count > 0)
                    return Addressables.ResourceManager.CreateGenericGroupOperation(pending);
            }
            return Addressables.ResourceManager.CreateCompletedOperation<object>(null, null);
        }

        public TrackedObject GetTrackedObject(Object target)
        {
            if (target == null || m_TrackedObjects == null)
                return null;
            for (int i = 0; i < m_TrackedObjects.Count; i++)
            {
                var tracked = m_TrackedObjects[i];
                if (tracked != null && ReferenceEquals(tracked.Target, target))
                    return tracked;
            }
            return null;
        }

        public T GetTrackedObject<T>(Object target, bool create = true) where T : TrackedObject, new()
        {
            var existing = GetTrackedObject(target);
            if (existing is T typed)
                return typed;
            if (!create || target == null)
                return null;
            var created = new T { Target = target };
            TrackedObjects.Add(created);
            return created;
        }
    }
}
