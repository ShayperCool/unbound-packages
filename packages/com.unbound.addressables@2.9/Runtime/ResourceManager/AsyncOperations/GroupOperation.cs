using System;
using System.Collections.Generic;
using UnityEngine.ResourceManagement.Exceptions;
using UnityEngine.ResourceManagement.ResourceLocations;
using UnityEngine.ResourceManagement.ResourceProviders;
using UnityEngine.ResourceManagement.Util;

namespace UnityEngine.ResourceManagement.AsyncOperations
{
    public class GroupOperation : AsyncOperationBase<IList<AsyncOperationHandle>>, ICachable
    {
        [Flags]
        public enum GroupOperationSettings
        {
            None = 0,
            ReleaseDependenciesOnFailure = 1,
            AllowFailedDependencies = 2
        }

        private Action<AsyncOperationHandle> m_InternalOnComplete;
        private int m_LoadedCount;
        private GroupOperationSettings m_Settings;
        private string m_DebugName;
        private IOperationCacheKey m_Key;
        private readonly List<AsyncOperationHandle> m_Operations = new List<AsyncOperationHandle>();

        public GroupOperation()
        {
            m_InternalOnComplete = OnOperationCompleted;
            Result = m_Operations;
        }

        IOperationCacheKey ICachable.Key
        {
            get => m_Key;
            set => m_Key = value;
        }

        protected override string DebugName => string.IsNullOrEmpty(m_DebugName) ? "GroupOperation" : m_DebugName;

        protected override float Progress
        {
            get
            {
                if (m_Operations.Count == 0)
                    return 1f;
                float total = 0f;
                for (int i = 0; i < m_Operations.Count; i++)
                {
                    if (m_Operations[i].IsValid())
                        total += m_Operations[i].PercentComplete;
                    else
                        total += 1f;
                }
                return total / m_Operations.Count;
            }
        }

        public void Init(List<AsyncOperationHandle> operations, bool releaseDependenciesOnFailure = true, bool allowFailedDependencies = false)
        {
            GroupOperationSettings settings = GroupOperationSettings.None;
            if (releaseDependenciesOnFailure)
                settings |= GroupOperationSettings.ReleaseDependenciesOnFailure;
            if (allowFailedDependencies)
                settings |= GroupOperationSettings.AllowFailedDependencies;
            Init(operations, settings);
        }

        public void Init(List<AsyncOperationHandle> operations, GroupOperationSettings settings)
        {
            m_Settings = settings;
            m_LoadedCount = 0;
            m_DebugName = "GroupOperation";
            m_Operations.Clear();

            if (operations != null)
            {
                for (int i = 0; i < operations.Count; i++)
                {
                    var op = operations[i];
                    if (op.IsValid())
                        op.Acquire();
                    m_Operations.Add(op);
                }
            }
            Result = m_Operations;
        }

        public override void GetDependencies(List<AsyncOperationHandle> deps)
        {
            if (deps == null)
                return;
            for (int i = 0; i < m_Operations.Count; i++)
                deps.Add(m_Operations[i]);
        }

        internal override DownloadStatus InternalGetDownloadStatus(HashSet<object> visited)
        {
            var status = new DownloadStatus { IsDone = IsDone };
            for (int i = 0; i < m_Operations.Count; i++)
            {
                if (m_Operations[i].IsValid())
                {
                    var depStatus = m_Operations[i].InternalGetDownloadStatus(visited);
                    status.DownloadedBytes += depStatus.DownloadedBytes;
                    status.TotalBytes += depStatus.TotalBytes;
                }
            }
            return status;
        }

        protected override void Execute()
        {
            Result = m_Operations;
            m_LoadedCount = 0;
            if (m_Operations.Count == 0)
            {
                Complete(m_Operations, true, string.Empty);
                return;
            }

            for (int i = 0; i < m_Operations.Count; i++)
            {
                var op = m_Operations[i];
                if (!op.IsValid() || op.IsDone)
                {
                    m_LoadedCount++;
                }
                else
                {
                    op.Completed += m_InternalOnComplete;
                }
            }

            CompleteIfDependenciesComplete();
        }

        private void OnOperationCompleted(AsyncOperationHandle op)
        {
            m_LoadedCount++;
            CompleteIfDependenciesComplete();
        }

