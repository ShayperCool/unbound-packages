using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.AddressableAssets.Initialization;
using UnityEngine.AddressableAssets.ResourceLocators;
using UnityEngine.AddressableAssets.ResourceProviders;
using UnityEngine.Networking;
using UnityEngine.ResourceManagement;
using UnityEngine.ResourceManagement.AsyncOperations;
using UnityEngine.ResourceManagement.Exceptions;
using UnityEngine.ResourceManagement.ResourceLocations;
using UnityEngine.ResourceManagement.ResourceProviders;
using UnityEngine.ResourceManagement.Util;
using UnityEngine.SceneManagement;

namespace UnityEngine.AddressableAssets
{
    internal sealed class InstanceDestroyNotifier : MonoBehaviour
    {
        internal Action<GameObject> OnDestroyed;

        private void OnDestroy()
        {
            var cb = OnDestroyed;
            OnDestroyed = null;
            cb?.Invoke(gameObject);
        }
    }

    internal class AddressablesImpl : IEqualityComparer<IResourceLocation>
    {
        private readonly ResourceManager m_ResourceManager;
        private readonly IInstanceProvider m_InstanceProvider;
        private readonly ISceneProvider2 m_SceneProvider;
        internal List<ResourceLocatorInfo> m_ResourceLocators = new List<ResourceLocatorInfo>();
        private readonly Dictionary<GameObject, AsyncOperationHandle<GameObject>> m_ResultToHandle = new Dictionary<GameObject, AsyncOperationHandle<GameObject>>();
        private readonly Dictionary<object, AsyncOperationHandle> m_ObjectToHandle = new Dictionary<object, AsyncOperationHandle>();
        private readonly HashSet<IResourceLocation> m_ScratchLocationSet = new HashSet<IResourceLocation>(new ResourceLocationComparer());
        private readonly HashSet<IResourceLocation> m_ScratchIntersectionSet = new HashSet<IResourceLocation>(new ResourceLocationComparer());
        private readonly HashSet<IResourceLocation> m_ScratchNextSet = new HashSet<IResourceLocation>(new ResourceLocationComparer());
        private readonly ResourceLocationComparer m_LocationComparer = new ResourceLocationComparer();
        private bool m_HasStartedInitialization;
        private AsyncOperationHandle<IResourceLocator> m_InitializationOperation;
        private AsyncOperationHandle m_ChainOperation;

        internal bool ShouldChainRequest
        {
            get
            {
                if (!m_HasStartedInitialization)
                    return true;
                if (m_ChainOperation.IsValid() && !m_ChainOperation.IsDone)
                    return true;
                m_ChainOperation = default;
                return false;
            }
        }

        public AsyncOperationHandle ChainOperation
        {
            get
            {
                if (!m_HasStartedInitialization)
                {
                    var h = InitializeAsync(true);
                    return m_InitializationOperation.IsValid() ? (AsyncOperationHandle)m_InitializationOperation : (AsyncOperationHandle)h;
                }
                if (m_ChainOperation.IsValid() && !m_ChainOperation.IsDone)
                    return m_ChainOperation;
                m_ChainOperation = default;
                return default;
            }
        }

        internal void TrackChainOperation(AsyncOperationHandle operation)
        {
            m_ChainOperation = operation;
        }

        public bool Equals(IResourceLocation x, IResourceLocation y) => m_LocationComparer.Equals(x, y);
        public int GetHashCode(IResourceLocation obj) => m_LocationComparer.GetHashCode(obj);

        private List<ResourceLocatorInfo> EnsureResourceLocators()
        {
            if (m_ResourceLocators == null)
                m_ResourceLocators = new List<ResourceLocatorInfo>();
            return m_ResourceLocators;
        }

        public ResourceManager ResourceManager => m_ResourceManager;
        public IInstanceProvider InstanceProvider => m_InstanceProvider;
        public ISceneProvider2 SceneProvider => m_SceneProvider;

        public IEnumerable<IResourceLocator> ResourceLocators
        {
            get
            {
                EnsureInitialized();
                var locators = EnsureResourceLocators();
                for (int i = 0; i < locators.Count; i++)
                    yield return locators[i].Locator;
            }
        }

        public Func<IResourceLocation, string> InternalIdTransformFunc
        {
            get => m_ResourceManager.InternalIdTransformFunc;
            set => m_ResourceManager.InternalIdTransformFunc = value;
        }

        public Action<UnityWebRequest> WebRequestOverride
        {
            get => m_ResourceManager.WebRequestOverride;
            set => m_ResourceManager.WebRequestOverride = value;
        }

        public AddressablesImpl(IAllocationStrategy alloc = null)
        {
            m_ResourceManager = new ResourceManager(alloc);
            m_InstanceProvider = new InstanceProvider();
            m_SceneProvider = new SceneProvider();
            RegisterDefaultProviders();
        }

        private void RegisterDefaultProviders()
        {
            m_ResourceManager.ResourceProviders.Add(new AssetBundleProvider());
            m_ResourceManager.ResourceProviders.Add(new BundledAssetProvider());
            m_ResourceManager.ResourceProviders.Add(new AssetDatabaseProvider());
            m_ResourceManager.ResourceProviders.Add(new AtlasSpriteProvider());
            m_ResourceManager.ResourceProviders.Add(new TextDataProvider());
            m_ResourceManager.ResourceProviders.Add(new JsonAssetProvider());
            m_ResourceManager.ResourceProviders.Add(new BinaryDataProvider());
            m_ResourceManager.ResourceProviders.Add(new CachedFileProvider());
            m_ResourceManager.ResourceProviders.Add(new ContentCatalogProvider(m_ResourceManager));
        }

        public void EnsureInitialized()
        {
            if (!m_HasStartedInitialization)
            {
                var h = InitializeAsync(true);
                h.WaitForCompletion();
            }
        }

        public AsyncOperationHandle<IResourceLocator> InitializeAsync(bool autoReleaseHandle = false)
        {
            if (m_HasStartedInitialization && m_InitializationOperation.IsValid())
            {
                var acquired = m_ResourceManager.Acquire(m_InitializationOperation);
                if (autoReleaseHandle)
                    acquired.ReleaseHandleOnCompletion();
                return acquired;
            }

            m_HasStartedInitialization = true;
            IResourceLocator primaryLocator = null;

#if UNITY_EDITOR
            primaryLocator = Addressables.TryCreateEditorPlayModeLocator(m_ResourceManager);
            if (primaryLocator != null)
            {
                AddResourceLocator(primaryLocator, null, null);
            }
#endif

            if (primaryLocator == null)
            {
                string settingsPath = null;
                bool usedBuildPathFallback = false;
#if UNITY_EDITOR
                string editorPackedPath = Addressables.TryGetEditorPackedPlayModeSettingsPath();
                if (!string.IsNullOrEmpty(editorPackedPath) && File.Exists(editorPackedPath))
                {
                    settingsPath = editorPackedPath;
                    usedBuildPathFallback = true;
                }
#endif
                if (string.IsNullOrEmpty(settingsPath))
                {
                    settingsPath = Path.Combine(Addressables.RuntimePath, "settings.json");
                    if (!File.Exists(settingsPath))
                    {
                        string buildSettingsPath = Path.Combine(Addressables.BuildPath, "settings.json");
                        if (File.Exists(buildSettingsPath))
                        {
                            settingsPath = buildSettingsPath;
                            usedBuildPathFallback = true;
                        }
                    }
                }
                if (File.Exists(settingsPath))
                {
                    try
                    {
                        if (usedBuildPathFallback)
                        {
                            string settingsDir = Path.GetDirectoryName(settingsPath);
                            if (!string.IsNullOrEmpty(settingsDir))
                                AddressablesRuntimeProperties.SetPropertyValue("UnityEngine.AddressableAssets.Addressables.RuntimePath", settingsDir.Replace('\\', '/'));
                        }
                        string json = File.ReadAllText(settingsPath);
                        var rtd = JsonUtility.FromJson<ResourceManagerRuntimeData>(json);
                        if (rtd != null)
                        {
                            if (rtd.MaxConcurrentWebRequests > 0)
                                WebRequestQueue.SetMaxConcurrentRequests(rtd.MaxConcurrentWebRequests);

                            if (rtd.InitializationObjects != null)
                            {
                                for (int i = 0; i < rtd.InitializationObjects.Count; i++)
                                {
                                    var initH = rtd.InitializationObjects[i].GetAsyncInitHandle(m_ResourceManager);
                                    if (!initH.IsDone)
                                    {
                                        var asyncInitOp = new DeferredRuntimeInitOperation(this, rtd, i, initH);
                                        var asyncHandle = m_ResourceManager.StartOperation(asyncInitOp, default);
                                        m_InitializationOperation = m_ResourceManager.Acquire(asyncHandle);
                                        m_ChainOperation = m_InitializationOperation;
                                        if (autoReleaseHandle)
                                            asyncHandle.ReleaseHandleOnCompletion();
                                        return asyncHandle;
                                    }
                                    if (initH.IsValid())
                                        initH.Release();
                                }
                            }

                            primaryLocator = LoadRuntimeCatalogs(rtd);
                        }
                    }
                    catch (Exception ex)
                    {
                        Addressables.LogException(ex);
                    }
                }
            }

            if (primaryLocator == null)
            {
                primaryLocator = new ResourceLocationMap(ResourceManagerRuntimeData.kCatalogAddress);
                AddResourceLocator(primaryLocator, null, null);
            }

            var handle = m_ResourceManager.CreateCompletedOperation(primaryLocator, string.Empty);
            m_InitializationOperation = m_ResourceManager.Acquire(handle);
            m_ChainOperation = m_InitializationOperation;
            if (autoReleaseHandle)
                handle.ReleaseHandleOnCompletion();
            return handle;
        }

