using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine.ResourceManagement.Exceptions;
using UnityEngine.ResourceManagement.Util;

namespace UnityEngine.ResourceManagement.AsyncOperations
{
    public abstract class AsyncOperationBase<TObject> : IAsyncOperation
    {
        private struct CompletionEntry
        {
            public Action<AsyncOperationHandle<TObject>> Typed;
            public Action<AsyncOperationHandle> Typeless;
        }

        private TObject m_Result;
        private int m_ReferenceCount;
        private AsyncOperationStatus m_Status;
        private Exception m_Error;
        protected internal ResourceManager m_RM;
        internal int m_Version = 1;
        private DelegateList<AsyncOperationHandle> m_DestroyedAction;
        private List<CompletionEntry> m_CompletionCallbacks;
        private Action<IAsyncOperation> m_OnDestroyAction;
        private Action<AsyncOperationHandle> m_DependencyCompleteAction;
        private AsyncOperationHandle m_DependencyHandle;
        protected internal bool HasExecuted;
        private bool m_IsRunning;
        private bool m_InDeferredCompleteQueue;
        private TaskCompletionSource<TObject> m_TaskCompletionSource;
        private TaskCompletionSource<object> m_TaskCompletionSourceObject;
        private bool m_IsDestroyed;

        protected AsyncOperationBase()
        {
            m_DependencyCompleteAction = InvokeExecute;
        }

        public TObject Result
        {
            get => m_Result;
            set => m_Result = value;
        }

        internal int Version => m_Version;
        internal bool Destroyed => m_IsDestroyed;

        protected virtual string DebugName => ToString();
        protected virtual float Progress => 0f;

        public AsyncOperationHandle<TObject> Handle => new AsyncOperationHandle<TObject>(this);

        public bool IsDone => m_Status == AsyncOperationStatus.Failed || m_Status == AsyncOperationStatus.Succeeded;

        public bool IsRunning => m_IsRunning;

        protected internal int ReferenceCount => m_ReferenceCount;

        internal AsyncOperationStatus StatusInternal => m_Status;

        internal Exception OperationExceptionInternal
        {
            get => m_Error;
            private set
            {
                m_Error = value;
                if (m_Error != null)
                {
                    if (ResourceManager.ExceptionHandler != null)
                        ResourceManager.ExceptionHandler(Handle, m_Error);
                }
            }
        }

        internal float PercentCompleteInternal
        {
            get
            {
                if (m_Status == AsyncOperationStatus.None)
                {
                    try
                    {
                        return Progress;
                    }
                    catch
                    {
                        return 0f;
                    }
                }
                return 1f;
            }
        }

        internal Task<TObject> TypedTask
        {
            get
            {
                if (m_TaskCompletionSource == null)
                {
                    m_TaskCompletionSource = new TaskCompletionSource<TObject>(TaskCreationOptions.RunContinuationsAsynchronously);
                    if (IsDone)
                        CompleteTaskSources();
                }
                return m_TaskCompletionSource.Task;
            }
        }

        internal Task<object> UntypedTask
        {
            get
            {
                if (m_TaskCompletionSourceObject == null)
                {
                    m_TaskCompletionSourceObject = new TaskCompletionSource<object>(TaskCreationOptions.RunContinuationsAsynchronously);
                    if (IsDone)
                        CompleteTaskSources();
                }
                return m_TaskCompletionSourceObject.Task;
            }
        }

        internal event Action<AsyncOperationHandle<TObject>> Completed
        {
            add
            {
                if (value == null)
                    return;
                if (m_CompletionCallbacks == null)
                    m_CompletionCallbacks = new List<CompletionEntry>(2);
                m_CompletionCallbacks.Add(new CompletionEntry { Typed = value });
                if (IsDone)
                    RegisterForDeferredCallbackEvent(true);
            }
            remove
            {
                if (value == null || m_CompletionCallbacks == null)
                    return;
                for (int i = m_CompletionCallbacks.Count - 1; i >= 0; i--)
                {
                    if (m_CompletionCallbacks[i].Typed == value)
                    {
                        m_CompletionCallbacks.RemoveAt(i);
                        break;
                    }
                }
            }
        }

        internal event Action<AsyncOperationHandle> CompletedTypelessInternal
        {
            add
            {
                if (value == null)
                    return;
                if (m_CompletionCallbacks == null)
                    m_CompletionCallbacks = new List<CompletionEntry>(2);
                m_CompletionCallbacks.Add(new CompletionEntry { Typeless = value });
                if (IsDone)
                    RegisterForDeferredCallbackEvent(true);
            }
            remove
            {
                if (value == null || m_CompletionCallbacks == null)
                    return;
                for (int i = m_CompletionCallbacks.Count - 1; i >= 0; i--)
                {
                    if (m_CompletionCallbacks[i].Typeless == value)
                    {
                        m_CompletionCallbacks.RemoveAt(i);
                        break;
                    }
                }
            }
        }

