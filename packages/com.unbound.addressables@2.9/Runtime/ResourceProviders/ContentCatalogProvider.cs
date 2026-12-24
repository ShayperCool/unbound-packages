using System;
using System.ComponentModel;
using System.IO;
using System.Text;
using UnityEngine;
using UnityEngine.AddressableAssets.ResourceLocators;
using UnityEngine.Networking;
using UnityEngine.ResourceManagement;
using UnityEngine.ResourceManagement.Exceptions;
using UnityEngine.ResourceManagement.ResourceLocations;
using UnityEngine.ResourceManagement.ResourceProviders;
using UnityEngine.ResourceManagement.Util;

namespace UnityEngine.AddressableAssets.ResourceProviders
{
    [DisplayName("Content Catalog Provider")]
    public class ContentCatalogProvider : ResourceProviderBase
    {
        public enum DependencyHashIndex
        {
            Remote = 0,
            Cache = 1,
            Local = 2,
            Count = 3
        }

        public bool DisableCatalogUpdateOnStart;
        public bool IsLocalCatalogInBundle;

        private readonly ResourceManager m_ResourceManager;

        public ContentCatalogProvider(ResourceManager resourceManagerInstance)
        {
            m_ResourceManager = resourceManagerInstance;
            m_BehaviourFlags = ProviderBehaviourFlags.CanProvideWithFailedDependencies;
        }

        public override void Provide(ProvideHandle providerInterface)
        {
            string path = providerInterface.ResourceManager.TransformInternalId(providerInterface.Location);
            if (string.IsNullOrEmpty(path))
            {
                providerInterface.Complete<ContentCatalogData>(null, false, new ProviderException("ContentCatalogProvider path is null or empty.", providerInterface.Location));
                return;
            }

            if (ResourceManagerConfig.IsPathRemote(path))
            {
                var req = UnityWebRequest.Get(path);
                providerInterface.ResourceManager.WebRequestOverride?.Invoke(req);
                var qop = WebRequestQueue.QueueRequest(req);
                void OnDone(UnityWebRequestAsyncOperation asyncOp)
                {
                    var uwr = asyncOp?.webRequest ?? req;
                    if (UnityWebRequestUtilities.RequestHasErrors(uwr, out var err))
                    {
                        uwr.Dispose();
                        providerInterface.Complete<ContentCatalogData>(null, false, new RemoteProviderException($"Unable to download catalog from {path}", providerInterface.Location, err));
                        return;
                    }
                    byte[] bytes = uwr.downloadHandler != null ? uwr.downloadHandler.data : Array.Empty<byte>();
                    uwr.Dispose();
                    CompleteFromBytes(providerInterface, bytes, path);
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
                providerInterface.Complete<ContentCatalogData>(null, false, new ProviderException($"Catalog file not found: {localPath}", providerInterface.Location));
                return;
            }

            try
            {
                byte[] bytes = File.ReadAllBytes(localPath);
                CompleteFromBytes(providerInterface, bytes, localPath);
            }
            catch (Exception ex)
            {
                providerInterface.Complete<ContentCatalogData>(null, false, ex);
            }
        }

        private static void CompleteFromBytes(ProvideHandle providerInterface, byte[] bytes, string sourcePath)
        {
            try
            {
                ContentCatalogData catalog;
                if (ContentCatalogData.IsBinaryCatalog(bytes))
                {
                    catalog = ContentCatalogData.DeserializeFromByteArray(bytes);
                }
                else
                {
                    string json = Encoding.UTF8.GetString(bytes);
                    catalog = ContentCatalogData.DeserializeFromJson(json);
                }

                if (catalog == null)
                {
                    providerInterface.Complete<ContentCatalogData>(null, false, new ProviderException($"Failed to parse content catalog: {sourcePath}", providerInterface.Location));
                    return;
                }

                providerInterface.Complete(catalog, true, null);
            }
            catch (Exception ex)
            {
                providerInterface.Complete<ContentCatalogData>(null, false, ex);
            }
        }

        public override void Release(IResourceLocation location, object obj)
        {
            base.Release(location, obj);
        }
    }
}
