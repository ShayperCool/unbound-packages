using System;
using System.Collections.Generic;
using System.ComponentModel;
using UnityEngine;
using UnityEngine.ResourceManagement.AsyncOperations;
using UnityEngine.ResourceManagement.Exceptions;
using UnityEngine.ResourceManagement.ResourceLocations;
using UnityEngine.ResourceManagement.Util;
using UnityEngine.SceneManagement;

namespace UnityEngine.ResourceManagement.ResourceProviders
{
    public enum ProviderBehaviourFlags
    {
        None = 0,
        CanProvideWithFailedDependencies = 1
    }

    public interface IResourceProvider
    {
        string ProviderId { get; }
        ProviderBehaviourFlags BehaviourFlags { get; }
        Type GetDefaultType(IResourceLocation location);
        bool CanProvide(Type type, IResourceLocation location);
        void Provide(ProvideHandle provideHandle);
        void Release(IResourceLocation location, object asset);
    }

    public abstract class ResourceProviderBase : IResourceProvider, IInitializableObject
    {
        protected string m_ProviderId;
        protected ProviderBehaviourFlags m_BehaviourFlags = ProviderBehaviourFlags.None;

        public virtual string ProviderId
        {
            get
            {
                if (string.IsNullOrEmpty(m_ProviderId))
                    m_ProviderId = GetType().FullName;
                return m_ProviderId;
            }
        }

        ProviderBehaviourFlags IResourceProvider.BehaviourFlags => m_BehaviourFlags;

        public virtual bool Initialize(string id, string data)
        {
            m_ProviderId = id;
            return !string.IsNullOrEmpty(m_ProviderId);
        }

        public virtual AsyncOperationHandle<bool> InitializeAsync(ResourceManager rm, string id, string data)
        {
            return rm.CreateCompletedOperation(Initialize(id, data), string.Empty);
        }

        public virtual bool CanProvide(Type t, IResourceLocation location)
        {
            if (t == null || t == typeof(object))
                return true;
            return GetDefaultType(location).IsAssignableFrom(t);
        }

        public virtual Type GetDefaultType(IResourceLocation location)
        {
            return typeof(object);
        }

        public abstract void Provide(ProvideHandle provideHandle);

        public virtual void Release(IResourceLocation location, object obj)
        {
        }

        public override string ToString()
        {
            return ProviderId;
        }
    }

    public struct ProvideHandle
    {
        private readonly int m_Version;
        private readonly IGenericProviderOperation m_InternalOp;
        private readonly ResourceManager m_ResourceManager;

        internal ProvideHandle(ResourceManager rm, IGenericProviderOperation op)
        {
            m_ResourceManager = rm;
            m_InternalOp = op;
            m_Version = op != null ? op.ProvideHandleVersion : 0;
        }

        private IGenericProviderOperation InternalOp
        {
            get
            {
                if (m_InternalOp == null || m_InternalOp.ProvideHandleVersion != m_Version)
                    throw new Exception("Attempting to use an invalid ProvideHandle.");
                return m_InternalOp;
            }
        }

        public ResourceManager ResourceManager => m_ResourceManager;
        public Type Type => InternalOp.RequestedType;
        public IResourceLocation Location => InternalOp.Location;
        public int DependencyCount => InternalOp.DependencyCount;

        public TDepObject GetDependency<TDepObject>(int index)
        {
            return InternalOp.GetDependency<TDepObject>(index);
        }

        public void GetDependencies(IList<object> list)
        {
            InternalOp.GetDependencies(list);
        }

        public void SetProgressCallback(Func<float> callback)
        {
            InternalOp.SetProgressCallback(callback);
        }

        public void SetDownloadProgressCallbacks(Func<DownloadStatus> callback)
        {
            InternalOp.SetDownloadProgressCallback(callback);
        }

        public void SetWaitForCompletionCallback(Func<bool> callback)
        {
            InternalOp.SetWaitForCompletionCallback(callback);
        }

        public void Complete<T>(T result, bool status, Exception exception)
        {
            InternalOp.ProviderCompleted(result, status, exception);
        }
    }

    public interface IAssetBundleResource
    {
        AssetBundle GetAssetBundle();
    }

    public struct InstantiationParameters
    {
        private readonly Vector3 m_Position;
        private readonly Quaternion m_Rotation;
        private readonly Transform m_Parent;
        private readonly bool m_InstantiateInWorldPosition;
        private readonly bool m_SetPositionRotation;