        internal IResourceLocator LoadRuntimeCatalogs(ResourceManagerRuntimeData rtd)
        {
            IResourceLocator primaryLocator = null;
            if (rtd?.CatalogLocations != null)
            {
                for (int i = 0; i < rtd.CatalogLocations.Count; i++)
                {
                    var catLocData = rtd.CatalogLocations[i];
                    if (catLocData == null || string.IsNullOrEmpty(catLocData.InternalId))
                        continue;
                    string catPath = Addressables.ResolveInternalId(catLocData.InternalId);
                    if (File.Exists(catPath))
                    {
                        var catH = LoadContentCatalogAsync(catPath, false, null);
                        var loc = catH.WaitForCompletion();
                        if (primaryLocator == null && loc != null)
                            primaryLocator = loc;
                        if (catH.IsValid())
                            catH.Release();
                    }
                }
            }
            return primaryLocator;
        }

        private sealed class DeferredRuntimeInitOperation : AsyncOperationBase<IResourceLocator>
        {
            private readonly AddressablesImpl m_Owner;
            private readonly ResourceManagerRuntimeData m_Rtd;
            private int m_NextIndex;
            private AsyncOperationHandle m_CurrentInitHandle;

            public DeferredRuntimeInitOperation(AddressablesImpl owner, ResourceManagerRuntimeData rtd, int currentIndex, AsyncOperationHandle currentHandle)
            {
                m_Owner = owner;
                m_Rtd = rtd;
                m_NextIndex = currentIndex + 1;
                m_CurrentInitHandle = currentHandle;
            }

            protected override void Execute()
            {
                AttachToCurrentHandle();
            }

            private void AttachToCurrentHandle()
            {
                if (!m_CurrentInitHandle.IsValid() || m_CurrentInitHandle.IsDone)
                {
                    if (m_CurrentInitHandle.IsValid())
                        m_CurrentInitHandle.Release();
                    m_CurrentInitHandle = default;
                    AdvanceInitObjects();
                    return;
                }
                m_CurrentInitHandle.Completed += OnInitObjectCompleted;
            }

            private void OnInitObjectCompleted(AsyncOperationHandle completed)
            {
                if (completed.IsValid())
                    completed.Release();
                m_CurrentInitHandle = default;
                if (!IsDone)
                    AdvanceInitObjects();
            }

            private void AdvanceInitObjects()
            {
                try
                {
                    while (m_Rtd.InitializationObjects != null && m_NextIndex < m_Rtd.InitializationObjects.Count)
                    {
                        var nextHandle = m_Rtd.InitializationObjects[m_NextIndex++].GetAsyncInitHandle(m_Owner.m_ResourceManager);
                        if (!nextHandle.IsDone)
                        {
                            m_CurrentInitHandle = nextHandle;
                            m_CurrentInitHandle.Completed += OnInitObjectCompleted;
                            return;
                        }
                        if (nextHandle.IsValid())
                            nextHandle.Release();
                    }

                    var primaryLocator = m_Owner.LoadRuntimeCatalogs(m_Rtd);
                    if (primaryLocator == null)
                    {
                        primaryLocator = new ResourceLocationMap(ResourceManagerRuntimeData.kCatalogAddress);
                        m_Owner.AddResourceLocator(primaryLocator, null, null);
                    }
                    Complete(primaryLocator, true, string.Empty);
                }
                catch (Exception ex)
                {
                    Addressables.LogException(ex);
                    var fallback = new ResourceLocationMap(ResourceManagerRuntimeData.kCatalogAddress);
                    m_Owner.AddResourceLocator(fallback, null, null);
                    Complete(fallback, true, string.Empty);
                }
            }

            protected override bool InvokeWaitForCompletion()
            {
                while (!IsDone && m_CurrentInitHandle.IsValid() && !m_CurrentInitHandle.IsDone)
                {
                    var current = m_CurrentInitHandle;
                    current.WaitForCompletion();
                    if (!current.IsDone)
                        return true;
                }
                return true;
            }

            protected override void Destroy()
            {
                if (m_CurrentInitHandle.IsValid())
                {
                    m_CurrentInitHandle.Completed -= OnInitObjectCompleted;
                    m_CurrentInitHandle.Release();
                    m_CurrentInitHandle = default;
                }
                base.Destroy();
            }
        }

        public void AddResourceLocator(IResourceLocator locator, string localCatalogHash = null, IResourceLocation remoteCatalogLocation = null)
        {
            if (locator == null)
                return;
            var locators = EnsureResourceLocators();
            for (int i = 0; i < locators.Count; i++)
            {
                if (ReferenceEquals(locators[i].Locator, locator)
                    || (!string.IsNullOrEmpty(locator.LocatorId) && string.Equals(locators[i].Locator.LocatorId, locator.LocatorId, StringComparison.Ordinal)))
                {
                    locators[i].UpdateContent(locator, localCatalogHash, remoteCatalogLocation);
                    return;
                }
            }
            locators.Add(new ResourceLocatorInfo(locator, localCatalogHash, remoteCatalogLocation));
        }

        public void RemoveResourceLocator(IResourceLocator locator)
        {
            if (locator == null || m_ResourceLocators == null)
                return;
            for (int i = m_ResourceLocators.Count - 1; i >= 0; i--)
            {
                if (ReferenceEquals(m_ResourceLocators[i].Locator, locator))
                    m_ResourceLocators.RemoveAt(i);
            }
        }

        public void ClearResourceLocators()
        {
            m_ResourceLocators?.Clear();
        }

        public ResourceLocatorInfo GetLocatorInfo(string locatorId)
        {
            EnsureInitialized();
            var locators = EnsureResourceLocators();
            for (int i = 0; i < locators.Count; i++)
            {
                if (string.Equals(locators[i].Locator.LocatorId, locatorId, StringComparison.Ordinal))
                    return locators[i];
            }
            return null;
        }

