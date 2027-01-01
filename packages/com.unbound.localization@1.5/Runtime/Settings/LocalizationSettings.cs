// Copyright (c) Unbound Contributors. Licensed under the MIT License.
using System;
using System.Collections.Generic;
using UnityEngine.AddressableAssets;
using UnityEngine.Localization.Metadata;
using UnityEngine.ResourceManagement.AsyncOperations;

#if UNITY_EDITOR
[assembly: System.Runtime.CompilerServices.InternalsVisibleTo("Unity.Localization.Editor")]
#endif

namespace UnityEngine.Localization.Settings
{
    [Serializable]
    public partial class LocalizationSettings : ScriptableObject, IDisposable, IReset
    {
        private static LocalizationSettings s_Instance;

        [SerializeField]
        [SerializeReference]
        private List<IStartupLocaleSelector> m_StartupSelectors = new List<IStartupLocaleSelector>
        {
            new CommandLineLocaleSelector(),
            new SystemLocaleSelector()
        };

        [SerializeField]
        [SerializeReference]
        private ILocalesProvider m_AvailableLocales = new LocalesProvider();

        [SerializeField]
        [SerializeReference]
        private LocalizedAssetDatabase m_AssetDatabase = new LocalizedAssetDatabase();

        [SerializeField]
        [SerializeReference]
        private LocalizedStringDatabase m_StringDatabase = new LocalizedStringDatabase();

        [SerializeField]
        private MetadataCollection m_Metadata = new MetadataCollection();

        [SerializeField]
        private LocaleIdentifier m_ProjectLocaleIdentifier;

        [SerializeField]
        private PreloadBehavior m_PreloadBehavior = PreloadBehavior.PreloadSelectedLocale;

        [SerializeField]
        private bool m_InitializeSynchronously = true;

        [NonSerialized]
        private Locale m_SelectedLocale;

        [NonSerialized]
        private Locale m_ProjectLocale;

        [NonSerialized]
        private bool m_IsInitialized;

        [NonSerialized]
        private bool m_HasRunPostInitialization;

        [NonSerialized]
        private AsyncOperationHandle<LocalizationSettings> m_InitializationOperation;

        public event Action<Locale> OnSelectedLocaleChanged;
        public static event Action<Locale> SelectedLocaleChanged;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void OnSubsystemRegistration()
        {
            s_Instance = null;
            SelectedLocaleChanged = null;
        }

        private void OnEnable()
        {
            if (s_Instance == null && !string.IsNullOrEmpty(name))
            {
                s_Instance = this;
            }
        }

#if UNITY_EDITOR
        internal const string EditorConfigKey = "com.unity.localization.settings";

        internal static LocalizationSettings GetEditorSettings()
        {
            if (UnityEditor.EditorBuildSettings.TryGetConfigObject(EditorConfigKey, out LocalizationSettings config))
                return config;
            return s_Instance != null ? s_Instance : null;
        }
#endif

        private static LocalizationSettings DiscoverActiveInstance()
        {
#if UNITY_EDITOR
            var config = GetEditorSettings();
            if (config != null)
                return config;
#endif
            var loaded = Resources.FindObjectsOfTypeAll<LocalizationSettings>();
            if (loaded != null)
            {
                for (int i = 0; i < loaded.Length; i++)
                {
                    if (loaded[i] != null)
                        return loaded[i];
                }
            }
            return null;
        }

        public static LocalizationSettings Instance
        {
            get
            {
                if (GetInstanceDontCreateDefault() == null)
                    s_Instance = CreateInstance<LocalizationSettings>();
                return s_Instance;
            }
            set => s_Instance = value;
        }

        public static bool HasSettings => GetInstanceDontCreateDefault() != null;

        public static LocalizationSettings GetInstanceDontCreateDefault()
        {
            if (s_Instance == null)
                s_Instance = DiscoverActiveInstance();
            return s_Instance;
        }

        public static LocalizedStringDatabase StringDatabase
        {
            get => Instance.GetStringDatabase();
            set => Instance.SetStringDatabase(value);
        }

