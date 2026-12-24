using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Networking;

namespace UnityEngine.ResourceManagement.Util
{
    public static class ResourceManagerConfig
    {
        public static bool ExtractKeyAndSubKey(object keyObj, out string mainKey, out string subKey)
        {
            if (keyObj is string key && !string.IsNullOrEmpty(key))
            {
                int i = key.IndexOf('[');
                if (i > 0)
                {
                    int j = key.LastIndexOf(']');
                    if (j > i)
                    {
                        mainKey = key.Substring(0, i);
                        subKey = key.Substring(i + 1, j - (i + 1));
                        return true;
                    }
                }
            }
            mainKey = null;
            subKey = null;
            return false;
        }

        public static bool IsPathRemote(string path)
        {
            return path != null && path.StartsWith("http", StringComparison.OrdinalIgnoreCase);
        }

        public static string StripQueryParameters(string path)
        {
            if (path != null)
            {
                int idx = path.IndexOf('?');
                if (idx >= 0)
                    return path.Substring(0, idx);
            }
            return path;
        }

        public static bool ShouldPathUseWebRequest(string path)
        {
            if (string.IsNullOrEmpty(path))
                return false;
            if (IsPathRemote(path))
                return true;
            if (path.StartsWith("jar:", StringComparison.OrdinalIgnoreCase))
                return true;
            if (path.Contains("://"))
                return true;
            return false;
        }

        public static Array CreateArrayResult(Type type, UnityEngine.Object[] allAssets)
        {
            Type elementType = type.GetElementType();
            if (elementType == null)
                return null;
            int count = 0;
            if (allAssets != null)
            {
                for (int i = 0; i < allAssets.Length; i++)
                {
                    if (allAssets[i] != null && elementType.IsAssignableFrom(allAssets[i].GetType()))
                        count++;
                }
            }
            Array array = Array.CreateInstance(elementType, count);
            if (allAssets != null)
            {
                int idx = 0;
                for (int i = 0; i < allAssets.Length; i++)
                {
                    if (allAssets[i] != null && elementType.IsAssignableFrom(allAssets[i].GetType()))
                        array.SetValue(allAssets[i], idx++);
                }
            }
            return array;
        }

        public static TObject CreateArrayResult<TObject>(UnityEngine.Object[] allAssets) where TObject : class
        {
            return CreateArrayResult(typeof(TObject), allAssets) as TObject;
        }

        public static IList CreateListResult(Type type, UnityEngine.Object[] allAssets)
        {
            Type[] genArgs = type.GetGenericArguments();
            Type elementType = genArgs.Length > 0 ? genArgs[0] : typeof(UnityEngine.Object);
            Type listType = typeof(List<>).MakeGenericType(elementType);
            IList list = (IList)Activator.CreateInstance(listType);
            if (allAssets != null)
            {
                for (int i = 0; i < allAssets.Length; i++)
                {
                    if (allAssets[i] != null && elementType.IsAssignableFrom(allAssets[i].GetType()))
                        list.Add(allAssets[i]);
                }
            }
            return list;
        }

        public static TObject CreateListResult<TObject>(UnityEngine.Object[] allAssets)
        {
            return (TObject)CreateListResult(typeof(TObject), allAssets);
        }

        public static bool IsInstance<T1, T2>()
        {
            return typeof(T2).IsAssignableFrom(typeof(T1));
        }
    }

    public class UnityWebRequestResult
    {
        public string Error { get; set; }
        public long ResponseCode { get; }
        public UnityWebRequest.Result Result { get; }
        public string Method { get; }
        public string Url { get; }

        public UnityWebRequestResult(UnityWebRequest request)
        {
            if (request == null)
                return;
            try
            {
                Result = request.result;
                Error = request.error;
                ResponseCode = request.responseCode;
                Method = request.method;
                Url = request.url;
            }
            catch
            {
                // Request may have been disposed
            }
        }

        public bool ShouldRetryDownloadError()
        {
            if (string.IsNullOrEmpty(Error))
                return false;
            if (ResponseCode == 404 || ResponseCode == 403 || ResponseCode == 401)
                return false;
            return Result == UnityWebRequest.Result.ConnectionError
                || Result == UnityWebRequest.Result.ProtocolError
                || Result == UnityWebRequest.Result.DataProcessingError;
        }

        public override string ToString()
        {
            return $"{Method} {Url} : {Result} ({ResponseCode}) {Error}";
        }
    }