        public ResourceLocatorInfo GetLocatorInfo(IResourceLocator locator)
        {
            EnsureInitialized();
            var locators = EnsureResourceLocators();
            for (int i = 0; i < locators.Count; i++)
            {
                if (ReferenceEquals(locators[i].Locator, locator))
                    return locators[i];
            }
            return null;
        }

        private object EvaluateKey(object obj)
        {
            if (obj is IKeyEvaluator evaluator)
                return evaluator.RuntimeKey;
            return obj;
        }

        internal bool GetResourceLocations(object key, Type type, out IList<IResourceLocation> locations)
        {
            key = EvaluateKey(key);
            if (key == null)
            {
                locations = null;
                return false;
            }

            if (key is IResourceLocation directLocation)
            {
                if (type == null || type == typeof(object) || (directLocation.ResourceType != null && type.IsAssignableFrom(directLocation.ResourceType)))
                {
                    locations = new List<IResourceLocation>(1) { directLocation };
                    return true;
                }
                locations = null;
                return false;
            }

            if (key is IList<IResourceLocation> directList)
            {
                var matched = new List<IResourceLocation>(directList.Count);
                for (int i = 0; i < directList.Count; i++)
                {
                    var dl = directList[i];
                    if (dl != null && (type == null || type == typeof(object) || (dl.ResourceType != null && type.IsAssignableFrom(dl.ResourceType))))
                        matched.Add(dl);
                }
                if (matched.Count > 0)
                {
                    locations = matched;
                    return true;
                }
                locations = null;
                return false;
            }

            List<IResourceLocation> result = null;
            bool usedScratch = false;

            try
            {
                var locators = EnsureResourceLocators();
                for (int i = 0; i < locators.Count; i++)
                {
                    if (locators[i].Locator.Locate(key, type, out var found) && found != null && found.Count > 0)
                    {
                        if (result == null)
                        {
                            if (locators.Count == 1 && found.Count <= 1)
                            {
                                locations = new List<IResourceLocation>(found);
                                return true;
                            }
                            result = new List<IResourceLocation>(found.Count);
                            m_ScratchLocationSet.Clear();
                            usedScratch = true;
                        }
                        for (int j = 0; j < found.Count; j++)
                        {
                            var loc = found[j];
                            if (loc != null && m_ScratchLocationSet.Add(loc))
                                result.Add(loc);
                        }
                    }
                }
            }
            finally
            {
                if (usedScratch)
                    m_ScratchLocationSet.Clear();
            }

            if (result != null && result.Count > 0)
            {
                locations = result;
                return true;
            }

            locations = null;
            return false;
        }

        internal bool GetResourceLocations(IEnumerable keys, Type type, Addressables.MergeMode merge, out IList<IResourceLocation> locations)
        {
            locations = null;
            if (keys == null)
                return false;

            if (keys is string singleStringKey)
                return GetResourceLocations((object)singleStringKey, type, out locations);

            if (merge == Addressables.MergeMode.UseFirst)
            {
                foreach (var k in keys)
                {
                    if (GetResourceLocations(k, type, out var found) && found != null && found.Count > 0)
                    {
                        locations = found;
                        return true;
                    }
                }
                return false;
            }

            if (merge == Addressables.MergeMode.Union)
            {
                var unionList = new List<IResourceLocation>();
                m_ScratchIntersectionSet.Clear();
                try
                {
                    foreach (var k in keys)
                    {
                        if (GetResourceLocations(k, type, out var found) && found != null)
                        {
                            for (int i = 0; i < found.Count; i++)
                            {
                                if (m_ScratchIntersectionSet.Add(found[i]))
                                    unionList.Add(found[i]);
                            }
                        }
                    }
                }
                finally
                {
                    m_ScratchIntersectionSet.Clear();
                }
                if (unionList.Count > 0)
                {
                    locations = unionList;
                    return true;
                }
                return false;
            }

            // Intersection using reusable scratch sets
            List<IResourceLocation> ordered = null;
            bool hadAnyKey = false;
            bool initialized = false;
            m_ScratchIntersectionSet.Clear();
            m_ScratchNextSet.Clear();
            try
            {
                foreach (var k in keys)
                {
                    hadAnyKey = true;
                    if (!GetResourceLocations(k, type, out var found) || found == null || found.Count == 0)
                        return false;

                    if (!initialized)
                    {
                        initialized = true;
                        ordered = new List<IResourceLocation>(found.Count);
                        for (int i = 0; i < found.Count; i++)
                        {
                            if (m_ScratchIntersectionSet.Add(found[i]))
                                ordered.Add(found[i]);
                        }
                    }
                    else
                    {
                        m_ScratchNextSet.Clear();
                        for (int i = 0; i < found.Count; i++)
                            m_ScratchNextSet.Add(found[i]);
                        m_ScratchIntersectionSet.IntersectWith(m_ScratchNextSet);
                        if (m_ScratchIntersectionSet.Count == 0)
                            return false;
                    }
                }

                if (!hadAnyKey || !initialized || m_ScratchIntersectionSet.Count == 0)
                    return false;

                var finalList = new List<IResourceLocation>(m_ScratchIntersectionSet.Count);
                for (int i = 0; i < ordered.Count; i++)
                {
                    if (m_ScratchIntersectionSet.Contains(ordered[i]))
                        finalList.Add(ordered[i]);
                }
                locations = finalList;
                return finalList.Count > 0;
            }
            finally
            {
                m_ScratchIntersectionSet.Clear();
                m_ScratchNextSet.Clear();
            }
        }

        public AsyncOperationHandle<IList<IResourceLocation>> LoadResourceLocationsAsync(object key, Type type = null)
        {
            EnsureInitialized();
            if (GetResourceLocations(key, type, out var locs) && locs != null)
                return m_ResourceManager.CreateCompletedOperation(locs, string.Empty);
            return m_ResourceManager.CreateCompletedOperation<IList<IResourceLocation>>(new List<IResourceLocation>(), string.Empty);
        }

        public AsyncOperationHandle<IList<IResourceLocation>> LoadResourceLocationsAsync(IEnumerable keys, Addressables.MergeMode mode, Type type = null)
        {
            EnsureInitialized();
            if (GetResourceLocations(keys, type, mode, out var locs) && locs != null)
                return m_ResourceManager.CreateCompletedOperation(locs, string.Empty);
            return m_ResourceManager.CreateCompletedOperation<IList<IResourceLocation>>(new List<IResourceLocation>(), string.Empty);
        }

        public AsyncOperationHandle<TObject> LoadAssetAsync<TObject>(IResourceLocation location)
        {
            EnsureInitialized();
            if (location == null)
                return m_ResourceManager.CreateCompletedOperationWithException<TObject>(default, new InvalidKeyException(null, typeof(TObject)));
            var handle = m_ResourceManager.ProvideResource<TObject>(location);
            TrackObjectHandle(handle);
            return handle;
        }

        public AsyncOperationHandle<TObject> LoadAssetAsync<TObject>(object key)
        {
            EnsureInitialized();
            if (key is IResourceLocation directLoc)
                return LoadAssetAsync<TObject>(directLoc);

            if (!GetResourceLocations(key, typeof(TObject), out var locs) || locs == null || locs.Count == 0)
                return m_ResourceManager.CreateCompletedOperationWithException<TObject>(default, new InvalidKeyException(key, typeof(TObject)));

            return LoadAssetAsync<TObject>(locs[0]);
        }

        private void TrackObjectHandle<TObject>(AsyncOperationHandle<TObject> handle)
        {
            void Attach(AsyncOperationHandle<TObject> h)
            {
                if (h.Status == AsyncOperationStatus.Succeeded && h.Result != null)
                {
                    object res = h.Result;
                    if (!m_ObjectToHandle.ContainsKey(res))
                    {
                        m_ObjectToHandle[res] = h;
                        h.Destroyed += destroyedHandle =>
                        {
                            if (m_ObjectToHandle.TryGetValue(res, out var cur) && cur.Equals(destroyedHandle))
                                m_ObjectToHandle.Remove(res);
                        };
                    }
                }
            }

            if (handle.IsDone)
                Attach(handle);
            else
                handle.Completed += Attach;
        }