        public static LocalizedAssetDatabase AssetDatabase
        {
            get => Instance.GetAssetDatabase();
            set => Instance.SetAssetDatabase(value);
        }

        public static ILocalesProvider AvailableLocales
        {
            get => Instance.GetAvailableLocales();
            set => Instance.SetAvailableLocales(value);
        }

        public static List<IStartupLocaleSelector> StartupLocaleSelectors => Instance.GetStartupLocaleSelectors();

        public static MetadataCollection Metadata => Instance.GetMetadata();

        public static PreloadBehavior PreloadBehavior
        {
            get => Instance.m_PreloadBehavior;
            set => Instance.m_PreloadBehavior = value;
        }

        public static bool InitializeSynchronously
        {
            get => Instance.m_InitializeSynchronously;
            set => Instance.m_InitializeSynchronously = value;
        }

        public static Locale ProjectLocale
        {
            get
            {
                var inst = Instance;
                if (inst.m_ProjectLocale != null)
                    return inst.m_ProjectLocale;
                if (!string.IsNullOrEmpty(inst.m_ProjectLocaleIdentifier.Code))
                    return inst.GetAvailableLocales()?.GetLocale(inst.m_ProjectLocaleIdentifier);
                return null;
            }
            set
            {
                var inst = Instance;
                inst.m_ProjectLocale = value;
                inst.m_ProjectLocaleIdentifier = value != null ? value.Identifier : default;
            }
        }

        public static Locale SelectedLocale
        {
            get
            {
                var inst = s_Instance;
                if (inst != null && inst.m_SelectedLocale != null)
                    return inst.m_SelectedLocale;
                return Instance.GetSelectedLocale();
            }
            set => Instance.SetSelectedLocale(value);
        }

        public static AsyncOperationHandle<Locale> SelectedLocaleAsync => Instance.GetSelectedLocaleAsync();

        public static AsyncOperationHandle<LocalizationSettings> InitializationOperation => Instance.GetInitializationOperation();

        public LocalizationSettings() { }

        public virtual LocalizedStringDatabase GetStringDatabase()
        {
            if (m_StringDatabase == null)
                m_StringDatabase = new LocalizedStringDatabase();
            return m_StringDatabase;
        }

        public void SetStringDatabase(LocalizedStringDatabase database) => m_StringDatabase = database;

        public virtual LocalizedAssetDatabase GetAssetDatabase()
        {
            if (m_AssetDatabase == null)
                m_AssetDatabase = new LocalizedAssetDatabase();
            return m_AssetDatabase;
        }

        public void SetAssetDatabase(LocalizedAssetDatabase database) => m_AssetDatabase = database;

        public virtual ILocalesProvider GetAvailableLocales()
        {
            if (m_AvailableLocales == null)
                m_AvailableLocales = new LocalesProvider();
            return m_AvailableLocales;
        }

        public void SetAvailableLocales(ILocalesProvider available) => m_AvailableLocales = available;

        public List<IStartupLocaleSelector> GetStartupLocaleSelectors()
        {
            if (m_StartupSelectors == null)
                m_StartupSelectors = new List<IStartupLocaleSelector>();
            return m_StartupSelectors;
        }

        public MetadataCollection GetMetadata()
        {
            if (m_Metadata == null)
                m_Metadata = new MetadataCollection();
            return m_Metadata;
        }

        protected internal virtual Locale SelectLocaleUsingStartupSelectors()
        {
            var locales = GetAvailableLocales();
            if (locales == null)
                return null;

            if (m_StartupSelectors != null)
            {
                for (int i = 0; i < m_StartupSelectors.Count; i++)
                {
                    var selector = m_StartupSelectors[i];
                    if (selector == null)
                        continue;
                    var selected = selector.GetStartupLocale(locales);
                    if (selected != null)
                        return selected;
                }
            }

            if (m_ProjectLocale != null)
                return m_ProjectLocale;

            if (!string.IsNullOrEmpty(m_ProjectLocaleIdentifier.Code))
            {
                var proj = locales.GetLocale(m_ProjectLocaleIdentifier);
                if (proj != null)
                    return proj;
            }

            var list = locales.Locales;
            if (list != null && list.Count > 0)
                return list[0];

            return null;
        }