        private void CompleteIfDependenciesComplete()
        {
            if (IsDone || m_LoadedCount < m_Operations.Count)
                return;

            bool anyFailed = false;
            Exception firstEx = null;
            for (int i = 0; i < m_Operations.Count; i++)
            {
                var op = m_Operations[i];
                if (op.IsValid() && op.Status == AsyncOperationStatus.Failed)
                {
                    anyFailed = true;
                    if (firstEx == null)
                        firstEx = op.OperationException;
                }
            }

            bool allowFailed = (m_Settings & GroupOperationSettings.AllowFailedDependencies) != 0;
            bool releaseOnFail = (m_Settings & GroupOperationSettings.ReleaseDependenciesOnFailure) != 0;
            bool succeeded = !anyFailed || allowFailed;

            if (!succeeded)
            {
                Complete(m_Operations, false, firstEx ?? new OperationException("GroupOperation failed because one of its dependencies failed."), releaseOnFail);
            }
            else
            {
                Complete(m_Operations, true, string.Empty);
            }
        }

        protected override bool InvokeWaitForCompletion()
        {
            if (IsDone)
                return true;

            for (int i = 0; i < m_Operations.Count; i++)
            {
                var op = m_Operations[i];
                if (op.IsValid() && !op.IsDone)
                    op.WaitForCompletion();
            }

            if (!HasExecuted)
                InvokeExecute();
            else
                CompleteIfDependenciesComplete();

            return IsDone;
        }

        internal override void ReleaseDependencies()
        {
            for (int i = 0; i < m_Operations.Count; i++)
            {
                if (m_Operations[i].IsValid())
                {
                    m_Operations[i].Completed -= m_InternalOnComplete;
                    m_Operations[i].Release();
                }
            }
            m_Operations.Clear();
        }

        protected override void Destroy()
        {
            ReleaseDependencies();
        }
    }

    internal sealed class CompletedOperation<TObject> : AsyncOperationBase<TObject>
    {
        private TObject m_Data;
        private bool m_Success;
        private Exception m_Exception;

        public void Init(TObject result, bool success, string errorMsg, bool releaseDependenciesOnFailure = true)
        {
            Init(result, success, !string.IsNullOrEmpty(errorMsg) ? new OperationException(errorMsg) : null, releaseDependenciesOnFailure);
        }

        public void Init(TObject result, bool success, Exception exception, bool releaseDependenciesOnFailure = true)
        {
            m_Data = result;
            m_Success = success;
            m_Exception = exception;
        }

        protected override string DebugName => "CompletedOperation";

        protected override void Execute()
        {
            Complete(m_Data, m_Success, m_Exception, true);
        }

        protected override bool InvokeWaitForCompletion()
        {
            if (!HasExecuted)
                InvokeExecute();
            return true;
        }

        protected override void Destroy()
        {
            m_Data = default;
            m_Exception = null;
        }
    }

    internal sealed class ChainOperation<TObject, TObjectDependency> : AsyncOperationBase<TObject>
    {
        private AsyncOperationHandle<TObjectDependency> m_DepOp;
        private AsyncOperationHandle<TObject> m_WrappedOp;
        private Func<AsyncOperationHandle<TObjectDependency>, AsyncOperationHandle<TObject>> m_Callback;
        private Action<AsyncOperationHandle<TObject>> m_CachedOnWrappedCompleted;
        private bool m_ReleaseDependenciesOnFailure = true;

        public ChainOperation()
        {
            m_CachedOnWrappedCompleted = OnWrappedCompleted;
        }

        public void Init(AsyncOperationHandle<TObjectDependency> dependentOp, Func<AsyncOperationHandle<TObjectDependency>, AsyncOperationHandle<TObject>> callback, bool releaseDependenciesOnFailure)
        {
            m_DepOp = dependentOp.IsValid() ? dependentOp.Acquire() : dependentOp;
            m_Callback = callback;
            m_ReleaseDependenciesOnFailure = releaseDependenciesOnFailure;
            m_WrappedOp = default;
        }

        protected override string DebugName => "ChainOperation";

        protected override float Progress
        {
            get
            {
                float p = 0f;
                if (m_DepOp.IsValid())
                    p += m_DepOp.PercentComplete * 0.5f;
                else
                    p += 0.5f;
                if (m_WrappedOp.IsValid())
                    p += m_WrappedOp.PercentComplete * 0.5f;
                return p;
            }
        }