        public AsyncOperationHandle<IList<TObject>> LoadAssetsAsync<TObject>(IList<IResourceLocation> locations, Action<TObject> callback, bool releaseDependenciesOnFailure)
        {
            EnsureInitialized();
            if (locations == null || locations.Count == 0)
                return m_ResourceManager.CreateCompletedOperation<IList<TObject>>(new List<TObject>(), string.Empty);
            return m_ResourceManager.ProvideResources(locations, releaseDependenciesOnFailure, callback);
        }

        public AsyncOperationHandle<IList<TObject>> LoadAssetsAsync<TObject>(IEnumerable keys, Action<TObject> callback, Addressables.MergeMode mode, bool releaseDependenciesOnFailure)
        {
            EnsureInitialized();
            if (!GetResourceLocations(keys, typeof(TObject), mode, out var locs) || locs == null || locs.Count == 0)
                return m_ResourceManager.CreateCompletedOperationWithException<IList<TObject>>(null, new InvalidKeyException(keys, typeof(TObject), mode));
            return m_ResourceManager.ProvideResources(locs, releaseDependenciesOnFailure, callback);
        }

        public AsyncOperationHandle<IList<TObject>> LoadAssetsAsync<TObject>(object key, Action<TObject> callback, bool releaseDependenciesOnFailure)
        {
            EnsureInitialized();
            if (key is IList<IResourceLocation> locList)
                return LoadAssetsAsync(locList, callback, releaseDependenciesOnFailure);
            if (!GetResourceLocations(key, typeof(TObject), out var locs) || locs == null || locs.Count == 0)
                return m_ResourceManager.CreateCompletedOperationWithException<IList<TObject>>(null, new InvalidKeyException(key, typeof(TObject)));
            return m_ResourceManager.ProvideResources(locs, releaseDependenciesOnFailure, callback);
        }

        public AsyncOperationHandle<GameObject> InstantiateAsync(IResourceLocation location, InstantiationParameters instantiateParameters, bool trackHandle = true)
        {
            EnsureInitialized();
            if (location == null)
                return m_ResourceManager.CreateCompletedOperationWithException<GameObject>(null, new InvalidKeyException(null, typeof(GameObject)));

            var handle = m_ResourceManager.ProvideInstance(m_InstanceProvider, location, instantiateParameters);
            if (trackHandle)
            {
                void RegisterInstance(AsyncOperationHandle<GameObject> h)
                {
                    if (h.Status == AsyncOperationStatus.Succeeded && h.Result != null)
                    {
                        var go = h.Result;
                        m_ResultToHandle[go] = h;
                        var notifier = go.AddComponent<InstanceDestroyNotifier>();
                        notifier.hideFlags = HideFlags.HideInInspector;
                        notifier.OnDestroyed = destroyedGo =>
                        {
                            if (m_ResultToHandle.TryGetValue(destroyedGo, out var tracked))
                            {
                                m_ResultToHandle.Remove(destroyedGo);
                                if (tracked.IsValid())
                                    m_ResourceManager.Release(tracked);
                            }
                        };
                    }
                }

                if (handle.IsDone)
                    RegisterInstance(handle);
                else
                    handle.Completed += RegisterInstance;
            }
            else
            {
                handle.ReleaseHandleOnCompletion();
            }
            return handle;
        }

        public AsyncOperationHandle<GameObject> InstantiateAsync(object key, InstantiationParameters instantiateParameters, bool trackHandle = true)
        {
            EnsureInitialized();
            if (key is IResourceLocation directLoc)
                return InstantiateAsync(directLoc, instantiateParameters, trackHandle);

            if (!GetResourceLocations(key, typeof(GameObject), out var locs) || locs == null || locs.Count == 0)
                return m_ResourceManager.CreateCompletedOperationWithException<GameObject>(null, new InvalidKeyException(key, typeof(GameObject)));

            return InstantiateAsync(locs[0], instantiateParameters, trackHandle);
        }

        public bool ReleaseInstance(GameObject instance)
        {
            if (instance == null)
                return false;
            if (!m_ResultToHandle.TryGetValue(instance, out var handle))
                return false;
            m_ResultToHandle.Remove(instance);
            var notifier = instance.GetComponent<InstanceDestroyNotifier>();
            if (notifier != null)
                notifier.OnDestroyed = null;
            if (handle.IsValid())
                m_ResourceManager.Release(handle);
            return true;
        }

        public bool ReleaseInstance(AsyncOperationHandle handle)
        {
            if (!handle.IsValid())
                return false;
            if (handle.IsDone && handle.Result is GameObject go && m_ResultToHandle.ContainsKey(go))
                return ReleaseInstance(go);
            m_ResourceManager.Release(handle);
            return true;
        }

        public void Release<TObject>(TObject obj)
        {
            if (obj == null)
                return;
            if (m_ObjectToHandle.TryGetValue(obj, out var handle))
            {
                if (handle.IsValid())
                    m_ResourceManager.Release(handle);
                if (!handle.IsValid())
                    m_ObjectToHandle.Remove(obj);
            }
        }

        public void Release(AsyncOperationHandle handle)
        {
            if (!handle.IsValid())
                return;
            object res = (handle.IsDone && handle.Status == AsyncOperationStatus.Succeeded) ? handle.Result : null;
            m_ResourceManager.Release(handle);
            if (!handle.IsValid() && res != null && m_ObjectToHandle.TryGetValue(res, out var tracked) && tracked.Equals(handle))
                m_ObjectToHandle.Remove(res);
        }

        public AsyncOperationHandle<SceneInstance> LoadSceneAsync(IResourceLocation location, LoadSceneParameters loadSceneParameters, SceneReleaseMode releaseMode, bool activateOnLoad, int priority)
        {
            EnsureInitialized();
            if (location == null)
                return m_ResourceManager.CreateCompletedOperationWithException<SceneInstance>(default, new InvalidKeyException(null, typeof(SceneInstance)));
            return m_ResourceManager.ProvideScene(m_SceneProvider, location, loadSceneParameters, releaseMode, activateOnLoad, priority);
        }

        public AsyncOperationHandle<SceneInstance> LoadSceneAsync(object key, LoadSceneParameters loadSceneParameters, SceneReleaseMode releaseMode, bool activateOnLoad, int priority)
        {
            EnsureInitialized();
            if (key is IResourceLocation directLoc)
                return LoadSceneAsync(directLoc, loadSceneParameters, releaseMode, activateOnLoad, priority);
            if (!GetResourceLocations(key, typeof(SceneInstance), out var locs) || locs == null || locs.Count == 0)
                return m_ResourceManager.CreateCompletedOperationWithException<SceneInstance>(default, new InvalidKeyException(key, typeof(SceneInstance)));
            return LoadSceneAsync(locs[0], loadSceneParameters, releaseMode, activateOnLoad, priority);
        }

        public AsyncOperationHandle<SceneInstance> UnloadSceneAsync(AsyncOperationHandle<SceneInstance> handle, UnloadSceneOptions unloadOptions, bool autoReleaseHandle)
        {
            var op = m_SceneProvider.ReleaseScene(m_ResourceManager, handle, unloadOptions);
            if (autoReleaseHandle)
                op.ReleaseHandleOnCompletion();
            return op;
        }

        public AsyncOperationHandle<SceneInstance> UnloadSceneAsync(SceneInstance scene, UnloadSceneOptions unloadOptions, bool autoReleaseHandle)
        {
            var fakeHandle = m_ResourceManager.CreateCompletedOperation(scene, string.Empty);
            var op = m_SceneProvider.ReleaseScene(m_ResourceManager, fakeHandle, unloadOptions);
            if (autoReleaseHandle)
                op.ReleaseHandleOnCompletion();
            return op;
        }