        public Vector3 Position => m_Position;
        public Quaternion Rotation => m_Rotation;
        public Transform Parent => m_Parent;
        public bool InstantiateInWorldPosition => m_InstantiateInWorldPosition;
        public bool SetPositionRotation => m_SetPositionRotation;

        public InstantiationParameters(Transform parent, bool instantiateInWorldSpace)
        {
            m_Position = Vector3.zero;
            m_Rotation = Quaternion.identity;
            m_Parent = parent;
            m_InstantiateInWorldPosition = instantiateInWorldSpace;
            m_SetPositionRotation = false;
        }

        public InstantiationParameters(Vector3 position, Quaternion rotation, Transform parent)
        {
            m_Position = position;
            m_Rotation = rotation;
            m_Parent = parent;
            m_InstantiateInWorldPosition = false;
            m_SetPositionRotation = true;
        }

        public TObject Instantiate<TObject>(TObject source) where TObject : UnityEngine.Object
        {
            if (m_Parent == null)
            {
                if (m_SetPositionRotation)
                    return UnityEngine.Object.Instantiate(source, m_Position, m_Rotation);
                return UnityEngine.Object.Instantiate(source);
            }
            if (m_SetPositionRotation)
                return UnityEngine.Object.Instantiate(source, m_Position, m_Rotation, m_Parent);
            return UnityEngine.Object.Instantiate(source, m_Parent, m_InstantiateInWorldPosition);
        }
    }

    public interface IInstanceProvider
    {
        GameObject ProvideInstance(ResourceManager resourceManager, AsyncOperationHandle<GameObject> prefabHandle, InstantiationParameters instantiateParameters);
        void ReleaseInstance(ResourceManager resourceManager, GameObject instance);
    }

    public class InstanceProvider : IInstanceProvider
    {
        private readonly Dictionary<GameObject, AsyncOperationHandle<GameObject>> m_InstanceObjectToPrefabHandleMap = new Dictionary<GameObject, AsyncOperationHandle<GameObject>>();

        public GameObject ProvideInstance(ResourceManager resourceManager, AsyncOperationHandle<GameObject> prefabHandle, InstantiationParameters instantiateParameters)
        {
            var result = instantiateParameters.Instantiate(prefabHandle.Result);
            if (result != null)
                m_InstanceObjectToPrefabHandleMap[result] = prefabHandle;
            return result;
        }

        public void ReleaseInstance(ResourceManager resourceManager, GameObject instance)
        {
            if (ReferenceEquals(instance, null))
                return;
            m_InstanceObjectToPrefabHandleMap.Remove(instance);
            if (instance != null)
            {
                if (Application.isPlaying)
                    UnityEngine.Object.Destroy(instance);
                else
                    UnityEngine.Object.DestroyImmediate(instance);
            }
        }
    }

    public enum SceneReleaseMode
    {
        ReleaseSceneWhenSceneUnloaded = 0,
        OnlyReleaseSceneOnHandleRelease = 1
    }

    public struct SceneInstance
    {
        private Scene m_Scene;
        internal AsyncOperation m_Operation;

        public Scene Scene
        {
            get => m_Scene;
            internal set => m_Scene = value;
        }

        public AsyncOperation ActivateAsync()
        {
            if (m_Operation != null)
                m_Operation.allowSceneActivation = true;
            return m_Operation;
        }

        public override int GetHashCode()
        {
            return Scene.GetHashCode();
        }

        public override bool Equals(object obj)
        {
            if (!(obj is SceneInstance other))
                return false;
            return Scene.Equals(other.Scene);
        }
    }

    public interface ISceneProvider
    {
        AsyncOperationHandle<SceneInstance> ProvideScene(ResourceManager resourceManager, IResourceLocation location, LoadSceneMode loadMode, bool activateOnLoad, int priority);
        AsyncOperationHandle<SceneInstance> ProvideScene(ResourceManager resourceManager, IResourceLocation location, LoadSceneParameters loadSceneParameters, bool activateOnLoad, int priority);
        AsyncOperationHandle<SceneInstance> ProvideScene(ResourceManager resourceManager, IResourceLocation location, LoadSceneParameters loadSceneParameters, SceneReleaseMode releaseMode, bool activateOnLoad, int priority);
        AsyncOperationHandle<SceneInstance> ReleaseScene(ResourceManager resourceManager, AsyncOperationHandle<SceneInstance> sceneLoadHandle);
    }

    public interface ISceneProvider2 : ISceneProvider
    {
        AsyncOperationHandle<SceneInstance> ReleaseScene(ResourceManager resourceManager, AsyncOperationHandle<SceneInstance> sceneLoadHandle, UnloadSceneOptions unloadOptions);
    }