        public override void GetDependencies(List<AsyncOperationHandle> deps)
        {
            if (m_DepOp.IsValid())
                deps.Add(m_DepOp);
        }

        internal override DownloadStatus InternalGetDownloadStatus(HashSet<object> visited)
        {
            var status = new DownloadStatus { IsDone = IsDone };
            if (m_DepOp.IsValid())
            {
                var d = m_DepOp.InternalGetDownloadStatus(visited);
                status.DownloadedBytes += d.DownloadedBytes;
                status.TotalBytes += d.TotalBytes;
            }
            if (m_WrappedOp.IsValid())
            {
                var w = m_WrappedOp.InternalGetDownloadStatus(visited);
                status.DownloadedBytes += w.DownloadedBytes;
                status.TotalBytes += w.TotalBytes;
            }
            return status;
        }

        protected override void Execute()
        {
            if (m_DepOp.IsValid() && m_DepOp.Status == AsyncOperationStatus.Failed && m_ReleaseDependenciesOnFailure)
            {
                Complete(default, false, m_DepOp.OperationException ?? new OperationException("ChainOperation dependency failed."), true);
                return;
            }

            try
            {
                m_WrappedOp = m_Callback(m_DepOp);
                if (!m_WrappedOp.IsValid())
                {
                    Complete(default, false, new OperationException("ChainOperation callback returned an invalid handle."), m_ReleaseDependenciesOnFailure);
                    return;
                }
                if (m_WrappedOp.IsDone)
                {
                    OnWrappedCompleted(m_WrappedOp);
                }
                else
                {
                    m_WrappedOp.Completed += m_CachedOnWrappedCompleted;
                }
            }
            catch (Exception ex)
            {
                Complete(default, false, ex, m_ReleaseDependenciesOnFailure);
            }
        }

        private void OnWrappedCompleted(AsyncOperationHandle<TObject> op)
        {
            if (op.Status == AsyncOperationStatus.Succeeded)
            {
                Complete(op.Result, true, string.Empty);
            }
            else
            {
                Complete(default, false, op.OperationException ?? new OperationException("ChainOperation wrapped operation failed."), m_ReleaseDependenciesOnFailure);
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
            if (m_WrappedOp.IsValid() && !m_WrappedOp.IsDone)
                m_WrappedOp.WaitForCompletion();
            return IsDone;
        }

        internal override void ReleaseDependencies()
        {
            if (m_DepOp.IsValid())
            {
                m_DepOp.Release();
                m_DepOp = default;
            }
        }

        protected override void Destroy()
        {
            if (m_WrappedOp.IsValid())
            {
                m_WrappedOp.Completed -= m_CachedOnWrappedCompleted;
                m_WrappedOp.Release();
                m_WrappedOp = default;
            }
            ReleaseDependencies();
            m_Callback = null;
        }
    }

    internal sealed class ChainOperationTypelessDep<TObject> : AsyncOperationBase<TObject>
    {
        private AsyncOperationHandle m_DepOp;
        private AsyncOperationHandle<TObject> m_WrappedOp;
        private Func<AsyncOperationHandle, AsyncOperationHandle<TObject>> m_Callback;
        private Action<AsyncOperationHandle<TObject>> m_CachedOnWrappedCompleted;
        private bool m_ReleaseDependenciesOnFailure = true;

        public ChainOperationTypelessDep()
        {
            m_CachedOnWrappedCompleted = OnWrappedCompleted;
        }

        public void Init(AsyncOperationHandle dependentOp, Func<AsyncOperationHandle, AsyncOperationHandle<TObject>> callback, bool releaseDependenciesOnFailure)
        {
            m_DepOp = dependentOp.IsValid() ? dependentOp.Acquire() : dependentOp;
            m_Callback = callback;
            m_ReleaseDependenciesOnFailure = releaseDependenciesOnFailure;
            m_WrappedOp = default;
        }

        protected override string DebugName => "ChainOperationTypelessDep";

        protected override float Progress
        {
            get
            {
                float p = m_DepOp.IsValid() ? m_DepOp.PercentComplete * 0.5f : 0.5f;
                if (m_WrappedOp.IsValid())
                    p += m_WrappedOp.PercentComplete * 0.5f;
                return p;
            }
        }

        public override void GetDependencies(List<AsyncOperationHandle> deps)
        {
            if (m_DepOp.IsValid())
                deps.Add(m_DepOp);
        }