        public AsyncOperationHandle<long> GetDownloadSizeAsync(object key)
        {
            EnsureInitialized();
            if (key is IEnumerable enumerable && !(key is string))
                return GetDownloadSizeAsync(enumerable);

            if (!GetResourceLocations(key, null, out var locs) || locs == null || locs.Count == 0)
                return m_ResourceManager.CreateCompletedOperationWithException<long>(0L, new InvalidKeyException(key, typeof(object)));
            return ComputeDownloadSize(locs);
        }

        public AsyncOperationHandle<long> GetDownloadSizeAsync(IEnumerable keys)
        {
            EnsureInitialized();
            if (keys == null)
                return m_ResourceManager.CreateCompletedOperationWithException<long>(0L, new InvalidKeyException(null, typeof(object)));
            if (keys is string singleKey)
                return GetDownloadSizeAsync((object)singleKey);

            List<IResourceLocation> allLocations = null;
            foreach (var key in keys)
            {
                if (key is IResourceLocation directLoc)
                {
                    if (allLocations == null)
                        allLocations = new List<IResourceLocation>();
                    allLocations.Add(directLoc);
                    continue;
                }

                if (key is IList<IResourceLocation> directList)
                {
                    for (int i = 0; i < directList.Count; i++)
                    {
                        var dl = directList[i];
                        if (dl != null)
                        {
                            if (allLocations == null)
                                allLocations = new List<IResourceLocation>();
                            allLocations.Add(dl);
                        }
                    }
                    continue;
                }

                if (!GetResourceLocations(key, null, out var locs) || locs == null || locs.Count == 0)
                    return m_ResourceManager.CreateCompletedOperationWithException<long>(0L, new InvalidKeyException(key, typeof(object)));

                if (allLocations == null)
                    allLocations = new List<IResourceLocation>(locs.Count);
                for (int i = 0; i < locs.Count; i++)
                    allLocations.Add(locs[i]);
            }

            if (allLocations == null || allLocations.Count == 0)
                return m_ResourceManager.CreateCompletedOperation(0L, string.Empty);

            return ComputeDownloadSize(allLocations);
        }

        private AsyncOperationHandle<long> ComputeDownloadSize(IList<IResourceLocation> locations)
        {
            long total = 0L;
            var visited = new HashSet<IResourceLocation>(m_LocationComparer);
            void Accumulate(IResourceLocation loc)
            {
                if (loc == null || !visited.Add(loc))
                    return;
                if (loc.Data is ILocationSizeData sizeData)
                    total += sizeData.ComputeSize(loc, m_ResourceManager);
                if (loc.HasDependencies && loc.Dependencies != null)
                {
                    for (int i = 0; i < loc.Dependencies.Count; i++)
                        Accumulate(loc.Dependencies[i]);
                }
            }

            for (int i = 0; i < locations.Count; i++)
                Accumulate(locations[i]);

            return m_ResourceManager.CreateCompletedOperation(total, string.Empty);
        }

        public AsyncOperationHandle DownloadDependenciesAsync(IList<IResourceLocation> locations, bool autoReleaseHandle)
        {
            EnsureInitialized();
            var depLocs = new List<IResourceLocation>();
            var visited = new HashSet<IResourceLocation>(m_LocationComparer);
            if (locations != null)
            {
                for (int i = 0; i < locations.Count; i++)
                {
                    var loc = locations[i];
                    if (loc != null && loc.HasDependencies && loc.Dependencies != null)
                    {
                        for (int d = 0; d < loc.Dependencies.Count; d++)
                        {
                            var dep = loc.Dependencies[d];
                            if (dep != null && visited.Add(dep))
                                depLocs.Add(dep is DownloadOnlyLocation ? dep : new DownloadOnlyLocation(dep));
                        }
                    }
                }
            }
            var op = m_ResourceManager.CreateGroupOperation<object>(depLocs);
            if (autoReleaseHandle)
                op.ReleaseHandleOnCompletion();
            return op;
        }

        public AsyncOperationHandle DownloadDependenciesAsync(object key, bool autoReleaseHandle)
        {
            EnsureInitialized();
            if (!GetResourceLocations(key, null, out var locs) || locs == null)
                locs = Array.Empty<IResourceLocation>();
            return DownloadDependenciesAsync(locs, autoReleaseHandle);
        }

        public AsyncOperationHandle DownloadDependenciesAsync(IEnumerable keys, Addressables.MergeMode mode, bool autoReleaseHandle)
        {
            EnsureInitialized();
            if (!GetResourceLocations(keys, null, mode, out var locs) || locs == null)
                locs = Array.Empty<IResourceLocation>();
            return DownloadDependenciesAsync(locs, autoReleaseHandle);
        }

        public AsyncOperationHandle<bool> ClearDependencyCacheAsync(IList<IResourceLocation> locations, bool autoReleaseHandle)
        {
            bool cleared = true;
            if (locations != null)
            {
                for (int i = 0; i < locations.Count; i++)
                {
                    if (locations[i]?.Data is AssetBundleRequestOptions opts && !string.IsNullOrEmpty(opts.BundleName))
                        cleared &= Caching.ClearAllCachedVersions(opts.BundleName);
                }
            }
            var h = m_ResourceManager.CreateCompletedOperation(cleared, string.Empty);
            if (autoReleaseHandle)
                h.ReleaseHandleOnCompletion();
            return h;
        }

        public AsyncOperationHandle<bool> ClearDependencyCacheAsync(object key, bool autoReleaseHandle)
        {
            EnsureInitialized();
            GetResourceLocations(key, null, out var locs);
            return ClearDependencyCacheAsync(locs, autoReleaseHandle);
        }

        public AsyncOperationHandle<bool> ClearDependencyCacheAsync(IEnumerable keys, bool autoReleaseHandle)
        {
            EnsureInitialized();
            GetResourceLocations(keys, null, Addressables.MergeMode.Union, out var locs);
            return ClearDependencyCacheAsync(locs, autoReleaseHandle);
        }

        public AsyncOperationHandle<bool> CleanBundleCache(IEnumerable<string> catalogIds = null)
        {
            return m_ResourceManager.CreateCompletedOperation(true, string.Empty);
        }

        public AsyncOperationHandle<IResourceLocator> LoadContentCatalogAsync(string catalogPath, bool autoReleaseHandle, string providerSuffix = null)
        {
            if (string.IsNullOrEmpty(catalogPath))
                return m_ResourceManager.CreateCompletedOperationWithException<IResourceLocator>(null, new ArgumentException("catalogPath cannot be null or empty.", nameof(catalogPath)));

            string resolvedPath = Addressables.ResolveInternalId(catalogPath);
            var catLocation = new ResourceLocationBase(resolvedPath, resolvedPath, typeof(ContentCatalogProvider).FullName, typeof(ContentCatalogData));
            var loadOp = m_ResourceManager.ProvideResource<ContentCatalogData>(catLocation);

            var chainOp = m_ResourceManager.CreateChainOperation(loadOp, dep =>
            {
                if (dep.Status != AsyncOperationStatus.Succeeded || dep.Result == null)
                    return m_ResourceManager.CreateCompletedOperationWithException<IResourceLocator>(null, dep.OperationException ?? new OperationException($"Failed to load content catalog at {resolvedPath}"));

                var catData = dep.Result;
                RegisterCatalogProviders(catData, providerSuffix);
                var locator = catData.CreateLocator(providerSuffix);
                AddResourceLocator(locator, catData.LocalHash ?? catData.BuildResultHash, catLocation);
                return m_ResourceManager.CreateCompletedOperation(locator, string.Empty);
            }, true);

            loadOp.Release();
            if (autoReleaseHandle)
                chainOp.ReleaseHandleOnCompletion();
            return chainOp;
        }

