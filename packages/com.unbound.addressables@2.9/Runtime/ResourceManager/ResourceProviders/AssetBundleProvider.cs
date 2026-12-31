using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.ResourceManagement.AsyncOperations;
using UnityEngine.ResourceManagement.Exceptions;
using UnityEngine.ResourceManagement.ResourceLocations;
using UnityEngine.ResourceManagement.Util;
using UnityEngine.Serialization;

namespace UnityEngine.ResourceManagement.ResourceProviders
{
    public enum AssetLoadMode
    {
        RequestedAssetAndDependencies = 0,
        AllPackedAssetsAndDependencies = 1
    }

    [Serializable]
    public class AssetBundleRequestOptions : ILocationSizeData
    {
        [FormerlySerializedAs("m_hash")]
        [SerializeField]
        private string m_Hash = "";

        [FormerlySerializedAs("m_crc")]
        [SerializeField]
        private uint m_Crc;

        [FormerlySerializedAs("m_timeout")]
        [SerializeField]
        private int m_Timeout;

        [FormerlySerializedAs("m_chunkedTransfer")]
        [SerializeField]
        private bool m_ChunkedTransfer;

        [FormerlySerializedAs("m_redirectLimit")]
        [SerializeField]
        private int m_RedirectLimit = -1;

        [FormerlySerializedAs("m_retryCount")]
        [SerializeField]
        private int m_RetryCount;

        [SerializeField]
        private string m_BundleName = null;

        [SerializeField]
        private AssetLoadMode m_AssetLoadMode = AssetLoadMode.RequestedAssetAndDependencies;

        [SerializeField]
        private long m_BundleSize;

        [SerializeField]
        private bool m_UseCrcForCachedBundles;

        [SerializeField]
        private bool m_UseUWRForLocalBundles;

        [SerializeField]
        private bool m_ClearOtherCachedVersionsWhenLoaded;

        public string Hash { get => m_Hash; set => m_Hash = value; }
        public uint Crc { get => m_Crc; set => m_Crc = value; }
        public int Timeout { get => m_Timeout; set => m_Timeout = value; }
        public bool ChunkedTransfer { get => m_ChunkedTransfer; set => m_ChunkedTransfer = value; }
        public int RedirectLimit { get => m_RedirectLimit; set => m_RedirectLimit = value; }
        public int RetryCount { get => m_RetryCount; set => m_RetryCount = value; }
        public string BundleName { get => m_BundleName; set => m_BundleName = value; }
        public AssetLoadMode AssetLoadMode { get => m_AssetLoadMode; set => m_AssetLoadMode = value; }
        public long BundleSize { get => m_BundleSize; set => m_BundleSize = value; }
        public bool UseCrcForCachedBundle { get => m_UseCrcForCachedBundles; set => m_UseCrcForCachedBundles = value; }
        public bool UseUnityWebRequestForLocalBundles { get => m_UseUWRForLocalBundles; set => m_UseUWRForLocalBundles = value; }
        public bool ClearOtherCachedVersionsWhenLoaded { get => m_ClearOtherCachedVersionsWhenLoaded; set => m_ClearOtherCachedVersionsWhenLoaded = value; }

        public virtual long ComputeSize(IResourceLocation location, ResourceManager resourceManager)
        {
            var id = resourceManager != null ? resourceManager.TransformInternalId(location) : location?.InternalId;
            if (!ResourceManagerConfig.IsPathRemote(id))
                return 0;
            var hash = Hash128.Parse(Hash);
            if (hash.isValid && Caching.IsVersionCached(new CachedAssetBundle(BundleName, hash)))
                return 0;
            return BundleSize;
        }
    }

    public class AssetBundleResource : IAssetBundleResource, IUpdateReceiver
    {
        public enum LoadType
        {
            None = 0,
            Local = 1,
            Web = 2
        }

        private AssetBundle m_AssetBundle;
        private AsyncOperation m_RequestOperation;
        private WebRequestQueueOperation m_WebRequestQueueOperation;
        private ProvideHandle m_ProvideHandle;
        private AssetBundleRequestOptions m_Options;
        private bool m_RequestCompletedCallbackCalled;
        private int m_Retries;
        private long m_BytesToDownload;
        private long m_DownloadedBytes;
        private bool m_Completed;
        private AssetBundleUnloadOperation m_UnloadOperation;
        private string m_TransformedInternalId;
        private AssetBundleRequest m_PreloadRequest;
        private bool m_PreloadCompleted;
        private Func<UnityWebRequestResult, bool> m_RequestRetryCallback;