        internal override DownloadStatus InternalGetDownloadStatus(HashSet<object> visited)
        {
            var status = new DownloadStatus { IsDone = IsDone };
            if (m_DepOp.IsValid())
            {
                var d = m_DepOp.InternalGetDownloadStatus(visited);
                status.DownloadedBytes += d.DownloadedBytes;
                status.TotalBytes += d.TotalBytes;
            }
            if (m_WrappedOp.IsValid())
            {
                var w = m_WrappedOp.InternalGetDownloadStatus(visited);
                status.DownloadedBytes += w.DownloadedBytes;
                status.TotalBytes += w.TotalBytes;
            }
            return status;
        }

        protected override void Execute()
        {
            if (m_DepOp.IsValid() && m_DepOp.Status == AsyncOperationStatus.Failed && m_ReleaseDependenciesOnFailure)
            {
                Complete(default, false, m_DepOp.OperationException ?? new OperationException("ChainOperation dependency failed."), true);
                return;
            }

            try
            {
                m_WrappedOp = m_Callback(m_DepOp);
                if (!m_WrappedOp.IsValid())
                {
                    Complete(default, false, new OperationException("ChainOperation callback returned an invalid handle."), m_ReleaseDependenciesOnFailure);
                    return;
                }
                if (m_WrappedOp.IsDone)
                    OnWrappedCompleted(m_WrappedOp);
                else
                    m_WrappedOp.Completed += m_CachedOnWrappedCompleted;
            }
            catch (Exception ex)
            {
                Complete(default, false, ex, m_ReleaseDependenciesOnFailure);
            }
        }

        private void OnWrappedCompleted(AsyncOperationHandle<TObject> op)
        {
            if (op.Status == AsyncOperationStatus.Succeeded)
                Complete(op.Result, true, string.Empty);
            else
                Complete(default, false, op.OperationException ?? new OperationException("ChainOperation wrapped operation failed."), m_ReleaseDependenciesOnFailure);
        }

        protected override bool InvokeWaitForCompletion()
        {
            if (IsDone)
                return true;
            if (m_DepOp.IsValid() && !m_DepOp.IsDone)
                m_DepOp.WaitForCompletion();
            if (!HasExecuted)
                InvokeExecute();
            if (m_WrappedOp.IsValid() && !m_WrappedOp.IsDone)
                m_WrappedOp.WaitForCompletion();
            return IsDone;
        }

        internal override void ReleaseDependencies()
        {
            if (m_DepOp.IsValid())
            {
                m_DepOp.Release();
                m_DepOp = default;
            }
        }

        protected override void Destroy()
        {
            if (m_WrappedOp.IsValid())
            {
                m_WrappedOp.Completed -= m_CachedOnWrappedCompleted;
                m_WrappedOp.Release();
                m_WrappedOp = default;
            }
            ReleaseDependencies();
            m_Callback = null;
        }
    }

    internal interface IGenericProviderOperation
    {
        void Init(ResourceManager rm, IResourceProvider provider, IResourceLocation location, AsyncOperationHandle<IList<AsyncOperationHandle>> depOp, bool releaseDependenciesOnFailure);
        int ProvideHandleVersion { get; }
        IResourceLocation Location { get; }
        int DependencyCount { get; }
        void GetDependencies(IList<object> dstList);
        TDepObject GetDependency<TDepObject>(int index);
        void SetProgressCallback(Func<float> callback);
        void ProviderCompleted<T>(T result, bool status, Exception e);
        Type RequestedType { get; }
        void SetDownloadProgressCallback(Func<DownloadStatus> callback);
        void SetWaitForCompletionCallback(Func<bool> callback);
    }

    internal sealed class ProviderOperation<TObject> : AsyncOperationBase<TObject>, IGenericProviderOperation, ICachable
    {
        private bool m_ReleaseDependenciesOnFailure = true;
        private Func<float> m_GetProgressCallback;
        private Func<DownloadStatus> m_GetDownloadProgressCallback;
        private Func<bool> m_WaitForCompletionCallback;
        private bool m_ProviderCompletedCalled;
        private AsyncOperationHandle<IList<AsyncOperationHandle>> m_DepOp;
        private IResourceLocation m_Location;
        private IResourceProvider m_Provider;
        private IOperationCacheKey m_Key;
        private bool m_NeedsRelease;

        public IOperationCacheKey Key
        {
            get => m_Key;
            set => m_Key = value;
        }