    public class UnityWebRequestUtilities
    {
        public static bool RequestHasErrors(UnityWebRequest webReq, out UnityWebRequestResult result)
        {
            result = null;
            if (webReq == null || !webReq.isDone)
                return false;
            switch (webReq.result)
            {
                case UnityWebRequest.Result.InProgress:
                case UnityWebRequest.Result.Success:
                    return false;
                case UnityWebRequest.Result.ConnectionError:
                case UnityWebRequest.Result.ProtocolError:
                case UnityWebRequest.Result.DataProcessingError:
                    result = new UnityWebRequestResult(webReq);
                    return true;
                default:
                    return false;
            }
        }

        public static bool IsAssetBundleDownloaded(UnityWebRequestAsyncOperation op)
        {
            if (op == null || op.webRequest == null)
                return false;
            if (op.webRequest.downloadHandler is DownloadHandlerAssetBundle dh)
                return dh.isDone;
            return op.isDone;
        }
    }
}

namespace UnityEngine.ResourceManagement
{
    public class WebRequestQueueOperation
    {
        private bool m_Completed;
        public UnityWebRequestAsyncOperation Result;
        public Action<UnityWebRequestAsyncOperation> OnComplete;
        internal UnityWebRequest m_WebRequest;

        public bool IsDone => m_Completed || Result != null;
        public UnityWebRequest WebRequest
        {
            get => m_WebRequest;
            internal set => m_WebRequest = value;
        }

        public WebRequestQueueOperation(UnityWebRequest request)
        {
            m_WebRequest = request;
        }

        internal void Complete(UnityWebRequestAsyncOperation asyncOp)
        {
            m_Completed = true;
            Result = asyncOp;
            OnComplete?.Invoke(Result);
        }
    }

    public static class WebRequestQueue
    {
        private static int s_MaxRequest = 3;
        private static readonly Queue<WebRequestQueueOperation> s_QueuedOperations = new Queue<WebRequestQueueOperation>();
        private static readonly List<UnityWebRequestAsyncOperation> s_ActiveRequests = new List<UnityWebRequestAsyncOperation>();

        public static void SetMaxConcurrentRequests(int maxRequests)
        {
            if (maxRequests < 1)
                throw new ArgumentException("MaxRequests must be 1 or greater.", nameof(maxRequests));
            s_MaxRequest = maxRequests;
        }

        public static WebRequestQueueOperation QueueRequest(UnityWebRequest request)
        {
            var queueOperation = new WebRequestQueueOperation(request);
            if (s_ActiveRequests.Count < s_MaxRequest)
            {
                BeginWebRequest(queueOperation);
            }
            else
            {
                s_QueuedOperations.Enqueue(queueOperation);
            }
            return queueOperation;
        }

        public static void WaitForRequestToBeActive(WebRequestQueueOperation request, int millisecondsTimeout)
        {
            if (request == null || request.IsDone)
                return;
            var sw = System.Diagnostics.Stopwatch.StartNew();
            if (s_QueuedOperations.Count > 0)
            {
                bool found = false;
                int count = s_QueuedOperations.Count;
                for (int i = 0; i < count; i++)
                {
                    var item = s_QueuedOperations.Dequeue();
                    if (!found && ReferenceEquals(item, request))
                        found = true;
                    else
                        s_QueuedOperations.Enqueue(item);
                }
                if (found)
                    BeginWebRequest(request);
            }
            while (!request.IsDone && sw.ElapsedMilliseconds < millisecondsTimeout)
            {
                System.Threading.Thread.Sleep(1);
            }
        }

        private static void BeginWebRequest(WebRequestQueueOperation queueOperation)
        {
            var request = queueOperation.WebRequest;
            UnityWebRequestAsyncOperation asyncOp = null;
            try
            {
                asyncOp = request.SendWebRequest();
                if (asyncOp != null)
                {
                    s_ActiveRequests.Add(asyncOp);
                    if (asyncOp.isDone)
                        OnWebAsyncOpComplete(asyncOp);
                    else
                        asyncOp.completed += OnWebAsyncOpComplete;
                }
            }
            catch (Exception ex)
            {
                Debug.LogException(ex);
            }
            queueOperation.Complete(asyncOp);
        }

        private static void OnWebAsyncOpComplete(AsyncOperation operation)
        {
            if (operation is UnityWebRequestAsyncOperation uwrOp)
                s_ActiveRequests.Remove(uwrOp);
            while (s_QueuedOperations.Count > 0 && s_ActiveRequests.Count < s_MaxRequest)
            {
                var next = s_QueuedOperations.Dequeue();
                BeginWebRequest(next);
            }
        }
    }
}