        public AssetBundle GetAssetBundle()
        {
            return m_AssetBundle;
        }

        public AssetBundleRequest GetAssetPreloadRequest()
        {
            if (m_PreloadCompleted || m_AssetBundle == null)
                return null;
            if (m_Options != null && m_Options.AssetLoadMode == AssetLoadMode.AllPackedAssetsAndDependencies)
            {
                if (m_PreloadRequest == null)
                {
                    m_PreloadRequest = m_AssetBundle.LoadAllAssetsAsync();
                    m_PreloadRequest.completed += _ => m_PreloadCompleted = true;
                }
                return m_PreloadRequest;
            }
            return null;
        }

        public static void GetLoadInfo(ProvideHandle handle, out LoadType loadType, out string path)
        {
            path = handle.ResourceManager.TransformInternalId(handle.Location);
            var options = handle.Location.Data as AssetBundleRequestOptions;
            bool forceUwr = options != null && options.UseUnityWebRequestForLocalBundles;
            if (forceUwr || ResourceManagerConfig.ShouldPathUseWebRequest(path))
                loadType = LoadType.Web;
            else
                loadType = LoadType.Local;
        }

        public void Start(ProvideHandle provideHandle, AssetBundleUnloadOperation unloadOp, Func<UnityWebRequestResult, bool> requestRetryCallback)
        {
            m_ProvideHandle = provideHandle;
            m_Options = provideHandle.Location.Data as AssetBundleRequestOptions;
            m_UnloadOperation = unloadOp;
            m_RequestRetryCallback = requestRetryCallback;
            m_Retries = 0;
            m_Completed = false;
            m_RequestCompletedCallbackCalled = false;
            m_BytesToDownload = m_Options != null ? m_Options.ComputeSize(provideHandle.Location, provideHandle.ResourceManager) : 0;
            m_DownloadedBytes = 0;

            m_ProvideHandle.SetProgressCallback(PercentComplete);
            m_ProvideHandle.SetDownloadProgressCallbacks(GetDownloadStatus);
            m_ProvideHandle.SetWaitForCompletionCallback(WaitForCompletionHandler);

            BeginOperation();
        }

        private float PercentComplete()
        {
            return m_RequestOperation != null ? m_RequestOperation.progress : 0f;
        }

        private DownloadStatus GetDownloadStatus()
        {
            var status = new DownloadStatus
            {
                TotalBytes = m_BytesToDownload,
                IsDone = m_Completed
            };
            if (m_BytesToDownload > 0)
            {
                if (m_WebRequestQueueOperation != null && m_WebRequestQueueOperation.Result != null && m_WebRequestQueueOperation.Result.webRequest != null)
                    m_DownloadedBytes = (long)m_WebRequestQueueOperation.Result.webRequest.downloadedBytes;
                status.DownloadedBytes = m_Completed ? m_BytesToDownload : m_DownloadedBytes;
            }
            return status;
        }

        private void BeginOperation()
        {
            GetLoadInfo(m_ProvideHandle, out var loadType, out m_TransformedInternalId);
            if (m_UnloadOperation != null && !m_UnloadOperation.isDone)
            {
                m_UnloadOperation.completed += _ => BeginLoad(loadType);
                return;
            }
            BeginLoad(loadType);
        }