        internal event Action<AsyncOperationHandle> DestroyedInternal
        {
            add
            {
                if (m_DestroyedAction == null)
                    m_DestroyedAction = DelegateList<AsyncOperationHandle>.CreateWithGlobalCache();
                m_DestroyedAction.Add(value);
            }
            remove
            {
                m_DestroyedAction?.Remove(value);
            }
        }

        private void RegisterForDeferredCallbackEvent(bool incrementReferenceCount)
        {
            if (IsDone && !m_InDeferredCompleteQueue)
            {
                m_InDeferredCompleteQueue = true;
                if (m_RM != null)
                {
                    m_RM.RegisterForDeferredCallback(this, incrementReferenceCount);
                }
                else
                {
                    InvokeCompletionEvent();
                }
            }
        }

        protected abstract void Execute();

        protected virtual void Destroy()
        {
        }

        public virtual void GetDependencies(List<AsyncOperationHandle> dependencies)
        {
        }

        protected virtual bool InvokeWaitForCompletion()
        {
            return true;
        }

        internal virtual DownloadStatus InternalGetDownloadStatus(HashSet<object> visited)
        {
            return new DownloadStatus { IsDone = IsDone };
        }

        internal virtual void ReleaseDependencies()
        {
        }

        protected internal void IncrementReferenceCount()
        {
            if (m_ReferenceCount == 0)
                throw new Exception($"Cannot increment reference count on destroyed operation {DebugName}.");
            m_ReferenceCount++;
        }

        protected internal void DecrementReferenceCount()
        {
            if (m_ReferenceCount <= 0)
                return;
            m_ReferenceCount--;
            if (m_ReferenceCount == 0)
            {
                if (m_DependencyHandle.IsValid())
                {
                    m_DependencyHandle.Completed -= m_DependencyCompleteAction;
                    m_DependencyHandle = default;
                }

                if (m_DestroyedAction != null)
                {
                    m_DestroyedAction.Invoke(new AsyncOperationHandle(this, m_Version));
                    m_DestroyedAction.Clear();
                }

                try
                {
                    Destroy();
                }
                catch (Exception ex)
                {
                    Debug.LogException(ex);
                }

                m_IsDestroyed = true;
                m_IsRunning = false;
                m_Result = default;
                m_Error = null;
                m_CompletionCallbacks?.Clear();
                m_TaskCompletionSource = null;
                m_TaskCompletionSourceObject = null;
                m_InDeferredCompleteQueue = false;
                m_Version++;

                var onDestroy = m_OnDestroyAction;
                m_OnDestroyAction = null;
                onDestroy?.Invoke(this);
            }
        }

        public void WaitForCompletion()
        {
            if (PlatformUtilities.PlatformUsesMultiThreading(Application.platform))
            {
                while (!InvokeWaitForCompletion())
                {
                    if (IsDone)
                        break;
                }
            }
            else
            {
                InvokeWaitForCompletion();
            }
        }

        protected internal void InvokeExecute()
        {
            InvokeExecute(default);
        }

        private void InvokeExecute(AsyncOperationHandle dependency)
        {
            if (m_DependencyHandle.IsValid())
            {
                m_DependencyHandle.Completed -= m_DependencyCompleteAction;
                m_DependencyHandle = default;
            }
            if (m_IsDestroyed || HasExecuted)
                return;
            HasExecuted = true;
            try
            {
                Execute();
            }
            catch (Exception ex)
            {
                Complete(default, false, ex, true);
            }
        }

        internal void Start(ResourceManager rm, AsyncOperationHandle dependency, DelegateList<float> updateCallbacks)
        {
            m_RM = rm;
            m_IsRunning = true;
            HasExecuted = false;
            m_IsDestroyed = false;
            m_Status = AsyncOperationStatus.None;
            m_Error = null;
            m_Result = default;
            m_InDeferredCompleteQueue = false;
            m_ReferenceCount = 1;
            m_TaskCompletionSource = null;
            m_TaskCompletionSourceObject = null;
            m_DependencyHandle = default;
            m_CompletionCallbacks?.Clear();
            m_DestroyedAction?.Clear();

            if (!dependency.IsValid() || dependency.IsDone)
            {
                InvokeExecute(dependency);
            }
            else
            {
                m_DependencyHandle = dependency;
                dependency.Completed += m_DependencyCompleteAction;
            }
        }

        public void Complete(TObject result, bool success, string errorMsg)
        {
            Complete(result, success, errorMsg, true);
        }

        public void Complete(TObject result, bool success, string errorMsg, bool releaseDependenciesOnFailure)
        {
            Complete(result, success, !string.IsNullOrEmpty(errorMsg) ? new OperationException(errorMsg) : null, releaseDependenciesOnFailure);
        }

