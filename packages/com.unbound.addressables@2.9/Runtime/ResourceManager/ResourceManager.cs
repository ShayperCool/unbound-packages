using System;
using System.Collections.Generic;
using UnityEngine.Networking;
using UnityEngine.ResourceManagement.AsyncOperations;
using UnityEngine.ResourceManagement.Exceptions;
using UnityEngine.ResourceManagement.ResourceLocations;
using UnityEngine.ResourceManagement.ResourceProviders;
using UnityEngine.ResourceManagement.Util;
using UnityEngine.SceneManagement;

namespace UnityEngine.ResourceManagement
{
    public interface IUpdateReceiver
    {
        void Update(float unscaledDeltaTime);
    }

    public class ResourceManager : IDisposable
    {
        public enum DiagnosticEventType
        {
            AsyncOperationFail = 0,
            AsyncOperationCreate = 1,
            AsyncOperationPercentComplete = 2,
            AsyncOperationComplete = 3,
            AsyncOperationReferenceCount = 4,
            AsyncOperationDestroy = 5
        }

        public static Action<AsyncOperationHandle, Exception> ExceptionHandler { get; set; }

        public Func<IResourceLocation, string> InternalIdTransformFunc { get; set; }
        public Action<UnityWebRequest> WebRequestOverride { get; set; }
        public CertificateHandler CertificateHandlerInstance { get; set; }
        public IAllocationStrategy Allocator { get; set; }
        public IList<IResourceProvider> ResourceProviders => m_ResourceProviders;

        private readonly List<IResourceProvider> m_ResourceProviders = new List<IResourceProvider>();
        private readonly Dictionary<int, IResourceProvider> m_ProviderMap = new Dictionary<int, IResourceProvider>();
        private readonly Dictionary<IOperationCacheKey, IAsyncOperation> m_AssetOperationCache = new Dictionary<IOperationCacheKey, IAsyncOperation>();
        private readonly HashSet<InstanceOperation> m_TrackedInstanceOperations = new HashSet<InstanceOperation>();
        private readonly List<IUpdateReceiver> m_UpdateReceivers = new List<IUpdateReceiver>();
        private readonly List<IUpdateReceiver> m_UpdateReceiversToAdd = new List<IUpdateReceiver>();
        private bool m_UpdatingReceivers;
        private readonly List<IAsyncOperation> m_DeferredCompleteCallbacks = new List<IAsyncOperation>();
        private readonly DelegateList<float> m_UpdateCallbacks = DelegateList<float>.CreateWithGlobalCache();
        private readonly Action<IAsyncOperation> m_ReleaseOpNonCached;
        private readonly Action<IAsyncOperation> m_ReleaseOpCached;
        private readonly Action<IAsyncOperation> m_ReleaseInstanceOp;
        private bool m_RegisteredForCallbacks;
        private bool m_Disposed;

        public ResourceManager(IAllocationStrategy alloc = null)
        {
            Allocator = alloc ?? new LRUCacheAllocationStrategy(1000, 1000, 100, 10);
            m_ReleaseOpNonCached = OnOperationDestroyNonCached;
            m_ReleaseOpCached = OnOperationDestroyCached;
            m_ReleaseInstanceOp = OnInstanceOperationDestroy;
        }

        public string TransformInternalId(IResourceLocation location)
        {
            if (location == null)
                return null;
            return InternalIdTransformFunc != null ? InternalIdTransformFunc(location) : location.InternalId;
        }

        public void AddUpdateReceiver(IUpdateReceiver receiver)
        {
            if (receiver == null)
                return;
            EnsureCallbackHooks();
            if (m_UpdatingReceivers)
            {
                if (!m_UpdateReceiversToAdd.Contains(receiver))
                    m_UpdateReceiversToAdd.Add(receiver);
            }
            else if (!m_UpdateReceivers.Contains(receiver))
            {
                m_UpdateReceivers.Add(receiver);
            }
        }

        public void RemoveUpdateReciever(IUpdateReceiver receiver)
        {
            if (receiver == null)
                return;
            if (m_UpdatingReceivers)
            {
                int idx = m_UpdateReceivers.IndexOf(receiver);
                if (idx >= 0)
                    m_UpdateReceivers[idx] = null;
                m_UpdateReceiversToAdd.Remove(receiver);
            }
            else
            {
                m_UpdateReceivers.Remove(receiver);
            }
        }

