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
using UnityEngine.U2D;

namespace UnityEngine.ResourceManagement.ResourceProviders
{
    [Serializable]
    public class ProviderLoadRequestOptions
    {
        [SerializeField]
        private bool m_IgnoreFailures;

        [SerializeField]
        private int m_WebRequestTimeout;

        [SerializeField]
        private string m_LocalCachePath;

        public bool IgnoreFailures { get => m_IgnoreFailures; set => m_IgnoreFailures = value; }
        public int WebRequestTimeout { get => m_WebRequestTimeout; set => m_WebRequestTimeout = value; }
        public string LocalCachePath { get => m_LocalCachePath; set => m_LocalCachePath = value; }

        public ProviderLoadRequestOptions Copy()
        {
            return (ProviderLoadRequestOptions)MemberwiseClone();
        }

        public class SerializationAdatapter : BinaryStorageBuffer.ISerializationAdapter<ProviderLoadRequestOptions>
        {
            IEnumerable<BinaryStorageBuffer.ISerializationAdapter> BinaryStorageBuffer.ISerializationAdapter.Dependencies => null;

            uint BinaryStorageBuffer.ISerializationAdapter.Serialize(BinaryStorageBuffer.Writer writer, object val)
            {
                var opts = val as ProviderLoadRequestOptions;
                return writer.Write(opts != null ? JsonUtility.ToJson(opts) : string.Empty);
            }

            object BinaryStorageBuffer.ISerializationAdapter.Deserialize(BinaryStorageBuffer.Reader reader, Type t, uint offset, out uint size)
            {
                string json = reader.ReadString(offset, out size);
                return string.IsNullOrEmpty(json) ? new ProviderLoadRequestOptions() : JsonUtility.FromJson<ProviderLoadRequestOptions>(json);
            }
        }
    }

    [DisplayName("Text Data Provider")]
    public class TextDataProvider : ResourceProviderBase
    {
        public bool IgnoreFailures { get; set; }

        public virtual object Convert(Type type, string text)
        {
            return text;
        }

        public override void Provide(ProvideHandle provideHandle)
        {
            string path = provideHandle.ResourceManager.TransformInternalId(provideHandle.Location);
            bool ignoreFailures = IgnoreFailures;
            int timeout = 0;
            if (provideHandle.Location.Data is ProviderLoadRequestOptions opts)
            {
                ignoreFailures = opts.IgnoreFailures;
                timeout = opts.WebRequestTimeout;
            }

            if (string.IsNullOrEmpty(path))
            {
                provideHandle.Complete<object>(null, ignoreFailures, ignoreFailures ? null : new ProviderException("TextDataProvider path is empty.", provideHandle.Location));
                return;
            }

            if (ResourceManagerConfig.IsPathRemote(path))
            {
                var req = UnityWebRequest.Get(path);
                if (timeout > 0)
                    req.timeout = timeout;
                provideHandle.ResourceManager.WebRequestOverride?.Invoke(req);
                var qop = WebRequestQueue.QueueRequest(req);
                void OnDone(UnityWebRequestAsyncOperation asyncOp)
                {
                    var uwr = asyncOp?.webRequest ?? req;
                    if (UnityWebRequestUtilities.RequestHasErrors(uwr, out var err))
                    {
                        uwr.Dispose();
                        provideHandle.Complete<object>(null, ignoreFailures, ignoreFailures ? null : new RemoteProviderException($"TextDataProvider failed for {path}", provideHandle.Location, err));
                        return;
                    }
                    string text = uwr.downloadHandler != null ? uwr.downloadHandler.text : string.Empty;
                    uwr.Dispose();
                    CompleteWithText(provideHandle, text, ignoreFailures);
                }

                if (qop.IsDone)
                {
                    if (qop.Result != null && qop.Result.isDone)
                        OnDone(qop.Result);
                    else if (qop.Result != null)
                        qop.Result.completed += op => OnDone(op as UnityWebRequestAsyncOperation);
                }
                else
                {
                    qop.OnComplete += asyncOp =>
                    {
                        if (asyncOp == null || asyncOp.isDone)
                            OnDone(asyncOp);
                        else
                            asyncOp.completed += op => OnDone(op as UnityWebRequestAsyncOperation);
                    };
                }
                return;
            }

            string localPath = path;
            if (localPath.StartsWith("file://", StringComparison.OrdinalIgnoreCase))
                localPath = new Uri(localPath).LocalPath;

            if (!File.Exists(localPath))
            {
                provideHandle.Complete<object>(null, ignoreFailures, ignoreFailures ? null : new ProviderException($"File not found: {localPath}", provideHandle.Location));
                return;
            }

            try
            {
                string text = File.ReadAllText(localPath);
                CompleteWithText(provideHandle, text, ignoreFailures);
            }
            catch (Exception ex)
            {
                provideHandle.Complete<object>(null, ignoreFailures, ignoreFailures ? null : ex);
            }
        }