        public int ProvideHandleVersion => m_Version;
        public IResourceLocation Location => m_Location;
        public Type RequestedType => typeof(TObject);

        public int DependencyCount
        {
            get
            {
                if (!m_DepOp.IsValid() || m_DepOp.Result == null)
                    return 0;
                return m_DepOp.Result.Count;
            }
        }

        protected override string DebugName => m_Location != null ? $"Resource<{typeof(TObject).Name}>({m_Location.InternalId})" : $"Resource<{typeof(TObject).Name}>";

        protected override float Progress
        {
            get
            {
                try
                {
                    if (m_GetProgressCallback != null)
                        return m_GetProgressCallback();
                }
                catch
                {
                }
                return 0f;
            }
        }

        public void Init(ResourceManager rm, IResourceProvider provider, IResourceLocation location, AsyncOperationHandle<IList<AsyncOperationHandle>> depOp, bool releaseDependenciesOnFailure)
        {
            m_RM = rm;
            m_Provider = provider;
            m_Location = location;
            m_DepOp = depOp.IsValid() ? depOp.Acquire() : depOp;
            m_ReleaseDependenciesOnFailure = releaseDependenciesOnFailure;
            m_ProviderCompletedCalled = false;
            m_NeedsRelease = false;
            m_GetProgressCallback = null;
            m_GetDownloadProgressCallback = null;
            m_WaitForCompletionCallback = null;
        }

        public void GetDependencies(IList<object> dstList)
        {
            dstList.Clear();
            if (!m_DepOp.IsValid() || m_DepOp.Result == null)
                return;
            var list = m_DepOp.Result;
            for (int i = 0; i < list.Count; i++)
                dstList.Add(list[i].IsValid() ? list[i].Result : null);
        }

        public override void GetDependencies(List<AsyncOperationHandle> deps)
        {
            if (m_DepOp.IsValid())
                deps.Add(m_DepOp);
        }

        public TDepObject GetDependency<TDepObject>(int index)
        {
            if (!m_DepOp.IsValid() || m_DepOp.Result == null || index < 0 || index >= m_DepOp.Result.Count)
                return default;
            var h = m_DepOp.Result[index];
            if (!h.IsValid())
                return default;
            var res = h.Result;
            if (res is TDepObject typed)
                return typed;
            return default;
        }

        public void SetProgressCallback(Func<float> callback) => m_GetProgressCallback = callback;
        public void SetDownloadProgressCallback(Func<DownloadStatus> callback) => m_GetDownloadProgressCallback = callback;
        public void SetWaitForCompletionCallback(Func<bool> callback) => m_WaitForCompletionCallback = callback;

        internal override DownloadStatus InternalGetDownloadStatus(HashSet<object> visited)
        {
            DownloadStatus status = m_GetDownloadProgressCallback != null
                ? m_GetDownloadProgressCallback()
                : new DownloadStatus { IsDone = IsDone };

            if (m_DepOp.IsValid())
            {
                var depStatus = m_DepOp.InternalGetDownloadStatus(visited);
                status.DownloadedBytes += depStatus.DownloadedBytes;
                status.TotalBytes += depStatus.TotalBytes;
            }
            return status;
        }

        protected override void Execute()
        {
            if (m_DepOp.IsValid() && m_DepOp.Status == AsyncOperationStatus.Failed)
            {
                bool canProvideWithFailedDeps = m_Provider != null && (m_Provider.BehaviourFlags & ProviderBehaviourFlags.CanProvideWithFailedDependencies) != 0;
                if (!canProvideWithFailedDeps)
                {
                    ProviderCompleted<TObject>(default, false, m_DepOp.OperationException ?? new OperationException("Dependency failed."));
                    return;
                }
            }

            if (m_Provider == null)
            {
                ProviderCompleted<TObject>(default, false, new UnknownResourceProviderException(m_Location));
                return;
            }

            try
            {
                m_Provider.Provide(new ProvideHandle(m_RM, this));
            }
            catch (Exception ex)
            {
                ProviderCompleted<TObject>(default, false, ex);
            }
        }

        public void ProviderCompleted<T>(T result, bool status, Exception e)
        {
            if (m_ProviderCompletedCalled)
                return;
            m_ProviderCompletedCalled = true;

            TObject typedResult = default;
            if (status)
            {
                if (result is TObject castRes)
                {
                    typedResult = castRes;
                }
                else if (result != null)
                {
                    status = false;
                    e = new ProviderException($"Provider returned incompatible type {result.GetType()} when {typeof(TObject)} was requested.", m_Location);
                }
            }

            m_NeedsRelease = status;
            Complete(typedResult, status, e, m_ReleaseDependenciesOnFailure);
        }