        private void RunPostInitializationHooks()
        {
            if (m_HasRunPostInitialization)
                return;
            m_HasRunPostInitialization = true;
            if (m_StartupSelectors != null)
            {
                for (int i = 0; i < m_StartupSelectors.Count; i++)
                {
                    if (m_StartupSelectors[i] is IInitialize initializer)
                        initializer.PostInitialization(this);
                }
            }
        }

        private List<AsyncOperationHandle> ExecutePreloadBehavior(bool synchronous)
        {
            if (m_PreloadBehavior == PreloadBehavior.NoPreloading)
                return null;

            var localesToPreload = new List<Locale>();
            if (m_PreloadBehavior == PreloadBehavior.PreloadAllLocales)
            {
                var all = GetAvailableLocales()?.Locales;
                if (all != null)
                {
                    for (int i = 0; i < all.Count; i++)
                    {
                        if (all[i] != null)
                            localesToPreload.Add(all[i]);
                    }
                }
            }
            else if (m_SelectedLocale != null)
            {
                localesToPreload.Add(m_SelectedLocale);
                if (m_PreloadBehavior == PreloadBehavior.PreloadSelectedLocaleAndFallbacks)
                {
                    foreach (var fb in m_SelectedLocale.GetFallbacks())
                    {
                        if (fb != null && !localesToPreload.Contains(fb))
                            localesToPreload.Add(fb);
                    }
                }
            }

            List<AsyncOperationHandle> pending = null;
            for (int i = 0; i < localesToPreload.Count; i++)
            {
                var loc = localesToPreload[i];
                if (m_StringDatabase != null)
                {
                    var op = m_StringDatabase.PreloadLocaleTables(loc);
                    if (op.IsValid() && !op.IsDone)
                    {
                        if (synchronous)
                            op.WaitForCompletion();
                        else
                        {
                            if (pending == null)
                                pending = new List<AsyncOperationHandle>();
                            pending.Add(op);
                        }
                    }
                }
                if (m_AssetDatabase != null)
                {
                    var op = m_AssetDatabase.PreloadLocaleTables(loc);
                    if (op.IsValid() && !op.IsDone)
                    {
                        if (synchronous)
                            op.WaitForCompletion();
                        else
                        {
                            if (pending == null)
                                pending = new List<AsyncOperationHandle>();
                            pending.Add(op);
                        }
                    }
                }
            }
            return pending;
        }

        private AsyncOperationHandle<LocalizationSettings> FinishInitializationAsync(bool synchronous)
        {
            if (m_SelectedLocale == null)
            {
                var chosen = SelectLocaleUsingStartupSelectors();
                if (chosen != null)
                    SetSelectedLocaleInternal(chosen, markInitialized: false);
            }
            RunPostInitializationHooks();
            var pendingPreloads = ExecutePreloadBehavior(synchronous);
            if (!synchronous && pendingPreloads != null && pendingPreloads.Count > 0)
            {
                AsyncOperationHandle waitOp = pendingPreloads.Count == 1
                    ? pendingPreloads[0]
                    : Addressables.ResourceManager.CreateGenericGroupOperation(pendingPreloads);
                return Addressables.ResourceManager.CreateChainOperation(waitOp, _ =>
                {
                    m_IsInitialized = true;
                    return Addressables.ResourceManager.CreateCompletedOperation(this, null);
                });
            }
            m_IsInitialized = true;
            return Addressables.ResourceManager.CreateCompletedOperation(this, null);
        }

        private void EnsureInitialized()
        {
            if (m_IsInitialized)
                return;

            var locales = GetAvailableLocales();
            if (locales is IPreloadRequired preloadLocales)
            {
                var op = preloadLocales.PreloadOperation;
                if (op.IsValid() && !op.IsDone)
                    op.WaitForCompletion();
            }

            FinishInitializationAsync(synchronous: true);
        }