        private void RegisterCatalogProviders(ContentCatalogData catData, string providerSuffix)
        {
            if (catData.ResourceProviderData == null)
                return;
            for (int i = 0; i < catData.ResourceProviderData.Count; i++)
            {
                var pData = catData.ResourceProviderData[i];
                string id = string.IsNullOrEmpty(providerSuffix) ? pData.Id : pData.Id + providerSuffix;
                bool exists = false;
                for (int j = 0; j < m_ResourceManager.ResourceProviders.Count; j++)
                {
                    if (string.Equals(m_ResourceManager.ResourceProviders[j].ProviderId, id, StringComparison.Ordinal))
                    {
                        exists = true;
                        break;
                    }
                }
                if (!exists)
                {
                    var inst = pData.CreateInstance<IResourceProvider>(id);
                    if (inst != null)
                        m_ResourceManager.ResourceProviders.Add(inst);
                }
            }
        }

        public AsyncOperationHandle<List<string>> CheckForCatalogUpdates(bool autoReleaseHandle = true)
        {
            EnsureInitialized();
            var h = m_ResourceManager.CreateCompletedOperation(new List<string>(), string.Empty);
            if (autoReleaseHandle)
                h.ReleaseHandleOnCompletion();
            return h;
        }

        public AsyncOperationHandle<List<IResourceLocator>> UpdateCatalogs(bool autoCleanBundleCache, IEnumerable<string> catalogs = null, bool autoReleaseHandle = true)
        {
            EnsureInitialized();
            var list = new List<IResourceLocator>();
            var h = m_ResourceManager.CreateCompletedOperation(list, string.Empty);
            if (autoReleaseHandle)
                h.ReleaseHandleOnCompletion();
            return h;
        }
    }

    public static class Addressables
    {
        public enum MergeMode
        {
            None = 0,
            UseFirst = 0,
            Union = 1,
            Intersection = 2
        }

        public const string kAddressablesRuntimeDataPath = "AddressablesRuntimeDataPath";
        public const string kAddressablesRuntimeBuildLogPath = "AddressablesRuntimeBuildLog";

        public static string LibraryPath = "Library/com.unity.addressables/";
        public static string BuildReportPath = "Library/com.unity.addressables/BuildReports/";

        internal static bool reinitializeAddressables = true;
        internal static AddressablesImpl m_AddressablesInstance = new AddressablesImpl();
        internal static Func<ResourceManager, IResourceLocator> s_EditorFastModeLocatorFactory;
        internal static Func<string> s_EditorPackedPlayModeSettingsPathProvider;
        private static bool s_AttemptedEditorHookDiscovery;

        private static void EnsureEditorHooksDiscovered()
        {
#if UNITY_EDITOR
            if ((s_EditorFastModeLocatorFactory == null || s_EditorPackedPlayModeSettingsPathProvider == null) && !s_AttemptedEditorHookDiscovery)
            {
                s_AttemptedEditorHookDiscovery = true;
                var assemblies = AppDomain.CurrentDomain.GetAssemblies();
                for (int i = 0; i < assemblies.Length; i++)
                {
                    var t = assemblies[i].GetType("UnityEditor.AddressableAssets.Build.DataBuilders.BuildScriptFastMode", false);
                    if (t != null)
                    {
                        var mi = t.GetMethod("EnsureEditorPlayModeHookRegistered", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public);
                        mi?.Invoke(null, null);
                        break;
                    }
                }
            }
#endif
        }

        internal static IResourceLocator TryCreateEditorPlayModeLocator(ResourceManager rm)
        {
#if UNITY_EDITOR
            EnsureEditorHooksDiscovered();
            return s_EditorFastModeLocatorFactory != null ? s_EditorFastModeLocatorFactory(rm) : null;
#else
            return null;
#endif
        }

        internal static string TryGetEditorPackedPlayModeSettingsPath()
        {
#if UNITY_EDITOR
            EnsureEditorHooksDiscovered();
            return s_EditorPackedPlayModeSettingsPathProvider != null ? s_EditorPackedPlayModeSettingsPathProvider() : null;
#else
            return null;
#endif
        }

        internal static void ResetRuntimeInstance()
        {
            AddressablesRuntimeProperties.ClearCachedPropertyValues();
            if (m_AddressablesInstance != null)
                m_AddressablesInstance.ResourceManager?.Dispose();
            m_AddressablesInstance = new AddressablesImpl();
        }

        private static AddressablesImpl m_Addressables
        {
            get
            {
                if (m_AddressablesInstance == null)
                    m_AddressablesInstance = new AddressablesImpl();
                return m_AddressablesInstance;
            }
        }

        internal static AddressablesImpl Instance => m_Addressables;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticState()
        {
            ResetRuntimeInstance();
        }

        public static string Version => "2.9.1";
        public static string StreamingAssetsSubFolder => "aa";
        public static string BuildPath => LibraryPath + StreamingAssetsSubFolder + "/" + PlatformMappingService.GetPlatformPathSubFolder();
        public static string PlayerBuildDataPath => Application.streamingAssetsPath + "/" + StreamingAssetsSubFolder;
        public static string RuntimePath => PlayerBuildDataPath;

        public static ResourceManager ResourceManager => m_Addressables.ResourceManager;
        public static IInstanceProvider InstanceProvider => m_Addressables.InstanceProvider;
        public static IEnumerable<IResourceLocator> ResourceLocators => m_Addressables.ResourceLocators;

        public static Func<IResourceLocation, string> InternalIdTransformFunc
        {
            get => m_Addressables.InternalIdTransformFunc;
            set => m_Addressables.InternalIdTransformFunc = value;
        }

        public static Action<UnityWebRequest> WebRequestOverride
        {
            get => m_Addressables.WebRequestOverride;
            set => m_Addressables.WebRequestOverride = value;
        }

        public static string ResolveInternalId(string id)
        {
            return AddressablesRuntimeProperties.EvaluateString(id);
        }

        public static AsyncOperationHandle<IResourceLocator> InitializeAsync()
        {
            return m_Addressables.InitializeAsync(false);
        }

        public static AsyncOperationHandle<IResourceLocator> InitializeAsync(bool autoReleaseHandle)
        {
            return m_Addressables.InitializeAsync(autoReleaseHandle);
        }

        public static AsyncOperationHandle<IList<IResourceLocation>> LoadResourceLocationsAsync(IEnumerable keys, MergeMode mode, Type type = null)
        {
            return m_Addressables.LoadResourceLocationsAsync(keys, mode, type);
        }

        public static AsyncOperationHandle<IList<IResourceLocation>> LoadResourceLocationsAsync(object key, Type type = null)
        {
            return m_Addressables.LoadResourceLocationsAsync(key, type);
        }

        public static AsyncOperationHandle<TObject> LoadAssetAsync<TObject>(IResourceLocation location)
        {
            return m_Addressables.LoadAssetAsync<TObject>(location);
        }

        public static AsyncOperationHandle<TObject> LoadAssetAsync<TObject>(object key)
        {
            return m_Addressables.LoadAssetAsync<TObject>(key);
        }

        public static AsyncOperationHandle<IList<TObject>> LoadAssetsAsync<TObject>(IList<IResourceLocation> locations, Action<TObject> callback)
        {
            return m_Addressables.LoadAssetsAsync(locations, callback, true);
        }

        public static AsyncOperationHandle<IList<TObject>> LoadAssetsAsync<TObject>(IList<IResourceLocation> locations, Action<TObject> callback, bool releaseDependenciesOnFailure)
        {
            return m_Addressables.LoadAssetsAsync(locations, callback, releaseDependenciesOnFailure);
        }

        public static AsyncOperationHandle<IList<TObject>> LoadAssetsAsync<TObject>(IEnumerable keys, Action<TObject> callback, MergeMode mode)
        {
            return m_Addressables.LoadAssetsAsync(keys, callback, mode, true);
        }