        protected override bool InvokeWaitForCompletion()
        {
            if (IsDone)
                return true;
            if (m_DepOp.IsValid() && !m_DepOp.IsDone)
                m_DepOp.WaitForCompletion();
            if (!HasExecuted)
                InvokeExecute();
            if (IsDone)
                return true;
            if (m_WaitForCompletionCallback != null)
                return m_WaitForCompletionCallback();
            return true;
        }

        internal override void ReleaseDependencies()
        {
            if (m_DepOp.IsValid())
            {
                m_DepOp.Release();
                m_DepOp = default;
            }
        }

        protected override void Destroy()
        {
            if (m_NeedsRelease && m_Provider != null)
            {
                try
                {
                    m_Provider.Release(m_Location, Result);
                }
                catch (Exception ex)
                {
                    Debug.LogException(ex);
                }
            }
            m_NeedsRelease = false;
            ReleaseDependencies();
            m_Location = null;
            m_Provider = null;
            m_GetProgressCallback = null;
            m_GetDownloadProgressCallback = null;
            m_WaitForCompletionCallback = null;
        }
    }

    internal sealed class InstanceOperation : AsyncOperationBase<GameObject>
    {
        private AsyncOperationHandle<GameObject> m_Dependency;
        private InstantiationParameters m_InstantiationParams;
        private IInstanceProvider m_InstanceProvider;
        private GameObject m_Instance;
        private UnityEngine.SceneManagement.Scene m_Scene;

        public void Init(ResourceManager rm, IInstanceProvider instanceProvider, InstantiationParameters instantiationParams, AsyncOperationHandle<GameObject> dependency)
        {
            m_RM = rm;
            m_InstanceProvider = instanceProvider;
            m_InstantiationParams = instantiationParams;
            m_Dependency = dependency.IsValid() ? dependency.Acquire() : dependency;
            m_Instance = null;
            m_Scene = default;
        }

        protected override string DebugName => "InstanceOperation";

        public override void GetDependencies(List<AsyncOperationHandle> deps)
        {
            if (m_Dependency.IsValid())
                deps.Add(m_Dependency);
        }

        internal override DownloadStatus InternalGetDownloadStatus(HashSet<object> visited)
        {
            return m_Dependency.IsValid() ? m_Dependency.InternalGetDownloadStatus(visited) : new DownloadStatus { IsDone = IsDone };
        }

        internal UnityEngine.SceneManagement.Scene InstanceScene()
        {
            return m_Instance != null ? m_Instance.scene : m_Scene;
        }

        protected override void Execute()
        {
            if (!m_Dependency.IsValid() || m_Dependency.Status != AsyncOperationStatus.Succeeded)
            {
                Complete(null, false, m_Dependency.IsValid() ? m_Dependency.OperationException : new OperationException("Prefab dependency failed."), true);
                return;
            }

            try
            {
                m_Instance = m_InstanceProvider.ProvideInstance(m_RM, m_Dependency, m_InstantiationParams);
                if (m_Instance != null)
                    m_Scene = m_Instance.scene;
                Complete(m_Instance, m_Instance != null, m_Instance != null ? string.Empty : "InstanceProvider returned null.");
            }
            catch (Exception ex)
            {
                Complete(null, false, ex, true);
            }
        }

        protected override bool InvokeWaitForCompletion()
        {
            if (IsDone)
                return true;
            if (m_Dependency.IsValid() && !m_Dependency.IsDone)
                m_Dependency.WaitForCompletion();
            if (!HasExecuted)
                InvokeExecute();
            return IsDone;
        }

        internal override void ReleaseDependencies()
        {
            if (m_Dependency.IsValid())
            {
                m_Dependency.Release();
                m_Dependency = default;
            }
        }

        protected override void Destroy()
        {
            if (!ReferenceEquals(m_Instance, null) && m_InstanceProvider != null)
            {
                m_InstanceProvider.ReleaseInstance(m_RM, m_Instance);
                m_Instance = null;
            }
            m_Scene = default;
            ReleaseDependencies();
            m_InstanceProvider = null;
        }
    }
}