    public class SceneProvider : ISceneProvider2
    {
        private sealed class SceneOp : AsyncOperationBase<SceneInstance>, IUpdateReceiver
        {
            private bool m_ActivateOnLoad;
            private SceneInstance m_Inst;
            private readonly ResourceManager m_ResourceManager;
            private IResourceLocation m_Location;
            private LoadSceneParameters m_LoadSceneParameters;
            private SceneReleaseMode m_ReleaseMode;
            private int m_Priority;
            private AsyncOperationHandle<IList<AsyncOperationHandle>> m_DepOp;
            private AsyncOperation m_AsyncOp;

            public SceneOp(ResourceManager rm)
            {
                m_ResourceManager = rm;
            }

            public void Init(IResourceLocation location, LoadSceneParameters loadSceneParameters, SceneReleaseMode releaseMode, bool activateOnLoad, int priority, AsyncOperationHandle<IList<AsyncOperationHandle>> depOp)
            {
                m_Location = location;
                m_LoadSceneParameters = loadSceneParameters;
                m_ReleaseMode = releaseMode;
                m_ActivateOnLoad = activateOnLoad;
                m_Priority = priority;
                m_DepOp = depOp.IsValid() ? depOp.Acquire() : depOp;
            }

            protected override string DebugName => m_Location != null ? $"Scene({m_Location.InternalId})" : "Scene";

            protected override float Progress => m_AsyncOp != null ? m_AsyncOp.progress : 0f;

            public override void GetDependencies(List<AsyncOperationHandle> dependencies)
            {
                if (m_DepOp.IsValid())
                    dependencies.Add(m_DepOp);
            }

            protected override void Execute()
            {
                if (m_DepOp.IsValid() && m_DepOp.Status == AsyncOperationStatus.Failed)
                {
                    Complete(default, false, m_DepOp.OperationException ?? new OperationException("Scene dependencies failed."), true);
                    return;
                }

                string path = m_ResourceManager.TransformInternalId(m_Location);
                try
                {
                    m_AsyncOp = SceneManager.LoadSceneAsync(path, m_LoadSceneParameters);
                    if (m_AsyncOp == null)
                    {
                        Complete(default, false, new ProviderException($"Unable to load scene: {path}", m_Location), true);
                        return;
                    }
                    m_AsyncOp.priority = m_Priority;
                    m_AsyncOp.allowSceneActivation = m_ActivateOnLoad;
                    m_Inst.m_Operation = m_AsyncOp;
                    if (m_AsyncOp.isDone || (!m_ActivateOnLoad && m_AsyncOp.progress >= 0.9f))
                    {
                        FinishLoad(path);
                    }
                    else
                    {
                        m_ResourceManager.AddUpdateReceiver(this);
                    }
                }
                catch (Exception ex)
                {
                    Complete(default, false, ex, true);
                }
            }

            public void Update(float unscaledDeltaTime)
            {
                if (m_AsyncOp == null || IsDone)
                    return;
                if (m_AsyncOp.isDone || (!m_ActivateOnLoad && m_AsyncOp.progress >= 0.9f))
                {
                    m_ResourceManager.RemoveUpdateReciever(this);
                    FinishLoad(m_ResourceManager.TransformInternalId(m_Location));
                }
            }

            private void FinishLoad(string path)
            {
                var scene = SceneManager.GetSceneByPath(path);
                if (!scene.IsValid())
                    scene = SceneManager.GetSceneByName(System.IO.Path.GetFileNameWithoutExtension(path));
                if (!scene.IsValid() && SceneManager.sceneCount > 0)
                    scene = SceneManager.GetSceneAt(SceneManager.sceneCount - 1);
                m_Inst.Scene = scene;
                if (m_ReleaseMode == SceneReleaseMode.ReleaseSceneWhenSceneUnloaded && scene.IsValid())
                    SceneManager.sceneUnloaded += OnSceneUnloaded;
                Complete(m_Inst, true, string.Empty);
            }

            private void OnSceneUnloaded(Scene unloadedScene)
            {
                if (unloadedScene == m_Inst.Scene)
                {
                    SceneManager.sceneUnloaded -= OnSceneUnloaded;
                    if (Handle.IsValid())
                        Handle.Release();
                }
            }