        private void BeginLoad(LoadType loadType)
        {
            bool isDownloadOnly = m_ProvideHandle.Location is DownloadOnlyLocation;
            if (loadType == LoadType.Local)
            {
                string localPath = m_TransformedInternalId;
                if (!string.IsNullOrEmpty(localPath) && localPath.StartsWith("file://", StringComparison.OrdinalIgnoreCase))
                    localPath = new Uri(localPath).LocalPath;
                if (isDownloadOnly)
                {
                    m_Completed = true;
                    m_AssetBundle = null;
                    m_ProvideHandle.Complete(this, true, null);
                    return;
                }
                if (string.IsNullOrEmpty(localPath))
                {
                    CompleteBundleLoad(null, new ProviderException("Local AssetBundle path is null or empty.", m_ProvideHandle.Location));
                    return;
                }
                uint crc = m_Options != null ? m_Options.Crc : 0;
                // Do not pre-check File.Exists(localPath): on Android, Unbound lazily extracts
                // .bundle files from APK assets inside AssetBundle.LoadFromFileAsync.
                m_RequestOperation = AssetBundle.LoadFromFileAsync(localPath, crc);
                if (m_RequestOperation != null)
                {
                    if (m_RequestOperation.isDone)
                        LocalRequestOperationCompleted(m_RequestOperation);
                    else
                        m_RequestOperation.completed += LocalRequestOperationCompleted;
                }
                else
                {
                    CompleteBundleLoad(null, new ProviderException($"Failed to start AssetBundle load: {localPath}", m_ProvideHandle.Location));
                }
            }
            else
            {
                var req = CreateWebRequest(m_TransformedInternalId);
                if (isDownloadOnly && req.downloadHandler is DownloadHandlerAssetBundle dh)
                    dh.autoLoadAssetBundle = false;
                m_ProvideHandle.ResourceManager.WebRequestOverride?.Invoke(req);
                m_WebRequestQueueOperation = WebRequestQueue.QueueRequest(req);
                if (m_WebRequestQueueOperation.IsDone)
                    BeginWebRequestOperation(m_WebRequestQueueOperation.Result);
                else
                    m_WebRequestQueueOperation.OnComplete += BeginWebRequestOperation;
            }
        }

        private UnityWebRequest CreateWebRequest(string url)
        {
            UnityWebRequest req;
            if (m_Options == null)
            {
                req = UnityWebRequestAssetBundle.GetAssetBundle(url);
            }
            else if (!string.IsNullOrEmpty(m_Options.Hash))
            {
                var cached = new CachedAssetBundle(m_Options.BundleName, Hash128.Parse(m_Options.Hash));
                uint crc = m_Options.UseCrcForCachedBundle || !Caching.IsVersionCached(cached) ? m_Options.Crc : 0;
                req = UnityWebRequestAssetBundle.GetAssetBundle(url, cached, crc);
            }
            else
            {
                req = UnityWebRequestAssetBundle.GetAssetBundle(url, m_Options.Crc);
            }

            if (m_Options != null)
            {
                if (m_Options.Timeout > 0)
                    req.timeout = m_Options.Timeout;
                if (m_Options.RedirectLimit > 0)
                    req.redirectLimit = m_Options.RedirectLimit;
            }
            if (m_ProvideHandle.ResourceManager.CertificateHandlerInstance != null)
                req.certificateHandler = m_ProvideHandle.ResourceManager.CertificateHandlerInstance;
            return req;
        }

        private void BeginWebRequestOperation(UnityWebRequestAsyncOperation asyncOp)
        {
            m_RequestOperation = asyncOp;
            if (asyncOp == null)
            {
                CompleteBundleLoad(null, new RemoteProviderException($"Failed to send web request for {m_TransformedInternalId}", m_ProvideHandle.Location));
                return;
            }
            if (asyncOp.isDone)
                WebRequestOperationCompleted(asyncOp);
            else
                asyncOp.completed += WebRequestOperationCompleted;
        }

        private void LocalRequestOperationCompleted(AsyncOperation op)
        {
            if (m_RequestCompletedCallbackCalled)
                return;
            m_RequestCompletedCallbackCalled = true;
            var abReq = op as AssetBundleCreateRequest;
            m_AssetBundle = abReq != null ? abReq.assetBundle : null;
            CompleteBundleLoad(m_AssetBundle, m_AssetBundle == null ? new ProviderException($"Unable to load AssetBundle from {m_TransformedInternalId}", m_ProvideHandle.Location) : null);
        }

        private void WebRequestOperationCompleted(AsyncOperation op)
        {
            if (m_RequestCompletedCallbackCalled)
                return;
            m_RequestCompletedCallbackCalled = true;
            var uwrOp = op as UnityWebRequestAsyncOperation;
            var req = uwrOp?.webRequest;
            if (req != null && UnityWebRequestUtilities.RequestHasErrors(req, out var errResult))
            {
                req.Dispose();
                if (m_Options != null && m_Retries < m_Options.RetryCount && (m_RequestRetryCallback == null || m_RequestRetryCallback(errResult)))
                {
                    m_Retries++;
                    m_RequestCompletedCallbackCalled = false;
                    BeginLoad(LoadType.Web);
                    return;
                }
                CompleteBundleLoad(null, new RemoteProviderException($"Unable to load AssetBundle from {m_TransformedInternalId}", m_ProvideHandle.Location, errResult));
                return;
            }

            if (m_ProvideHandle.Location is DownloadOnlyLocation)
            {
                req?.Dispose();
                m_Completed = true;
                m_AssetBundle = null;
                m_ProvideHandle.Complete(this, true, null);
                return;
            }

            if (req != null && req.downloadHandler is DownloadHandlerAssetBundle dh)
                m_AssetBundle = dh.assetBundle;
            req?.Dispose();
            CompleteBundleLoad(m_AssetBundle, m_AssetBundle == null ? new RemoteProviderException($"AssetBundle was null for {m_TransformedInternalId}", m_ProvideHandle.Location) : null);
        }