        public static AsyncOperationHandle<IList<TObject>> LoadAssetsAsync<TObject>(IEnumerable keys, Action<TObject> callback, MergeMode mode, bool releaseDependenciesOnFailure)
        {
            return m_Addressables.LoadAssetsAsync(keys, callback, mode, releaseDependenciesOnFailure);
        }

        public static AsyncOperationHandle<IList<TObject>> LoadAssetsAsync<TObject>(object key, Action<TObject> callback)
        {
            return m_Addressables.LoadAssetsAsync(key, callback, true);
        }

        public static AsyncOperationHandle<IList<TObject>> LoadAssetsAsync<TObject>(object key, Action<TObject> callback, bool releaseDependenciesOnFailure)
        {
            return m_Addressables.LoadAssetsAsync(key, callback, releaseDependenciesOnFailure);
        }

        public static AsyncOperationHandle<IList<TObject>> LoadAssetsAsync<TObject>(string key, Action<TObject> callback = null)
        {
            return m_Addressables.LoadAssetsAsync((object)key, callback, true);
        }

        public static AsyncOperationHandle<IList<TObject>> LoadAssetsAsync<TObject>(string key, bool releaseDependenciesOnFailure, Action<TObject> callback = null)
        {
            return m_Addressables.LoadAssetsAsync((object)key, callback, releaseDependenciesOnFailure);
        }

        public static AsyncOperationHandle<GameObject> InstantiateAsync(IResourceLocation location, Transform parent = null, bool instantiateInWorldSpace = false, bool trackHandle = true)
        {
            return m_Addressables.InstantiateAsync(location, new InstantiationParameters(parent, instantiateInWorldSpace), trackHandle);
        }

        public static AsyncOperationHandle<GameObject> InstantiateAsync(IResourceLocation location, Vector3 position, Quaternion rotation, Transform parent = null, bool trackHandle = true)
        {
            return m_Addressables.InstantiateAsync(location, new InstantiationParameters(position, rotation, parent), trackHandle);
        }

        public static AsyncOperationHandle<GameObject> InstantiateAsync(object key, Transform parent = null, bool instantiateInWorldSpace = false, bool trackHandle = true)
        {
            return m_Addressables.InstantiateAsync(key, new InstantiationParameters(parent, instantiateInWorldSpace), trackHandle);
        }

        public static AsyncOperationHandle<GameObject> InstantiateAsync(object key, Vector3 position, Quaternion rotation, Transform parent = null, bool trackHandle = true)
        {
            return m_Addressables.InstantiateAsync(key, new InstantiationParameters(position, rotation, parent), trackHandle);
        }

        public static AsyncOperationHandle<GameObject> InstantiateAsync(object key, InstantiationParameters instantiateParameters, bool trackHandle = true)
        {
            return m_Addressables.InstantiateAsync(key, instantiateParameters, trackHandle);
        }

        public static AsyncOperationHandle<GameObject> InstantiateAsync(IResourceLocation location, InstantiationParameters instantiateParameters, bool trackHandle = true)
        {
            return m_Addressables.InstantiateAsync(location, instantiateParameters, trackHandle);
        }

        public static void Release<TObject>(TObject obj)
        {
            m_Addressables.Release(obj);
        }

        public static void Release<TObject>(AsyncOperationHandle<TObject> handle)
        {
            m_Addressables.Release((AsyncOperationHandle)handle);
        }

        public static void Release(AsyncOperationHandle handle)
        {
            m_Addressables.Release(handle);
        }

        public static bool ReleaseInstance(GameObject instance)
        {
            return m_Addressables.ReleaseInstance(instance);
        }

        public static bool ReleaseInstance(AsyncOperationHandle handle)
        {
            return m_Addressables.ReleaseInstance(handle);
        }

        public static bool ReleaseInstance(AsyncOperationHandle<GameObject> handle)
        {
            return m_Addressables.ReleaseInstance((AsyncOperationHandle)handle);
        }

        public static AsyncOperationHandle<SceneInstance> LoadSceneAsync(object key, LoadSceneMode loadMode = LoadSceneMode.Single, bool activateOnLoad = true, int priority = 100, SceneReleaseMode releaseMode = SceneReleaseMode.ReleaseSceneWhenSceneUnloaded)
        {
            return m_Addressables.LoadSceneAsync(key, new LoadSceneParameters(loadMode), releaseMode, activateOnLoad, priority);
        }

        public static AsyncOperationHandle<SceneInstance> LoadSceneAsync(object key, LoadSceneMode loadMode, SceneReleaseMode releaseMode, bool activateOnLoad = true, int priority = 100)
        {
            return m_Addressables.LoadSceneAsync(key, new LoadSceneParameters(loadMode), releaseMode, activateOnLoad, priority);
        }

        public static AsyncOperationHandle<SceneInstance> LoadSceneAsync(object key, LoadSceneParameters loadSceneParameters, bool activateOnLoad = true, int priority = 100)
        {
            return m_Addressables.LoadSceneAsync(key, loadSceneParameters, SceneReleaseMode.ReleaseSceneWhenSceneUnloaded, activateOnLoad, priority);
        }

        public static AsyncOperationHandle<SceneInstance> LoadSceneAsync(object key, LoadSceneParameters loadSceneParameters, SceneReleaseMode releaseMode, bool activateOnLoad = true, int priority = 100)
        {
            return m_Addressables.LoadSceneAsync(key, loadSceneParameters, releaseMode, activateOnLoad, priority);
        }

        public static AsyncOperationHandle<SceneInstance> LoadSceneAsync(IResourceLocation location, LoadSceneMode loadMode = LoadSceneMode.Single, bool activateOnLoad = true, int priority = 100)
        {
            return m_Addressables.LoadSceneAsync(location, new LoadSceneParameters(loadMode), SceneReleaseMode.ReleaseSceneWhenSceneUnloaded, activateOnLoad, priority);
        }

        public static AsyncOperationHandle<SceneInstance> LoadSceneAsync(IResourceLocation location, LoadSceneMode loadMode, SceneReleaseMode releaseMode, bool activateOnLoad = true, int priority = 100)
        {
            return m_Addressables.LoadSceneAsync(location, new LoadSceneParameters(loadMode), releaseMode, activateOnLoad, priority);
        }

        public static AsyncOperationHandle<SceneInstance> LoadSceneAsync(IResourceLocation location, LoadSceneParameters loadSceneParameters, bool activateOnLoad = true, int priority = 100)
        {
            return m_Addressables.LoadSceneAsync(location, loadSceneParameters, SceneReleaseMode.ReleaseSceneWhenSceneUnloaded, activateOnLoad, priority);
        }

        public static AsyncOperationHandle<SceneInstance> LoadSceneAsync(IResourceLocation location, LoadSceneParameters loadSceneParameters, SceneReleaseMode releaseMode, bool activateOnLoad = true, int priority = 100)
        {
            return m_Addressables.LoadSceneAsync(location, loadSceneParameters, releaseMode, activateOnLoad, priority);
        }

        public static AsyncOperationHandle<SceneInstance> UnloadSceneAsync(SceneInstance scene, UnloadSceneOptions unloadOptions, bool autoReleaseHandle = true)
        {
            return m_Addressables.UnloadSceneAsync(scene, unloadOptions, autoReleaseHandle);
        }

        public static AsyncOperationHandle<SceneInstance> UnloadSceneAsync(SceneInstance scene, bool autoReleaseHandle = true)
        {
            return m_Addressables.UnloadSceneAsync(scene, UnloadSceneOptions.None, autoReleaseHandle);
        }

        public static AsyncOperationHandle<SceneInstance> UnloadSceneAsync(AsyncOperationHandle handle, bool autoReleaseHandle = true)
        {
            if (!handle.IsValid())
                return ResourceManager.CreateCompletedOperationWithException<SceneInstance>(default, new InvalidOperationException("Cannot unload scene from an invalid AsyncOperationHandle."));
            return m_Addressables.UnloadSceneAsync(handle.Convert<SceneInstance>(), UnloadSceneOptions.None, autoReleaseHandle);
        }