        private void CompleteWithText(ProvideHandle provideHandle, string text, bool ignoreFailures)
        {
            try
            {
                object converted = Convert(provideHandle.Type, text);
                provideHandle.Complete(converted, converted != null || ignoreFailures, (converted != null || ignoreFailures) ? null : new ProviderException("TextDataProvider Convert returned null.", provideHandle.Location));
            }
            catch (Exception ex)
            {
                provideHandle.Complete<object>(null, ignoreFailures, ignoreFailures ? null : ex);
            }
        }
    }

    [DisplayName("JSON Asset Provider")]
    public class JsonAssetProvider : TextDataProvider
    {
        public override object Convert(Type type, string text)
        {
            return JsonUtility.FromJson(text, type);
        }
    }

    [DisplayName("Binary Data Provider")]
    public class BinaryDataProvider : ResourceProviderBase
    {
        public bool IgnoreFailures { get; set; }

        public virtual object Convert(Type type, byte[] data)
        {
            return data;
        }

        public override void Provide(ProvideHandle provideHandle)
        {
            string path = provideHandle.ResourceManager.TransformInternalId(provideHandle.Location);
            bool ignoreFailures = IgnoreFailures;
            int timeout = 0;
            if (provideHandle.Location.Data is ProviderLoadRequestOptions opts)
            {
                ignoreFailures = opts.IgnoreFailures;
                timeout = opts.WebRequestTimeout;
            }

            if (string.IsNullOrEmpty(path))
            {
                provideHandle.Complete<object>(null, ignoreFailures, ignoreFailures ? null : new ProviderException("BinaryDataProvider path is empty.", provideHandle.Location));
                return;
            }

            if (ResourceManagerConfig.IsPathRemote(path))
            {
                var req = UnityWebRequest.Get(path);
                if (timeout > 0)
                    req.timeout = timeout;
                provideHandle.ResourceManager.WebRequestOverride?.Invoke(req);
                var qop = WebRequestQueue.QueueRequest(req);
                void OnDone(UnityWebRequestAsyncOperation asyncOp)
                {
                    var uwr = asyncOp?.webRequest ?? req;
                    if (UnityWebRequestUtilities.RequestHasErrors(uwr, out var err))
                    {
                        uwr.Dispose();
                        provideHandle.Complete<object>(null, ignoreFailures, ignoreFailures ? null : new RemoteProviderException($"BinaryDataProvider failed for {path}", provideHandle.Location, err));
                        return;
                    }
                    byte[] data = uwr.downloadHandler != null ? uwr.downloadHandler.data : Array.Empty<byte>();
                    uwr.Dispose();
                    CompleteWithBytes(provideHandle, data, ignoreFailures);
                }

                if (qop.IsDone)
                {
                    if (qop.Result != null && qop.Result.isDone)
                        OnDone(qop.Result);
                    else if (qop.Result != null)
                        qop.Result.completed += op => OnDone(op as UnityWebRequestAsyncOperation);
                }
                else
                {
                    qop.OnComplete += asyncOp =>
                    {
                        if (asyncOp == null || asyncOp.isDone)
                            OnDone(asyncOp);
                        else
                            asyncOp.completed += op => OnDone(op as UnityWebRequestAsyncOperation);
                    };
                }
                return;
            }

            string localPath = path;
            if (localPath.StartsWith("file://", StringComparison.OrdinalIgnoreCase))
                localPath = new Uri(localPath).LocalPath;

            if (!File.Exists(localPath))
            {
                provideHandle.Complete<object>(null, ignoreFailures, ignoreFailures ? null : new ProviderException($"File not found: {localPath}", provideHandle.Location));
                return;
            }

            try
            {
                byte[] data = File.ReadAllBytes(localPath);
                CompleteWithBytes(provideHandle, data, ignoreFailures);
            }
            catch (Exception ex)
            {
                provideHandle.Complete<object>(null, ignoreFailures, ignoreFailures ? null : ex);
            }
        }

