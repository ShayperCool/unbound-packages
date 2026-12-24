using System;
using System.Collections;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace UnityEngine.ResourceManagement.AsyncOperations
{
    public struct AsyncOperationHandle : IEnumerator
    {
        internal IAsyncOperation m_InternalOp;
        internal int m_Version;
        internal string m_LocationName;

        internal AsyncOperationHandle(IAsyncOperation op)
        {
            m_InternalOp = op;
            m_Version = op != null ? op.Version : 0;
            m_LocationName = null;
        }

        internal AsyncOperationHandle(IAsyncOperation op, int version)
        {
            m_InternalOp = op;
            m_Version = version;
            m_LocationName = null;
        }

        internal AsyncOperationHandle(IAsyncOperation op, string locationName)
        {
            m_InternalOp = op;
            m_Version = op != null ? op.Version : 0;
            m_LocationName = locationName;
        }

        internal AsyncOperationHandle(IAsyncOperation op, int version, string locationName)
        {
            m_InternalOp = op;
            m_Version = version;
            m_LocationName = locationName;
        }

        private IAsyncOperation InternalOp
        {
            get
            {
                if (m_InternalOp == null || m_InternalOp.Version != m_Version)
                    throw new Exception("Attempting to use an invalid operation handle");
                return m_InternalOp;
            }
        }

        internal string LocationName
        {
            get => m_LocationName;
            set => m_LocationName = value;
        }

        public string DebugName
        {
            get
            {
                if (!IsValid())
                    return "InvalidHandle";
                return m_InternalOp.DebugName;
            }
        }

        public bool IsDone => !IsValid() || m_InternalOp.IsDone;
        public Exception OperationException => InternalOp.OperationException;
        public float PercentComplete => InternalOp.PercentComplete;
        public object Result => InternalOp.GetResultAsObject();
        public AsyncOperationStatus Status => InternalOp.Status;
        public Task<object> Task => InternalOp.Task;

        public event Action<AsyncOperationHandle> Completed
        {
            add => InternalOp.CompletedTypeless += value;
            remove => InternalOp.CompletedTypeless -= value;
        }

        public event Action<AsyncOperationHandle> Destroyed
        {
            add => InternalOp.Destroyed += value;
            remove => InternalOp.Destroyed -= value;
        }

        public AsyncOperationHandle<T> Convert<T>()
        {
            var op = InternalOp;
            if (op is AsyncOperationBase<T> typedOp)
                return new AsyncOperationHandle<T>(typedOp, m_Version, m_LocationName);
            throw new InvalidCastException($"Cannot convert AsyncOperationHandle of type {op.ResultType} to AsyncOperationHandle<{typeof(T)}>.");
        }

        public bool Equals(AsyncOperationHandle other)
        {
            return m_Version == other.m_Version && ReferenceEquals(m_InternalOp, other.m_InternalOp);
        }

        public override int GetHashCode()
        {
            return m_InternalOp == null ? 0 : (m_InternalOp.GetHashCode() * 397) ^ m_Version;
        }

        public void GetDependencies(List<AsyncOperationHandle> deps)
        {
            InternalOp.GetDependencies(deps);
        }

        public DownloadStatus GetDownloadStatus()
        {
            return InternalGetDownloadStatus(new HashSet<object>());
        }

        internal DownloadStatus InternalGetDownloadStatus(HashSet<object> visited)
        {
            if (visited == null)
                visited = new HashSet<object>();
            return visited.Add(InternalOp) ? InternalOp.GetDownloadStatus(visited) : new DownloadStatus { IsDone = IsDone };
        }

        public bool IsValid()
        {
            return m_InternalOp != null && m_InternalOp.Version == m_Version;
        }

        internal AsyncOperationHandle Acquire()
        {
            InternalOp.IncrementReferenceCount();
            return this;
        }

        public void Release()
        {
            if (IsValid())
                m_InternalOp.DecrementReferenceCount();
        }

        public void ReleaseHandleOnCompletion()
        {
            Completed += OnReleaseHandleOnCompletion;
        }

        private static void OnReleaseHandleOnCompletion(AsyncOperationHandle handle)
        {
            handle.Release();
        }

        public object WaitForCompletion()
        {
            if (!IsValid())
                return null;
            if (!m_InternalOp.IsDone)
                m_InternalOp.WaitForCompletion();
            return IsValid() ? m_InternalOp.GetResultAsObject() : null;
        }

        object IEnumerator.Current => null;

        bool IEnumerator.MoveNext() => !IsDone;

        void IEnumerator.Reset() { }
    }

    public struct AsyncOperationHandle<TObject> : IEnumerator, IEquatable<AsyncOperationHandle<TObject>>
    {
        internal AsyncOperationBase<TObject> m_InternalOp;
        internal int m_Version;
        internal string m_LocationName;

        internal AsyncOperationHandle(AsyncOperationBase<TObject> op)
        {
            m_InternalOp = op;
            m_Version = op != null ? op.Version : 0;
            m_LocationName = null;
        }

        internal AsyncOperationHandle(AsyncOperationBase<TObject> op, int version)
        {
            m_InternalOp = op;
            m_Version = version;
            m_LocationName = null;
        }

        internal AsyncOperationHandle(AsyncOperationBase<TObject> op, string locationName)
        {
            m_InternalOp = op;
            m_Version = op != null ? op.Version : 0;
            m_LocationName = locationName;
        }

        internal AsyncOperationHandle(AsyncOperationBase<TObject> op, int version, string locationName)
        {
            m_InternalOp = op;
            m_Version = version;
            m_LocationName = locationName;
        }

        private AsyncOperationBase<TObject> InternalOp
        {
            get
            {
                if (m_InternalOp == null || m_InternalOp.Version != m_Version)
                    throw new Exception("Attempting to use an invalid operation handle");
                return m_InternalOp;
            }
        }

        internal string LocationName
        {
            get => m_LocationName;
            set => m_LocationName = value;
        }

        public string DebugName
        {
            get
            {
                if (!IsValid())
                    return "InvalidHandle";
                return ((IAsyncOperation)m_InternalOp).DebugName;
            }
        }

        public bool IsDone => !IsValid() || m_InternalOp.IsDone;
        public Exception OperationException => InternalOp.OperationExceptionInternal;
        public float PercentComplete => InternalOp.PercentCompleteInternal;
        public TObject Result => InternalOp.Result;
        public AsyncOperationStatus Status => InternalOp.StatusInternal;
        public Task<TObject> Task => InternalOp.TypedTask;

        public event Action<AsyncOperationHandle<TObject>> Completed
        {
            add => InternalOp.Completed += value;
            remove => InternalOp.Completed -= value;
        }

        public event Action<AsyncOperationHandle> CompletedTypeless
        {
            add => InternalOp.CompletedTypelessInternal += value;
            remove => InternalOp.CompletedTypelessInternal -= value;
        }

        public event Action<AsyncOperationHandle> Destroyed
        {
            add => InternalOp.DestroyedInternal += value;
            remove => InternalOp.DestroyedInternal -= value;
        }

        public bool Equals(AsyncOperationHandle<TObject> other)
        {
            return m_Version == other.m_Version && ReferenceEquals(m_InternalOp, other.m_InternalOp);
        }

        public override int GetHashCode()
        {
            return m_InternalOp == null ? 0 : (m_InternalOp.GetHashCode() * 397) ^ m_Version;
        }

        public void GetDependencies(List<AsyncOperationHandle> deps)
        {
            InternalOp.GetDependencies(deps);
        }

        public DownloadStatus GetDownloadStatus()
        {
            return InternalGetDownloadStatus(new HashSet<object>());
        }

        internal DownloadStatus InternalGetDownloadStatus(HashSet<object> visited)
        {
            if (visited == null)
                visited = new HashSet<object>();
            return visited.Add(InternalOp) ? InternalOp.InternalGetDownloadStatus(visited) : new DownloadStatus { IsDone = IsDone };
        }

        public bool IsValid()
        {
            return m_InternalOp != null && m_InternalOp.Version == m_Version;
        }

        internal AsyncOperationHandle<TObject> Acquire()
        {
            InternalOp.IncrementReferenceCount();
            return this;
        }

        public void Release()
        {
            if (IsValid())
                m_InternalOp.DecrementReferenceCount();
        }

        public void ReleaseHandleOnCompletion()
        {
            Completed += OnReleaseHandleOnCompletion;
        }

        private static void OnReleaseHandleOnCompletion(AsyncOperationHandle<TObject> handle)
        {
            handle.Release();
        }

        public TObject WaitForCompletion()
        {
            if (!IsValid())
                return default;
            if (!m_InternalOp.IsDone)
                m_InternalOp.WaitForCompletion();
            return IsValid() ? m_InternalOp.Result : default;
        }

        object IEnumerator.Current => null;

        bool IEnumerator.MoveNext() => !IsDone;

        void IEnumerator.Reset() { }

        public static implicit operator AsyncOperationHandle(AsyncOperationHandle<TObject> obj)
        {
            return new AsyncOperationHandle(obj.m_InternalOp, obj.m_Version, obj.m_LocationName);
        }
    }
}