        public static AsyncOperationHandle<SceneInstance> UnloadSceneAsync(AsyncOperationHandle handle, UnloadSceneOptions unloadOptions, bool autoReleaseHandle = true)
        {
            if (!handle.IsValid())
                return ResourceManager.CreateCompletedOperationWithException<SceneInstance>(default, new InvalidOperationException("Cannot unload scene from an invalid AsyncOperationHandle."));
            return m_Addressables.UnloadSceneAsync(handle.Convert<SceneInstance>(), unloadOptions, autoReleaseHandle);
        }

        public static AsyncOperationHandle<SceneInstance> UnloadSceneAsync(AsyncOperationHandle<SceneInstance> handle, bool autoReleaseHandle = true)
        {
            return m_Addressables.UnloadSceneAsync(handle, UnloadSceneOptions.None, autoReleaseHandle);
        }

        public static AsyncOperationHandle<long> GetDownloadSizeAsync(object key)
        {
            return m_Addressables.GetDownloadSizeAsync(key);
        }

        public static AsyncOperationHandle<long> GetDownloadSizeAsync(string key)
        {
            return m_Addressables.GetDownloadSizeAsync((object)key);
        }

        public static AsyncOperationHandle<long> GetDownloadSizeAsync(IEnumerable keys)
        {
            return m_Addressables.GetDownloadSizeAsync(keys);
        }

        public static AsyncOperationHandle DownloadDependenciesAsync(object key, bool autoReleaseHandle = false)
        {
            return m_Addressables.DownloadDependenciesAsync(key, autoReleaseHandle);
        }

        public static AsyncOperationHandle DownloadDependenciesAsync(IList<IResourceLocation> locations, bool autoReleaseHandle = false)
        {
            return m_Addressables.DownloadDependenciesAsync(locations, autoReleaseHandle);
        }

        public static AsyncOperationHandle DownloadDependenciesAsync(IEnumerable keys, MergeMode mode, bool autoReleaseHandle = false)
        {
            return m_Addressables.DownloadDependenciesAsync(keys, mode, autoReleaseHandle);
        }

        public static void ClearDependencyCacheAsync(object key)
        {
            m_Addressables.ClearDependencyCacheAsync(key, true);
        }

        public static void ClearDependencyCacheAsync(IList<IResourceLocation> locations)
        {
            m_Addressables.ClearDependencyCacheAsync(locations, true);
        }

        public static void ClearDependencyCacheAsync(IEnumerable keys)
        {
            m_Addressables.ClearDependencyCacheAsync(keys, true);
        }

        public static void ClearDependencyCacheAsync(string key)
        {
            m_Addressables.ClearDependencyCacheAsync((object)key, true);
        }

        public static AsyncOperationHandle<bool> ClearDependencyCacheAsync(object key, bool autoReleaseHandle)
        {
            return m_Addressables.ClearDependencyCacheAsync(key, autoReleaseHandle);
        }

        public static AsyncOperationHandle<bool> ClearDependencyCacheAsync(IList<IResourceLocation> locations, bool autoReleaseHandle)
        {
            return m_Addressables.ClearDependencyCacheAsync(locations, autoReleaseHandle);
        }

        public static AsyncOperationHandle<bool> ClearDependencyCacheAsync(IEnumerable keys, bool autoReleaseHandle)
        {
            return m_Addressables.ClearDependencyCacheAsync(keys, autoReleaseHandle);
        }

        public static AsyncOperationHandle<bool> ClearDependencyCacheAsync(string key, bool autoReleaseHandle)
        {
            return m_Addressables.ClearDependencyCacheAsync((object)key, autoReleaseHandle);
        }

        public static AsyncOperationHandle<bool> CleanBundleCache(IEnumerable<string> catalogsIds = null)
        {
            return m_Addressables.CleanBundleCache(catalogsIds);
        }

        public static ResourceLocatorInfo GetLocatorInfo(string locatorId)
        {
            return m_Addressables.GetLocatorInfo(locatorId);
        }

        public static ResourceLocatorInfo GetLocatorInfo(IResourceLocator locator)
        {
            return m_Addressables.GetLocatorInfo(locator);
        }

        public static void AddResourceLocator(IResourceLocator locator, string localCatalogHash = null, IResourceLocation remoteCatalogLocation = null)
        {
            m_Addressables.AddResourceLocator(locator, localCatalogHash, remoteCatalogLocation);
        }

        public static void RemoveResourceLocator(IResourceLocator locator)
        {
            m_Addressables.RemoveResourceLocator(locator);
        }

        public static void ClearResourceLocators()
        {
            m_Addressables.ClearResourceLocators();
        }

        public static AsyncOperationHandle<List<string>> CheckForCatalogUpdates(bool autoReleaseHandle = true)
        {
            return m_Addressables.CheckForCatalogUpdates(autoReleaseHandle);
        }

        public static AsyncOperationHandle<List<IResourceLocator>> UpdateCatalogs(IEnumerable<string> catalogs = null, bool autoReleaseHandle = true)
        {
            return m_Addressables.UpdateCatalogs(true, catalogs, autoReleaseHandle);
        }

        public static AsyncOperationHandle<List<IResourceLocator>> UpdateCatalogs(bool autoCleanBundleCache, IEnumerable<string> catalogs = null, bool autoReleaseHandle = true)
        {
            return m_Addressables.UpdateCatalogs(autoCleanBundleCache, catalogs, autoReleaseHandle);
        }

        public static AsyncOperationHandle<IResourceLocator> LoadContentCatalogAsync(string catalogPath, string providerSuffix = null)
        {
            return m_Addressables.LoadContentCatalogAsync(catalogPath, false, providerSuffix);
        }

        public static AsyncOperationHandle<IResourceLocator> LoadContentCatalogAsync(string catalogPath, bool autoReleaseHandle, string providerSuffix = null)
        {
            return m_Addressables.LoadContentCatalogAsync(catalogPath, autoReleaseHandle, providerSuffix);
        }

        public static ResourceLocationBase CreateCatalogLocationWithHashDependencies<T>(string remoteCatalogPath) where T : IResourceProvider
        {
            string hashPath = Path.ChangeExtension(remoteCatalogPath, ".hash");
            return CreateCatalogLocationWithHashDependencies<T>(remoteCatalogPath, hashPath);
        }

        public static ResourceLocationBase CreateCatalogLocationWithHashDependencies<T>(string remoteCatalogPath, string remoteHashPath) where T : IResourceProvider
        {
            var hashLoc = new ResourceLocationBase(remoteHashPath, remoteHashPath, typeof(TextDataProvider).FullName, typeof(string));
            return new ResourceLocationBase(remoteCatalogPath, remoteCatalogPath, typeof(T).FullName, typeof(ContentCatalogData), hashLoc);
        }

        public static ResourceLocationBase CreateCatalogLocationWithHashDependencies<T>(IResourceLocation remoteCatalogLocation) where T : IResourceProvider
        {
            if (remoteCatalogLocation == null)
                return null;
            return CreateCatalogLocationWithHashDependencies<T>(remoteCatalogLocation.InternalId);
        }

        public static void Log(string msg) => Debug.Log(msg);
        public static void LogFormat(string format, params object[] args) => Debug.LogFormat(format, args);
        public static void LogWarning(string msg) => Debug.LogWarning(msg);
        public static void LogWarningFormat(string format, params object[] args) => Debug.LogWarningFormat(format, args);
        public static void LogError(string msg) => Debug.LogError(msg);
        public static void LogErrorFormat(string format, params object[] args) => Debug.LogErrorFormat(format, args);
        public static void LogException(AsyncOperationHandle op, Exception ex)
        {
            if (ex != null)
                Debug.LogException(ex);
        }
        public static void LogException(Exception ex)
        {
            if (ex != null)
                Debug.LogException(ex);
        }
    }
}
