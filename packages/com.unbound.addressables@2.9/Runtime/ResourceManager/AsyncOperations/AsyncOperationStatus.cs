using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine.ResourceManagement.Util;

namespace UnityEngine.ResourceManagement.AsyncOperations
{
    public enum AsyncOperationStatus
    {
        None = 0,
        Succeeded = 1,
        Failed = 2
    }

    public struct DownloadStatus
    {
        public long TotalBytes;
        public long DownloadedBytes;
        public bool IsDone;

        public float Percent
        {
            get
            {
                if (TotalBytes > 0)
                    return (float)((double)DownloadedBytes / TotalBytes);
                return IsDone ? 1f : 0f;
            }
        }
    }

    public interface ICachable
    {
        IOperationCacheKey Key { get; set; }
    }

    public interface IAsyncOperation
    {
        Type ResultType { get; }
        int Version { get; }
        string DebugName { get; }
        int ReferenceCount { get; }
        float PercentComplete { get; }
        AsyncOperationStatus Status { get; }
        Exception OperationException { get; }
        bool IsDone { get; }
        Action<IAsyncOperation> OnDestroy { set; }
        AsyncOperationHandle Handle { get; }
        Task<object> Task { get; }

        event Action<AsyncOperationHandle> CompletedTypeless;
        event Action<AsyncOperationHandle> Destroyed;

        object GetResultAsObject();
        void IncrementReferenceCount();
        void DecrementReferenceCount();
        void InvokeCompletionEvent();
        void Start(ResourceManager rm, AsyncOperationHandle dependency, DelegateList<float> updateCallbacks);
        void GetDependencies(List<AsyncOperationHandle> deps);
        DownloadStatus GetDownloadStatus(HashSet<object> visited);
        void WaitForCompletion();
    }
}