        private void EnsureCallbackHooks()
        {
            if (m_RegisteredForCallbacks || m_Disposed)
                return;
            if (Application.isPlaying)
            {
                MonoBehaviourCallbackHooks.Instance.OnUpdateDelegate += Update;
                m_RegisteredForCallbacks = true;
            }
        }

        internal void RegisterForDeferredCallback(IAsyncOperation op, bool incrementRefCount = true)
        {
            if (op == null)
                return;
            if (incrementRefCount)
                op.IncrementReferenceCount();
            m_DeferredCompleteCallbacks.Add(op);
            EnsureCallbackHooks();
        }

        public void Update(float unscaledDeltaTime)
        {
            m_UpdateCallbacks.Invoke(unscaledDeltaTime);

            if (m_UpdateReceivers.Count > 0)
            {
                m_UpdatingReceivers = true;
                for (int i = 0; i < m_UpdateReceivers.Count; i++)
                {
                    var r = m_UpdateReceivers[i];
                    if (r != null)
                    {
                        try
                        {
                            r.Update(unscaledDeltaTime);
                        }
                        catch (Exception ex)
                        {
                            Debug.LogException(ex);
                        }
                    }
                }
                m_UpdatingReceivers = false;

                for (int i = m_UpdateReceivers.Count - 1; i >= 0; i--)
                {
                    if (m_UpdateReceivers[i] == null)
                        m_UpdateReceivers.RemoveAt(i);
                }

                if (m_UpdateReceiversToAdd.Count > 0)
                {
                    for (int i = 0; i < m_UpdateReceiversToAdd.Count; i++)
                    {
                        if (!m_UpdateReceivers.Contains(m_UpdateReceiversToAdd[i]))
                            m_UpdateReceivers.Add(m_UpdateReceiversToAdd[i]);
                    }
                    m_UpdateReceiversToAdd.Clear();
                }
            }

            ExecuteDeferredCallbacks();
        }

        internal void ExecuteDeferredCallbacks()
        {
            if (m_DeferredCompleteCallbacks.Count == 0)
                return;
            int count = m_DeferredCompleteCallbacks.Count;
            for (int i = 0; i < count; i++)
            {
                var op = m_DeferredCompleteCallbacks[i];
                m_DeferredCompleteCallbacks[i] = null;
                if (op != null)
                {
                    op.InvokeCompletionEvent();
                    op.DecrementReferenceCount();
                }
            }
            if (m_DeferredCompleteCallbacks.Count == count)
                m_DeferredCompleteCallbacks.Clear();
            else
                m_DeferredCompleteCallbacks.RemoveRange(0, count);
        }

        public IResourceProvider GetResourceProvider(Type t, IResourceLocation location)
        {
            if (location == null)
                return null;

            Type reqType = t ?? location.ResourceType;
            int hash = (location.ProviderId != null ? location.ProviderId.GetHashCode() : 0) * 31 + (reqType != null ? reqType.GetHashCode() : 0);
            if (m_ProviderMap.TryGetValue(hash, out var cached) && m_ResourceProviders.Contains(cached))
            {
                if (string.IsNullOrEmpty(location.ProviderId) || string.Equals(cached.ProviderId, location.ProviderId, StringComparison.Ordinal))
                {
                    if (reqType == null || reqType == typeof(object) || cached.CanProvide(reqType, location))
                        return cached;
                }
            }

            for (int i = 0; i < m_ResourceProviders.Count; i++)
            {
                var p = m_ResourceProviders[i];
                if (p != null && string.Equals(p.ProviderId, location.ProviderId, StringComparison.Ordinal))
                {
                    Type checkType = reqType ?? p.GetDefaultType(location);
                    if (checkType == null || checkType == typeof(object) || p.CanProvide(checkType, location))
                    {
                        m_ProviderMap[hash] = p;
                        return p;
                    }
                }
            }

            if (string.IsNullOrEmpty(location.ProviderId))
            {
                for (int i = 0; i < m_ResourceProviders.Count; i++)
                {
                    var p = m_ResourceProviders[i];
                    if (p != null)
                    {
                        Type checkType = reqType ?? p.GetDefaultType(location);
                        if (checkType != null && p.CanProvide(checkType, location))
                        {
                            m_ProviderMap[hash] = p;
                            return p;
                        }
                    }
                }
            }

            return null;
        }

