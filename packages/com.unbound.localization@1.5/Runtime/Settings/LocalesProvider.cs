// Copyright (c) Unbound Contributors. Licensed under the MIT License.
using System;
using System.Collections.Generic;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;

namespace UnityEngine.Localization.Settings
{
    [Serializable]
    public partial class LocalesProvider : IDisposable, IPreloadRequired, ILocalesProvider, IReset
    {
        private const string k_LocaleAddressablesLabel = "Locale";

        private sealed class LocaleIdentifierEqualityComparer : IEqualityComparer<LocaleIdentifier>
        {
            public static readonly LocaleIdentifierEqualityComparer Instance = new LocaleIdentifierEqualityComparer();
            public bool Equals(LocaleIdentifier x, LocaleIdentifier y) => x.Equals(y);
            public int GetHashCode(LocaleIdentifier obj) => obj.GetHashCode();
        }

        [NonSerialized]
        private readonly List<Locale> m_Locales = new List<Locale>();

        [NonSerialized]
        private readonly Dictionary<LocaleIdentifier, Locale> m_ExactLookup =
            new Dictionary<LocaleIdentifier, Locale>(LocaleIdentifierEqualityComparer.Instance);

        [NonSerialized]
        private AsyncOperationHandle<IList<Locale>> m_LoadOperation;

        [NonSerialized]
        private bool m_PreloadAttempted;

        public List<Locale> Locales => m_Locales;

        public AsyncOperationHandle PreloadOperation
        {
            get
            {
                if (m_Locales.Count > 0 || m_PreloadAttempted)
                {
                    if (m_LoadOperation.IsValid())
                        return m_LoadOperation;
                    return Addressables.ResourceManager.CreateCompletedOperation<object>(null, null);
                }

                m_PreloadAttempted = true;
                try
                {
                    var locOp = Addressables.LoadResourceLocationsAsync(k_LocaleAddressablesLabel, typeof(Locale));
                    if (locOp.IsDone)
                    {
                        bool hasLocations = locOp.Status == AsyncOperationStatus.Succeeded && locOp.Result != null && locOp.Result.Count > 0;
                        Addressables.Release(locOp);
                        if (!hasLocations)
                            return Addressables.ResourceManager.CreateCompletedOperation<object>(null, null);
                    }
                    else
                    {
                        Addressables.Release(locOp);
                    }

                    m_LoadOperation = Addressables.LoadAssetsAsync<Locale>(k_LocaleAddressablesLabel, AddLocale);
                    return m_LoadOperation;
                }
                catch
                {
                    return Addressables.ResourceManager.CreateCompletedOperation<object>(null, null);
                }
            }
        }

        public LocalesProvider() { }

        public void AddLocale(Locale locale)
        {
            if (locale == null)
                return;
            if (m_ExactLookup.ContainsKey(locale.Identifier))
                return;
            for (int i = 0; i < m_Locales.Count; i++)
            {
                if (ReferenceEquals(m_Locales[i], locale))
                    return;
            }
            m_Locales.Add(locale);
            m_Locales.Sort();
            m_ExactLookup[locale.Identifier] = locale;
        }

        public bool RemoveLocale(Locale locale)
        {
            if (locale == null)
                return false;
            bool removed = m_Locales.Remove(locale);
            if (removed)
            {
                m_ExactLookup.Remove(locale.Identifier);
                for (int i = 0; i < m_Locales.Count; i++)
                {
                    if (m_Locales[i] != null)
                        m_ExactLookup[m_Locales[i].Identifier] = m_Locales[i];
                }
            }
            return removed;
        }

        public Locale GetLocale(LocaleIdentifier id)
        {
            if (string.IsNullOrEmpty(id.Code))
                return null;
            if (m_ExactLookup.TryGetValue(id, out var exact))
                return exact;
            return FindFallbackLocale(id);
        }

        public Locale GetLocale(string code) => GetLocale(new LocaleIdentifier(code));

        public Locale GetLocale(SystemLanguage systemLanguage) => GetLocale(new LocaleIdentifier(systemLanguage));

        public Locale FindFallbackLocale(LocaleIdentifier localeIdentifier)
        {
            string code = localeIdentifier.Code;
            if (string.IsNullOrEmpty(code))
                return null;

            int dash = code.LastIndexOf('-');
            while (dash > 0)
            {
                string parentCode = code.Substring(0, dash);
                var parentId = new LocaleIdentifier(parentCode);
                if (m_ExactLookup.TryGetValue(parentId, out var parentLocale))
                    return parentLocale;
                dash = parentCode.LastIndexOf('-');
            }

            var ci = localeIdentifier.CultureInfo;
            while (ci != null && ci.Parent != null && !string.IsNullOrEmpty(ci.Parent.Name) && !ReferenceEquals(ci, ci.Parent))
            {
                ci = ci.Parent;
                var parentId = new LocaleIdentifier(ci.Name);
                if (m_ExactLookup.TryGetValue(parentId, out var parentLocale))
                    return parentLocale;
            }

            return null;
        }

        public void ResetState()
        {
            m_PreloadAttempted = false;
            if (m_LoadOperation.IsValid())
            {
                Addressables.Release(m_LoadOperation);
                m_LoadOperation = default;
            }
            for (int i = m_Locales.Count - 1; i >= 0; i--)
            {
                if (m_Locales[i] == null)
                    m_Locales.RemoveAt(i);
            }
            m_ExactLookup.Clear();
            for (int i = 0; i < m_Locales.Count; i++)
            {
                if (m_Locales[i] != null)
                    m_ExactLookup[m_Locales[i].Identifier] = m_Locales[i];
            }
        }

        void IDisposable.Dispose()
        {
            if (m_LoadOperation.IsValid())
            {
                Addressables.Release(m_LoadOperation);
                m_LoadOperation = default;
            }
            m_PreloadAttempted = false;
            m_Locales.Clear();
            m_ExactLookup.Clear();
        }
    }
}