        private void CompleteBundleLoad(AssetBundle bundle, Exception ex)
        {
            m_Completed = true;
            m_AssetBundle = bundle;
            m_ProvideHandle.Complete(this, bundle != null && ex == null, ex);
        }

        private bool WaitForCompletionHandler()
        {
            if (m_Completed)
                return true;
            if (m_UnloadOperation != null && !m_UnloadOperation.isDone)
            {
                m_UnloadOperation.WaitForCompletion();
                m_UnloadOperation = null;
                if (m_RequestOperation == null && !m_Completed)
                {
                    GetLoadInfo(m_ProvideHandle, out var loadType, out m_TransformedInternalId);
                    BeginLoad(loadType);
                }
            }
            if (m_RequestOperation is AssetBundleCreateRequest abReq)
            {
                m_RequestCompletedCallbackCalled = true;
                m_AssetBundle = abReq.assetBundle;
                if (!m_Completed)
                    CompleteBundleLoad(m_AssetBundle, m_AssetBundle == null ? new ProviderException($"Unable to load AssetBundle from {m_TransformedInternalId}", m_ProvideHandle.Location) : null);
                return true;
            }
            if (m_WebRequestQueueOperation != null && !m_WebRequestQueueOperation.IsDone)
            {
                WebRequestQueue.WaitForRequestToBeActive(m_WebRequestQueueOperation, 100);
            }
            if (m_RequestOperation is UnityWebRequestAsyncOperation uwrOp)
            {
                var sw = System.Diagnostics.Stopwatch.StartNew();
                while (!uwrOp.isDone && sw.ElapsedMilliseconds < 5000)
                    System.Threading.Thread.Sleep(1);
                if (uwrOp.isDone && !m_Completed)
                    WebRequestOperationCompleted(uwrOp);
            }
            return true;
        }

        public bool Unload(out AssetBundleUnloadOperation unloadOp)
        {
            unloadOp = null;
            if (m_AssetBundle != null)
            {
                unloadOp = m_AssetBundle.UnloadAsync(true);
                m_AssetBundle = null;
                return true;
            }
            return false;
        }

        public void Update(float unscaledDeltaTime)
        {
        }
    }

    [DisplayName("AssetBundle Provider")]
    public class AssetBundleProvider : ResourceProviderBase
    {
        protected internal static Dictionary<string, AssetBundleUnloadOperation> UnloadingBundles { get; } = new Dictionary<string, AssetBundleUnloadOperation>();

        public static int UnloadingAssetBundleCount => UnloadingBundles.Count;

        public static void WaitForAllUnloadingBundlesToComplete()
        {
            if (UnloadingBundles.Count == 0)
                return;
            var ops = new List<AssetBundleUnloadOperation>(UnloadingBundles.Values);
            for (int i = 0; i < ops.Count; i++)
                ops[i]?.WaitForCompletion();
            UnloadingBundles.Clear();
        }

        public override Type GetDefaultType(IResourceLocation location)
        {
            return typeof(IAssetBundleResource);
        }

        public virtual bool ShouldRetryDownloadError(UnityWebRequestResult uwrResult)
        {
            return uwrResult != null && uwrResult.ShouldRetryDownloadError();
        }

        public override void Provide(ProvideHandle providerInterface)
        {
            string id = providerInterface.Location.InternalId;
            UnloadingBundles.TryGetValue(id, out var unloadOp);
            var resource = new AssetBundleResource();
            resource.Start(providerInterface, unloadOp, ShouldRetryDownloadError);
        }

        public override void Release(IResourceLocation location, object asset)
        {
            if (location == null || asset == null)
                return;
            if (asset is AssetBundleResource abRes)
            {
                if (abRes.Unload(out var unloadOp) && unloadOp != null && !unloadOp.isDone)
                {
                    string id = location.InternalId;
                    UnloadingBundles[id] = unloadOp;
                    unloadOp.completed += _ =>
                    {
                        if (UnloadingBundles.TryGetValue(id, out var cur) && ReferenceEquals(cur, unloadOp))
                            UnloadingBundles.Remove(id);
                    };
                }
            }
        }
    }