        internal T CreateOperation<T>(Type actualType, int typeHash, IOperationCacheKey cacheKey, Action<IAsyncOperation> onDestroyAction) where T : IAsyncOperation
        {
            var op = (T)Allocator.New(actualType, typeHash);
            op.OnDestroy = onDestroyAction;
            if (cacheKey != null && op is ICachable cachable)
                cachable.Key = cacheKey;
            return op;
        }

        private void OnOperationDestroyNonCached(IAsyncOperation op)
        {
            Allocator?.Release(op.GetType().GetHashCode(), op);
        }

        private void OnOperationDestroyCached(IAsyncOperation op)
        {
            if (op is ICachable cachable && cachable.Key != null)
            {
                m_AssetOperationCache.Remove(cachable.Key);
                cachable.Key = null;
            }
            Allocator?.Release(op.GetType().GetHashCode(), op);
        }

        private void OnInstanceOperationDestroy(IAsyncOperation op)
        {
            if (op is InstanceOperation instOp)
                m_TrackedInstanceOperations.Remove(instOp);
            Allocator?.Release(op.GetType().GetHashCode(), op);
        }

        public AsyncOperationHandle<TObject> StartOperation<TObject>(AsyncOperationBase<TObject> operation, AsyncOperationHandle dependency)
        {
            operation.Start(this, dependency, m_UpdateCallbacks);
            return operation.Handle;
        }

        public AsyncOperationHandle StartOperation(IAsyncOperation operation, AsyncOperationHandle dependency)
        {
            operation.Start(this, dependency, m_UpdateCallbacks);
            return operation.Handle;
        }

        public AsyncOperationHandle<TObject> CreateCompletedOperation<TObject>(TObject result, string errorMsg)
        {
            bool success = string.IsNullOrEmpty(errorMsg);
            return CreateCompletedOperationInternal(result, success, success ? null : new OperationException(errorMsg));
        }

        public AsyncOperationHandle<TObject> CreateCompletedOperationWithException<TObject>(TObject result, Exception exception)
        {
            return CreateCompletedOperationInternal(result, exception == null, exception);
        }

        private AsyncOperationHandle<TObject> CreateCompletedOperationInternal<TObject>(TObject result, bool success, Exception exception)
        {
            var op = CreateOperation<CompletedOperation<TObject>>(
                typeof(CompletedOperation<TObject>),
                typeof(CompletedOperation<TObject>).GetHashCode(),
                null,
                m_ReleaseOpNonCached);
            op.Init(result, success, exception);
            return StartOperation(op, default);
        }

        public AsyncOperationHandle<TObject> ProvideResource<TObject>(IResourceLocation location)
        {
            if (location == null)
                throw new ArgumentNullException(nameof(location));

            Type desiredType = typeof(TObject);
            var key = new LocationCacheKey(location, desiredType);
            if (m_AssetOperationCache.TryGetValue(key, out var cachedOp) && cachedOp.ReferenceCount > 0)
            {
                cachedOp.IncrementReferenceCount();
                if (cachedOp is AsyncOperationBase<TObject> typedCached)
                    return new AsyncOperationHandle<TObject>(typedCached, typedCached.Version, location.ToString());
                return new AsyncOperationHandle(cachedOp, location.ToString()).Convert<TObject>();
            }

            IResourceProvider provider = GetResourceProvider(desiredType, location);
            if (provider == null)
            {
                return CreateCompletedOperationInternal<TObject>(default, false, new UnknownResourceProviderException(location));
            }

            AsyncOperationHandle<IList<AsyncOperationHandle>> depOp = default;
            if (location.HasDependencies)
                depOp = AcquireGroupOpForLocationDependencies(location);

            var provOp = CreateOperation<ProviderOperation<TObject>>(
                typeof(ProviderOperation<TObject>),
                typeof(ProviderOperation<TObject>).GetHashCode(),
                key,
                m_ReleaseOpCached);
            provOp.Init(this, provider, location, depOp, true);
            m_AssetOperationCache[key] = provOp;

            var handle = StartOperation(provOp, depOp);
            handle.LocationName = location.ToString();
            if (depOp.IsValid())
                depOp.Release();
            return handle;
        }