        private void CompleteWithBytes(ProvideHandle provideHandle, byte[] data, bool ignoreFailures)
        {
            try
            {
                object converted = Convert(provideHandle.Type, data);
                provideHandle.Complete(converted, converted != null || ignoreFailures, (converted != null || ignoreFailures) ? null : new ProviderException("BinaryDataProvider Convert returned null.", provideHandle.Location));
            }
            catch (Exception ex)
            {
                provideHandle.Complete<object>(null, ignoreFailures, ignoreFailures ? null : ex);
            }
        }
    }

    [DisplayName("Cached File Provider")]
    public class CachedFileProvider : ResourceProviderBase
    {
        public override void Provide(ProvideHandle provideHandle)
        {
            string path = provideHandle.ResourceManager.TransformInternalId(provideHandle.Location);
            if (!string.IsNullOrEmpty(path) && File.Exists(path))
            {
                provideHandle.Complete(File.ReadAllBytes(path), true, null);
                return;
            }
            provideHandle.Complete<object>(null, false, new ProviderException($"Cached file not found: {path}", provideHandle.Location));
        }
    }

    [Serializable]
    internal class BinaryCatalogInitializationData
    {
        [SerializeField]
        private int m_BinaryStorageBufferCacheSize = BinaryCatalogInitialization.kDefaultBinaryStorageBufferCacheSize;

        [SerializeField]
        private int m_CatalogLocationCacheSize = BinaryCatalogInitialization.kCatalogLocationCacheSize;

        public int BinaryStorageBufferCacheSize { get => m_BinaryStorageBufferCacheSize; set => m_BinaryStorageBufferCacheSize = value; }
        public int CatalogLocationCacheSize { get => m_CatalogLocationCacheSize; set => m_CatalogLocationCacheSize = value; }
    }

    [Serializable]
    public class BinaryCatalogInitialization : IInitializableObject
    {
        public const int kDefaultBinaryStorageBufferCacheSize = 128;
        public const int kCatalogLocationCacheSize = 32;

        private static int s_BinaryStorageBufferCacheSize = kDefaultBinaryStorageBufferCacheSize;
        private static int s_CatalogLocationCacheSize = kCatalogLocationCacheSize;

        public static int BinaryStorageBufferCacheSize => s_BinaryStorageBufferCacheSize;
        public static int CatalogLocationCacheSize => s_CatalogLocationCacheSize;

        public static void ResetToDefaults()
        {
            s_BinaryStorageBufferCacheSize = kDefaultBinaryStorageBufferCacheSize;
            s_CatalogLocationCacheSize = kCatalogLocationCacheSize;
        }

        public bool Initialize(string id, string dataStr)
        {
            if (!string.IsNullOrEmpty(dataStr))
            {
                var data = JsonUtility.FromJson<BinaryCatalogInitializationData>(dataStr);
                if (data != null)
                {
                    s_BinaryStorageBufferCacheSize = data.BinaryStorageBufferCacheSize;
                    s_CatalogLocationCacheSize = data.CatalogLocationCacheSize;
                }
            }
            return true;
        }

        public AsyncOperationHandle<bool> InitializeAsync(ResourceManager resourceManager, string id, string dataStr)
        {
            return resourceManager.CreateCompletedOperation(Initialize(id, dataStr), string.Empty);
        }
    }

    [DisplayName("Assets from AssetDatabase Provider")]
    public class AssetDatabaseProvider : ResourceProviderBase
    {
        private float m_LoadDelay;

        public AssetDatabaseProvider()
        {
            m_LoadDelay = 0f;
        }

        public AssetDatabaseProvider(float delay = 0.25f)
        {
            m_LoadDelay = delay;
        }

        public float GetLoadDelay() => m_LoadDelay;
        public void SetLoadDelay(float loadDelay) => m_LoadDelay = loadDelay;

        public override bool CanProvide(Type t, IResourceLocation location)
        {
            return true;
        }