        public virtual AsyncOperationHandle<LocalizationSettings> GetInitializationOperation()
        {
            if (m_IsInitialized)
                return Addressables.ResourceManager.CreateCompletedOperation(this, null);

            if (m_InitializationOperation.IsValid() && !m_InitializationOperation.IsDone)
                return m_InitializationOperation;

            var locales = GetAvailableLocales();
            if (locales is IPreloadRequired preloadLocales)
            {
                var preloadOp = preloadLocales.PreloadOperation;
                if (preloadOp.IsValid() && !preloadOp.IsDone)
                {
                    if (m_InitializeSynchronously)
                    {
                        preloadOp.WaitForCompletion();
                    }
                    else
                    {
                        m_InitializationOperation = Addressables.ResourceManager.CreateChainOperation(preloadOp, _ =>
                            FinishInitializationAsync(synchronous: false));
                        return m_InitializationOperation;
                    }
                }
            }

            m_InitializationOperation = FinishInitializationAsync(synchronous: m_InitializeSynchronously);
            return m_InitializationOperation;
        }

        internal Locale GetSelectedLocaleIfReady() => m_SelectedLocale;

        public virtual Locale GetSelectedLocale()
        {
            if (m_SelectedLocale != null)
                return m_SelectedLocale;
            if (!m_IsInitialized)
            {
                if (m_InitializationOperation.IsValid() && !m_InitializationOperation.IsDone)
                    m_InitializationOperation.WaitForCompletion();
                if (!m_IsInitialized)
                    EnsureInitialized();
            }
            return m_SelectedLocale;
        }

        public virtual AsyncOperationHandle<Locale> GetSelectedLocaleAsync()
        {
            var initOp = GetInitializationOperation();
            if (initOp.IsDone)
                return Addressables.ResourceManager.CreateCompletedOperation(m_SelectedLocale, null);
            return Addressables.ResourceManager.CreateChainOperation(initOp, _ =>
                Addressables.ResourceManager.CreateCompletedOperation(m_SelectedLocale, null));
        }

        public void SetSelectedLocale(Locale locale)
        {
            SetSelectedLocaleInternal(locale, markInitialized: true);
        }

        private void SetSelectedLocaleInternal(Locale locale, bool markInitialized)
        {
            if (ReferenceEquals(m_SelectedLocale, locale))
                return;

            m_SelectedLocale = locale;
            if (markInitialized && (!m_InitializationOperation.IsValid() || m_InitializationOperation.IsDone))
                m_IsInitialized = true;

            m_StringDatabase?.OnLocaleChanged(locale);
            m_AssetDatabase?.OnLocaleChanged(locale);

            OnSelectedLocaleChanged?.Invoke(locale);
            if (ReferenceEquals(s_Instance, this))
                SelectedLocaleChanged?.Invoke(locale);
        }

        public virtual void OnLocaleRemoved(Locale locale)
        {
            if (locale == null)
                return;
            if (ReferenceEquals(m_SelectedLocale, locale))
            {
                var next = SelectLocaleUsingStartupSelectors();
                if (ReferenceEquals(next, locale))
                    next = null;
                SetSelectedLocale(next);
            }
        }

        public void ForceRefresh()
        {
            var current = m_SelectedLocale;
            m_StringDatabase?.OnLocaleChanged(current);
            m_AssetDatabase?.OnLocaleChanged(current);
            OnSelectedLocaleChanged?.Invoke(current);
            if (ReferenceEquals(s_Instance, this))
                SelectedLocaleChanged?.Invoke(current);
        }

        public void ResetState()
        {
            m_IsInitialized = false;
            m_HasRunPostInitialization = false;
            m_InitializationOperation = default;
            m_SelectedLocale = null;
            if (m_AvailableLocales is IReset resetLocales)
                resetLocales.ResetState();
            m_StringDatabase?.ResetState();
            m_AssetDatabase?.ResetState();
        }

        void IDisposable.Dispose()
        {
            ResetState();
            if (m_AvailableLocales is IDisposable dLocales)
                dLocales.Dispose();
            ((IDisposable)m_StringDatabase)?.Dispose();
            ((IDisposable)m_AssetDatabase)?.Dispose();
        }
    }
}