    [DisplayName("Assets from Bundles Provider")]
    public class BundledAssetProvider : ResourceProviderBase
    {
        public override void Provide(ProvideHandle provideHandle)
        {
            AssetBundle bundle = null;
            var deps = new List<object>();
            provideHandle.GetDependencies(deps);
            for (int i = 0; i < deps.Count; i++)
            {
                if (deps[i] is IAssetBundleResource abRes)
                {
                    bundle = abRes.GetAssetBundle();
                    if (bundle != null)
                        break;
                }
            }

            if (bundle == null)
            {
                provideHandle.Complete<object>(null, false, new ProviderException($"Unable to find AssetBundle dependency for {provideHandle.Location.InternalId}.", provideHandle.Location));
                return;
            }

            string id = provideHandle.ResourceManager.TransformInternalId(provideHandle.Location);
            Type requestedType = provideHandle.Type;
            try
            {
                object result = null;
                if (requestedType.IsArray)
                {
                    var all = bundle.LoadAssetWithSubAssets(id);
                    if ((all == null || all.Length == 0 || !HasMatchingType(all, requestedType.GetElementType()))
                        && typeof(Sprite).IsAssignableFrom(requestedType.GetElementType()))
                    {
                        var atlasSprites = LoadAtlasSprites(bundle, id);
                        if (atlasSprites != null)
                            all = atlasSprites;
                    }
                    result = ResourceManagerConfig.CreateArrayResult(requestedType, all);
                }
                else if (requestedType.IsGenericType
                    && (requestedType.GetGenericTypeDefinition() == typeof(IList<>) || typeof(System.Collections.IList).IsAssignableFrom(requestedType)))
                {
                    var elemType = requestedType.GetGenericArguments()[0];
                    var all = bundle.LoadAssetWithSubAssets(id);
                    if ((all == null || all.Length == 0 || !HasMatchingType(all, elemType))
                        && typeof(Sprite).IsAssignableFrom(elemType))
                    {
                        var atlasSprites = LoadAtlasSprites(bundle, id);
                        if (atlasSprites != null)
                            all = atlasSprites;
                    }
                    result = ResourceManagerConfig.CreateListResult(requestedType, all);
                }
                else if (ResourceManagerConfig.ExtractKeyAndSubKey(id, out var mainKey, out var subKey))
                {
                    var all = bundle.LoadAssetWithSubAssets(mainKey, requestedType);
                    if (all != null)
                    {
                        for (int i = 0; i < all.Length; i++)
                        {
                            if (all[i] != null && string.Equals(all[i].name, subKey, StringComparison.Ordinal))
                            {
                                result = all[i];
                                break;
                            }
                        }
                    }
                    if (result == null && requestedType.IsAssignableFrom(typeof(Sprite)))
                    {
                        var atlas = bundle.LoadAsset<UnityEngine.U2D.SpriteAtlas>(mainKey);
                        if (atlas != null)
                            result = atlas.GetSprite(subKey);
                    }
                }
                else
                {
                    result = bundle.LoadAsset(id, requestedType);
                }

                provideHandle.Complete(result, result != null, result != null ? null : new ProviderException($"Unable to load asset {id} of type {requestedType} from AssetBundle.", provideHandle.Location));
            }
            catch (Exception ex)
            {
                provideHandle.Complete<object>(null, false, ex);
            }
        }

        private static bool HasMatchingType(UnityEngine.Object[] objects, Type elemType)
        {
            if (objects == null || elemType == null)
                return false;
            for (int i = 0; i < objects.Length; i++)
            {
                if (objects[i] != null && elemType.IsAssignableFrom(objects[i].GetType()))
                    return true;
            }
            return false;
        }

        private static UnityEngine.Object[] LoadAtlasSprites(AssetBundle bundle, string id)
        {
            var atlas = bundle.LoadAsset<UnityEngine.U2D.SpriteAtlas>(id);
            if (atlas == null || atlas.spriteCount <= 0)
                return null;
            var sprites = new Sprite[atlas.spriteCount];
            int count = atlas.GetSprites(sprites);
            if (count <= 0)
                return null;
            var result = new UnityEngine.Object[count];
            for (int i = 0; i < count; i++)
                result[i] = sprites[i];
            return result;
        }
    }
}