        public override void Provide(ProvideHandle provideHandle)
        {
#if UNITY_EDITOR
            string path = provideHandle.ResourceManager.TransformInternalId(provideHandle.Location);
            Type requestedType = provideHandle.Type;
            object result = null;
            try
            {
                if (ResourceManagerConfig.ExtractKeyAndSubKey(path, out var mainPath, out var subKey))
                {
                    var all = UnityEditor.AssetDatabase.LoadAllAssetsAtPath(mainPath);
                    if (all != null)
                    {
                        for (int i = 0; i < all.Length; i++)
                        {
                            if (all[i] != null && string.Equals(all[i].name, subKey, StringComparison.Ordinal) && requestedType.IsAssignableFrom(all[i].GetType()))
                            {
                                result = all[i];
                                break;
                            }
                        }
                    }
                    if (result == null && requestedType == typeof(Sprite))
                    {
                        var atlas = UnityEditor.AssetDatabase.LoadAssetAtPath<SpriteAtlas>(mainPath);
                        if (atlas != null)
                            result = atlas.GetSprite(subKey);
                    }
                }
                else if (requestedType.IsArray)
                {
                    var all = UnityEditor.AssetDatabase.LoadAllAssetsAtPath(path);
                    result = ResourceManagerConfig.CreateArrayResult(requestedType, all);
                }
                else if (requestedType.IsGenericType
                    && (requestedType.GetGenericTypeDefinition() == typeof(IList<>) || typeof(System.Collections.IList).IsAssignableFrom(requestedType)))
                {
                    var all = UnityEditor.AssetDatabase.LoadAllAssetsAtPath(path);
                    result = ResourceManagerConfig.CreateListResult(requestedType, all);
                }
                else if (requestedType == typeof(object) || !typeof(UnityEngine.Object).IsAssignableFrom(requestedType))
                {
                    var mainAsset = UnityEditor.AssetDatabase.LoadMainAssetAtPath(path);
                    if (mainAsset != null && requestedType.IsAssignableFrom(mainAsset.GetType()))
                        result = mainAsset;
                }
                else
                {
                    result = UnityEditor.AssetDatabase.LoadAssetAtPath(path, requestedType);
                    if (result == null)
                    {
                        var all = UnityEditor.AssetDatabase.LoadAllAssetsAtPath(path);
                        if (all != null)
                        {
                            for (int i = 0; i < all.Length; i++)
                            {
                                if (all[i] != null && requestedType.IsAssignableFrom(all[i].GetType()))
                                {
                                    result = all[i];
                                    break;
                                }
                            }
                        }
                    }
                }

                provideHandle.Complete(result, result != null, result != null ? null : new ProviderException($"AssetDatabaseProvider failed to load {path} as {requestedType}.", provideHandle.Location));
            }
            catch (Exception ex)
            {
                provideHandle.Complete<object>(null, false, ex);
            }
#else
            provideHandle.Complete<object>(null, false, new ProviderException("AssetDatabaseProvider is only available in the Unity Editor.", provideHandle.Location));
#endif
        }
    }

    [DisplayName("Sprites from Atlases Provider")]
    public class AtlasSpriteProvider : ResourceProviderBase
    {
        public override void Provide(ProvideHandle providerInterface)
        {
            var atlas = providerInterface.GetDependency<SpriteAtlas>(0);
            if (atlas == null)
            {
                providerInterface.Complete<Sprite>(null, false, new ProviderException($"SpriteAtlas dependency missing for {providerInterface.Location.InternalId}.", providerInterface.Location));
                return;
            }

            string id = providerInterface.ResourceManager.TransformInternalId(providerInterface.Location);
            string spriteName = ResourceManagerConfig.ExtractKeyAndSubKey(id, out _, out var subKey) ? subKey : id;
            var sprite = atlas.GetSprite(spriteName);
            providerInterface.Complete(sprite, sprite != null, sprite != null ? null : new ProviderException($"Sprite '{spriteName}' not found in SpriteAtlas.", providerInterface.Location));
        }

        public override void Release(IResourceLocation location, object obj)
        {
            if (obj is Sprite sprite)
            {
                if (Application.isPlaying)
                    UnityEngine.Object.Destroy(sprite);
                else
                    UnityEngine.Object.DestroyImmediate(sprite);
            }
        }
    }
}