        internal AsyncOperationHandle ProvideResource(IResourceLocation location, Type desiredType = null, bool releaseDependenciesOnFailure = true)
        {
            if (location == null)
                throw new ArgumentNullException(nameof(location));

            IResourceProvider provider = null;
            if (desiredType == null)
            {
                provider = GetResourceProvider(null, location);
                if (provider == null)
                {
                    var errOp = CreateCompletedOperationInternal<object>(null, false, new UnknownResourceProviderException(location));
                    return errOp;
                }
                desiredType = provider.GetDefaultType(location);
            }

            var key = new LocationCacheKey(location, desiredType);
            if (m_AssetOperationCache.TryGetValue(key, out var cachedOp) && cachedOp.ReferenceCount > 0)
            {
                cachedOp.IncrementReferenceCount();
                return new AsyncOperationHandle(cachedOp, location.ToString());
            }

            if (provider == null)
                provider = GetResourceProvider(desiredType, location);

            if (provider == null)
            {
                Type errType = typeof(CompletedOperation<>).MakeGenericType(desiredType);
                var errOp = CreateOperation<IAsyncOperation>(errType, errType.GetHashCode(), null, m_ReleaseOpNonCached);
                var initMethod = errType.GetMethod("Init", new[] { desiredType, typeof(bool), typeof(Exception), typeof(bool) });
                initMethod?.Invoke(errOp, new object[] { null, false, new UnknownResourceProviderException(location), releaseDependenciesOnFailure });
                return StartOperation(errOp, default);
            }

            AsyncOperationHandle<IList<AsyncOperationHandle>> depOp = default;
            if (location.HasDependencies)
                depOp = AcquireGroupOpForLocationDependencies(location);

            Type opType = typeof(ProviderOperation<>).MakeGenericType(desiredType);
            var provOp = CreateOperation<IAsyncOperation>(opType, opType.GetHashCode(), key, m_ReleaseOpCached);
            ((IGenericProviderOperation)provOp).Init(this, provider, location, depOp, releaseDependenciesOnFailure);
            m_AssetOperationCache[key] = provOp;

            var handle = StartOperation(provOp, depOp);
            handle.LocationName = location.ToString();
            if (depOp.IsValid())
                depOp.Release();
            return handle;
        }

        private AsyncOperationHandle<IList<AsyncOperationHandle>> AcquireGroupOpForLocationDependencies(IResourceLocation location)
        {
            var deps = location.Dependencies;
            var depKey = new DependenciesCacheKey(deps, location.DependencyHashCode);
            if (m_AssetOperationCache.TryGetValue(depKey, out var cachedDepOp) && cachedDepOp.ReferenceCount > 0)
            {
                cachedDepOp.IncrementReferenceCount();
                return new AsyncOperationHandle(cachedDepOp).Convert<IList<AsyncOperationHandle>>();
            }

            var depHandles = new List<AsyncOperationHandle>(deps.Count);
            for (int i = 0; i < deps.Count; i++)
            {
                var depLoc = deps[i];
                var h = ProvideResource(depLoc, depLoc.ResourceType, true);
                depHandles.Add(h);
            }

            var groupOp = CreateOperation<GroupOperation>(typeof(GroupOperation), typeof(GroupOperation).GetHashCode(), depKey, m_ReleaseOpCached);
            groupOp.Init(depHandles, GroupOperation.GroupOperationSettings.ReleaseDependenciesOnFailure);
            m_AssetOperationCache[depKey] = groupOp;
            var groupHandle = StartOperation(groupOp, default);

            for (int i = 0; i < depHandles.Count; i++)
            {
                if (depHandles[i].IsValid())
                    depHandles[i].Release();
            }

            return groupHandle;
        }

        public AsyncOperationHandle<IList<TObject>> ProvideResources<TObject>(IList<IResourceLocation> locations, Action<TObject> callback = null)
        {
            return ProvideResources(locations, true, callback);
        }