        public void Complete(TObject result, bool success, Exception exception, bool releaseDependenciesOnFailure = true)
        {
            if (IsDone)
                return;

            m_IsRunning = false;
            m_Result = result;
            m_Status = success ? AsyncOperationStatus.Succeeded : AsyncOperationStatus.Failed;

            if (m_Status == AsyncOperationStatus.Failed)
            {
                if (exception == null)
                    exception = new OperationException($"Operation {DebugName} failed.");
                OperationExceptionInternal = exception;
                if (releaseDependenciesOnFailure)
                    ReleaseDependencies();
            }

            CompleteTaskSources();
            InvokeCompletionEvent();
        }

        private void CompleteTaskSources()
        {
            if (m_TaskCompletionSource != null)
            {
                if (m_Status == AsyncOperationStatus.Succeeded)
                    m_TaskCompletionSource.TrySetResult(m_Result);
                else if (m_Error != null)
                    m_TaskCompletionSource.TrySetException(m_Error);
                else
                    m_TaskCompletionSource.TrySetResult(default);
            }
            if (m_TaskCompletionSourceObject != null)
            {
                if (m_Status == AsyncOperationStatus.Succeeded)
                    m_TaskCompletionSourceObject.TrySetResult(m_Result);
                else if (m_Error != null)
                    m_TaskCompletionSourceObject.TrySetException(m_Error);
                else
                    m_TaskCompletionSourceObject.TrySetResult(null);
            }
        }

        internal void InvokeCompletionEvent()
        {
            m_InDeferredCompleteQueue = false;
            if (IsDone)
                CompleteTaskSources();
            if (m_CompletionCallbacks == null || m_CompletionCallbacks.Count == 0)
                return;

            int count = m_CompletionCallbacks.Count;
            // Guard ref-count while iterating callbacks so a callback calling Release doesn't destroy mid-loop
            bool guarded = m_ReferenceCount > 0;
            if (guarded)
                m_ReferenceCount++;

            try
            {
                int version = m_Version;
                for (int index = 0; index < count; index++)
                {
                    var entry = m_CompletionCallbacks[index];
                    m_CompletionCallbacks[index] = default;

                    try
                    {
                        if (entry.Typed != null)
                            entry.Typed(new AsyncOperationHandle<TObject>(this, version));
                        else if (entry.Typeless != null)
                            entry.Typeless(new AsyncOperationHandle(this, version));
                    }
                    catch (Exception ex)
                    {
                        Debug.LogException(ex);
                    }
                }
                if (m_CompletionCallbacks.Count == count)
                    m_CompletionCallbacks.Clear();
                else
                    m_CompletionCallbacks.RemoveRange(0, count);
            }
            finally
            {
                if (guarded)
                    DecrementReferenceCount();
            }
        }

        public override string ToString()
        {
            return $"{GetType().Name}({m_Version})";
        }

        // Explicit IAsyncOperation implementation
        Type IAsyncOperation.ResultType => typeof(TObject);
        int IAsyncOperation.Version => m_Version;
        string IAsyncOperation.DebugName => DebugName;
        int IAsyncOperation.ReferenceCount => m_ReferenceCount;
        float IAsyncOperation.PercentComplete => PercentCompleteInternal;
        AsyncOperationStatus IAsyncOperation.Status => m_Status;
        Exception IAsyncOperation.OperationException => m_Error;
        bool IAsyncOperation.IsDone => IsDone;
        Action<IAsyncOperation> IAsyncOperation.OnDestroy
        {
            set => m_OnDestroyAction = value;
        }
        AsyncOperationHandle IAsyncOperation.Handle => Handle;
        Task<object> IAsyncOperation.Task => UntypedTask;

        event Action<AsyncOperationHandle> IAsyncOperation.CompletedTypeless
        {
            add => CompletedTypelessInternal += value;
            remove => CompletedTypelessInternal -= value;
        }

        event Action<AsyncOperationHandle> IAsyncOperation.Destroyed
        {
            add => DestroyedInternal += value;
            remove => DestroyedInternal -= value;
        }

        object IAsyncOperation.GetResultAsObject() => Result;
        void IAsyncOperation.IncrementReferenceCount() => IncrementReferenceCount();
        void IAsyncOperation.DecrementReferenceCount() => DecrementReferenceCount();
        void IAsyncOperation.InvokeCompletionEvent() => InvokeCompletionEvent();
        void IAsyncOperation.Start(ResourceManager rm, AsyncOperationHandle dependency, DelegateList<float> updateCallbacks) => Start(rm, dependency, updateCallbacks);
        void IAsyncOperation.GetDependencies(List<AsyncOperationHandle> deps) => GetDependencies(deps);
        DownloadStatus IAsyncOperation.GetDownloadStatus(HashSet<object> visited) => InternalGetDownloadStatus(visited);
    }

    internal static class PlatformUtilities
    {
        public static bool PlatformUsesMultiThreading(RuntimePlatform platform)
        {
            return platform != RuntimePlatform.WebGLPlayer;
        }
    }
}