            protected override bool InvokeWaitForCompletion()
            {
                if (IsDone)
                    return true;
                if (m_DepOp.IsValid() && !m_DepOp.IsDone)
                    m_DepOp.WaitForCompletion();
                if (!HasExecuted)
                    InvokeExecute();
                if (!IsDone && m_AsyncOp != null)
                {
                    m_AsyncOp.allowSceneActivation = true;
                    m_ResourceManager.RemoveUpdateReciever(this);
                    FinishLoad(m_ResourceManager.TransformInternalId(m_Location));
                }
                return IsDone;
            }

            protected override void Destroy()
            {
                SceneManager.sceneUnloaded -= OnSceneUnloaded;
                m_ResourceManager.RemoveUpdateReciever(this);
                if (m_DepOp.IsValid())
                {
                    m_DepOp.Release();
                    m_DepOp = default;
                }
            }
        }

        private sealed class UnloadSceneOp : AsyncOperationBase<SceneInstance>
        {
            private SceneInstance m_Instance;
            private AsyncOperationHandle<SceneInstance> m_SceneLoadHandle;
            private UnloadSceneOptions m_UnloadOptions;
            private AsyncOperation m_UnloadOp;

            public void Init(AsyncOperationHandle<SceneInstance> sceneLoadHandle, UnloadSceneOptions options)
            {
                m_SceneLoadHandle = sceneLoadHandle;
                m_UnloadOptions = options;
                m_Instance = default;
            }

            protected override void Execute()
            {
                if (m_SceneLoadHandle.IsValid() && m_SceneLoadHandle.Status == AsyncOperationStatus.Succeeded)
                    m_Instance = m_SceneLoadHandle.Result;

                if (m_Instance.Scene.IsValid() && m_Instance.Scene.isLoaded)
                {
                    m_UnloadOp = SceneManager.UnloadSceneAsync(m_Instance.Scene, m_UnloadOptions);
                    if (m_UnloadOp == null || m_UnloadOp.isDone)
                        CompleteUnload();
                    else
                        m_UnloadOp.completed += _ => CompleteUnload();
                }
                else
                {
                    CompleteUnload();
                }
            }

            private void CompleteUnload()
            {
                if (m_SceneLoadHandle.IsValid())
                    m_SceneLoadHandle.Release();
                Complete(m_Instance, true, string.Empty);
            }

            protected override bool InvokeWaitForCompletion()
            {
                if (!HasExecuted)
                    InvokeExecute();
                if (!IsDone)
                    CompleteUnload();
                return true;
            }
        }

        public AsyncOperationHandle<SceneInstance> ProvideScene(ResourceManager resourceManager, IResourceLocation location, LoadSceneMode loadSceneMode, bool activateOnLoad, int priority)
        {
            return ProvideScene(resourceManager, location, new LoadSceneParameters(loadSceneMode), SceneReleaseMode.ReleaseSceneWhenSceneUnloaded, activateOnLoad, priority);
        }

        public AsyncOperationHandle<SceneInstance> ProvideScene(ResourceManager resourceManager, IResourceLocation location, LoadSceneParameters loadSceneParameters, bool activateOnLoad, int priority)
        {
            return ProvideScene(resourceManager, location, loadSceneParameters, SceneReleaseMode.ReleaseSceneWhenSceneUnloaded, activateOnLoad, priority);
        }

        public AsyncOperationHandle<SceneInstance> ProvideScene(ResourceManager resourceManager, IResourceLocation location, LoadSceneParameters loadSceneParameters, SceneReleaseMode releaseMode, bool activateOnLoad, int priority)
        {
            AsyncOperationHandle<IList<AsyncOperationHandle>> depOp = default;
            if (location != null && location.HasDependencies)
                depOp = resourceManager.CreateGroupOperation<object>(location.Dependencies);

            var op = new SceneOp(resourceManager);
            op.Init(location, loadSceneParameters, releaseMode, activateOnLoad, priority, depOp);
            var handle = resourceManager.StartOperation(op, depOp);
            if (depOp.IsValid())
                depOp.Release();
            return handle;
        }

        public AsyncOperationHandle<SceneInstance> ReleaseScene(ResourceManager resourceManager, AsyncOperationHandle<SceneInstance> sceneLoadHandle)
        {
            return ((ISceneProvider2)this).ReleaseScene(resourceManager, sceneLoadHandle, UnloadSceneOptions.None);
        }

        AsyncOperationHandle<SceneInstance> ISceneProvider2.ReleaseScene(ResourceManager resourceManager, AsyncOperationHandle<SceneInstance> sceneLoadHandle, UnloadSceneOptions unloadOptions)
        {
            var op = new UnloadSceneOp();
            op.Init(sceneLoadHandle, unloadOptions);
            return resourceManager.StartOperation(op, sceneLoadHandle);
        }
    }
}