        public AsyncOperationHandle<IList<TObject>> ProvideResources<TObject>(IList<IResourceLocation> locations, bool releaseDependenciesOnFailure, Action<TObject> callback = null)
        {
            if (locations == null)
                return CreateCompletedOperation<IList<TObject>>(null, "ProvideResources locations list is null.");

            var handles = new List<AsyncOperationHandle>(locations.Count);
            for (int i = 0; i < locations.Count; i++)
            {
                var h = ProvideResource<TObject>(locations[i]);
                if (callback != null)
                {
                    if (h.IsDone)
                    {
                        if (h.Status == AsyncOperationStatus.Succeeded)
                            callback(h.Result);
                    }
                    else
                    {
                        h.Completed += completedHandle =>
                        {
                            if (completedHandle.Status == AsyncOperationStatus.Succeeded)
                                callback(completedHandle.Result);
                        };
                    }
                }
                handles.Add(h);
            }

            var groupOp = CreateOperation<GroupOperation>(typeof(GroupOperation), typeof(GroupOperation).GetHashCode(), null, m_ReleaseOpNonCached);
            var settings = releaseDependenciesOnFailure
                ? GroupOperation.GroupOperationSettings.ReleaseDependenciesOnFailure
                : GroupOperation.GroupOperationSettings.AllowFailedDependencies;
            groupOp.Init(handles, settings);
            var groupHandle = StartOperation(groupOp, default);

            for (int i = 0; i < handles.Count; i++)
                handles[i].Release();

            var chain = CreateChainOperation(groupHandle, dep =>
            {
                var results = new List<TObject>(dep.Result != null ? dep.Result.Count : 0);
                if (dep.Status == AsyncOperationStatus.Succeeded && dep.Result != null)
                {
                    for (int i = 0; i < dep.Result.Count; i++)
                    {
                        var child = dep.Result[i];
                        if (child.IsValid() && child.Status == AsyncOperationStatus.Succeeded)
                        {
                            if (child.Result is TObject tObj)
                                results.Add(tObj);
                        }
                    }
                    return CreateCompletedOperation<IList<TObject>>(results, string.Empty);
                }
                return CreateCompletedOperationWithException<IList<TObject>>(null, dep.OperationException ?? new OperationException("ProvideResources failed."));
            }, releaseDependenciesOnFailure);

            groupHandle.Release();
            return chain;
        }

        public AsyncOperationHandle<IList<AsyncOperationHandle>> CreateGroupOperation<T>(IList<IResourceLocation> locations)
        {
            var ops = new List<AsyncOperationHandle>(locations != null ? locations.Count : 0);
            if (locations != null)
            {
                for (int i = 0; i < locations.Count; i++)
                {
                    var loc = locations[i];
                    ops.Add(ProvideResource(loc, typeof(T) == typeof(object) ? loc.ResourceType : typeof(T), true));
                }
            }
            var groupOp = CreateOperation<GroupOperation>(typeof(GroupOperation), typeof(GroupOperation).GetHashCode(), null, m_ReleaseOpNonCached);
            groupOp.Init(ops, true, false);
            var handle = StartOperation(groupOp, default);
            for (int i = 0; i < ops.Count; i++)
                ops[i].Release();
            return handle;
        }

        public AsyncOperationHandle<IList<AsyncOperationHandle>> CreateGenericGroupOperation(List<AsyncOperationHandle> operations, bool releasedCachedOpOnComplete = false)
        {
            var groupOp = CreateOperation<GroupOperation>(typeof(GroupOperation), typeof(GroupOperation).GetHashCode(), null, m_ReleaseOpNonCached);
            groupOp.Init(operations, true, false);
            var handle = StartOperation(groupOp, default);
            if (releasedCachedOpOnComplete)
                handle.ReleaseHandleOnCompletion();
            return handle;
        }

        public AsyncOperationHandle<TObject> CreateChainOperation<TObject, TObjectDependency>(AsyncOperationHandle<TObjectDependency> dependentOp, Func<AsyncOperationHandle<TObjectDependency>, AsyncOperationHandle<TObject>> callback)
        {
            return CreateChainOperation(dependentOp, callback, true);
        }

        public AsyncOperationHandle<TObject> CreateChainOperation<TObject, TObjectDependency>(AsyncOperationHandle<TObjectDependency> dependentOp, Func<AsyncOperationHandle<TObjectDependency>, AsyncOperationHandle<TObject>> callback, bool releaseDependenciesOnFailure = true)
        {
            var op = CreateOperation<ChainOperation<TObject, TObjectDependency>>(
                typeof(ChainOperation<TObject, TObjectDependency>),
                typeof(ChainOperation<TObject, TObjectDependency>).GetHashCode(),
                null,
                m_ReleaseOpNonCached);
            op.Init(dependentOp, callback, releaseDependenciesOnFailure);
            return StartOperation(op, dependentOp);
        }

        public AsyncOperationHandle<TObject> CreateChainOperation<TObject>(AsyncOperationHandle dependentOp, Func<AsyncOperationHandle, AsyncOperationHandle<TObject>> callback)
        {
            return CreateChainOperation(dependentOp, callback, true);
        }

        public AsyncOperationHandle<TObject> CreateChainOperation<TObject>(AsyncOperationHandle dependentOp, Func<AsyncOperationHandle, AsyncOperationHandle<TObject>> callback, bool releaseDependenciesOnFailure = true)
        {
            var op = CreateOperation<ChainOperationTypelessDep<TObject>>(
                typeof(ChainOperationTypelessDep<TObject>),
                typeof(ChainOperationTypelessDep<TObject>).GetHashCode(),
                null,
                m_ReleaseOpNonCached);
            op.Init(dependentOp, callback, releaseDependenciesOnFailure);
            return StartOperation(op, dependentOp);
        }

        public AsyncOperationHandle<GameObject> ProvideInstance(IInstanceProvider provider, IResourceLocation location, InstantiationParameters instantiateParameters)
        {
            if (provider == null)
                throw new NullReferenceException("provider is null. Assign a valid IInstanceProvider object before using.");
            if (location == null)
                throw new NullReferenceException("location is null. Assign a valid IResourceLocation object before using.");

            var dep = ProvideResource<GameObject>(location);
            var instOp = CreateOperation<InstanceOperation>(typeof(InstanceOperation), typeof(InstanceOperation).GetHashCode(), null, m_ReleaseInstanceOp);
            instOp.Init(this, provider, instantiateParameters, dep);
            m_TrackedInstanceOperations.Add(instOp);
            var handle = StartOperation(instOp, dep);
            dep.Release();
            return handle;
        }

        public void CleanupSceneInstances(Scene scene)
        {
            List<InstanceOperation> toRelease = null;
            foreach (var op in m_TrackedInstanceOperations)
            {
                if (op.Result == null && op.InstanceScene() == scene)
                {
                    if (toRelease == null)
                        toRelease = new List<InstanceOperation>();
                    toRelease.Add(op);
                }
            }
            if (toRelease != null)
            {
                for (int i = 0; i < toRelease.Count; i++)
                {
                    m_TrackedInstanceOperations.Remove(toRelease[i]);
                    toRelease[i].DecrementReferenceCount();
                }
            }
        }

        public AsyncOperationHandle<SceneInstance> ProvideScene(ISceneProvider sceneProvider, IResourceLocation location, LoadSceneMode loadSceneMode, bool activateOnLoad, int priority)
        {
            if (sceneProvider == null)
                throw new NullReferenceException("sceneProvider is null.");
            return sceneProvider.ProvideScene(this, location, new LoadSceneParameters(loadSceneMode), activateOnLoad, priority);
        }

        public AsyncOperationHandle<SceneInstance> ProvideScene(ISceneProvider sceneProvider, IResourceLocation location, LoadSceneParameters loadSceneParameters, bool activateOnLoad, int priority)
        {
            if (sceneProvider == null)
                throw new NullReferenceException("sceneProvider is null.");
            return sceneProvider.ProvideScene(this, location, loadSceneParameters, activateOnLoad, priority);
        }

        public AsyncOperationHandle<SceneInstance> ProvideScene(ISceneProvider sceneProvider, IResourceLocation location, LoadSceneParameters loadSceneParameters, SceneReleaseMode releaseMode, bool activateOnLoad, int priority)
        {
            if (sceneProvider == null)
                throw new NullReferenceException("sceneProvider is null.");
            return sceneProvider.ProvideScene(this, location, loadSceneParameters, releaseMode, activateOnLoad, priority);
        }

        public AsyncOperationHandle<SceneInstance> ReleaseScene(ISceneProvider sceneProvider, AsyncOperationHandle<SceneInstance> sceneLoadHandle)
        {
            if (sceneProvider == null)
                throw new NullReferenceException("sceneProvider is null.");
            return sceneProvider.ReleaseScene(this, sceneLoadHandle);
        }

        public void Acquire(AsyncOperationHandle handle)
        {
            handle.Acquire();
        }

        public AsyncOperationHandle<TObject> Acquire<TObject>(AsyncOperationHandle<TObject> handle)
        {
            return handle.Acquire();
        }

        public void Release(AsyncOperationHandle handle)
        {
            handle.Release();
        }

        public void Dispose()
        {
            if (m_Disposed)
                return;
            m_Disposed = true;
            if (m_RegisteredForCallbacks && MonoBehaviourCallbackHooks.Exists)
            {
                MonoBehaviourCallbackHooks.Instance.OnUpdateDelegate -= Update;
                m_RegisteredForCallbacks = false;
            }
            m_UpdateReceivers.Clear();
            m_UpdateReceiversToAdd.Clear();
            m_DeferredCompleteCallbacks.Clear();
            m_AssetOperationCache.Clear();
            m_TrackedInstanceOperations.Clear();
            m_ProviderMap.Clear();
        }
    }
}
