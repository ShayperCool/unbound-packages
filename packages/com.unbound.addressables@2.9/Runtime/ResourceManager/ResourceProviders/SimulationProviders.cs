using System;
using System.Collections.Generic;
using System.ComponentModel;
using UnityEngine;
using UnityEngine.ResourceManagement.Exceptions;
using UnityEngine.ResourceManagement.ResourceLocations;
using UnityEngine.Serialization;

namespace UnityEngine.ResourceManagement.ResourceProviders.Simulation
{
    [Serializable]
    public class VirtualAssetBundleEntry
    {
        [FormerlySerializedAs("m_name")]
        [SerializeField]
        private string m_Name;

        [FormerlySerializedAs("m_size")]
        [SerializeField]
        private long m_Size;

        [SerializeField]
        private string m_AssetPath;

        public string Name => m_Name;
        public long Size => m_Size;
        public string AssetPath { get => m_AssetPath; set => m_AssetPath = value; }

        public VirtualAssetBundleEntry() { }

        public VirtualAssetBundleEntry(string name, long size)
        {
            m_Name = name;
            m_Size = size;
        }
    }

    [Serializable]
    public class VirtualAssetBundle : IAssetBundleResource, ISerializationCallbackReceiver
    {
        [FormerlySerializedAs("m_name")]
        [SerializeField]
        private string m_Name;

        [FormerlySerializedAs("m_isLocal")]
        [SerializeField]
        private bool m_IsLocal;

        [FormerlySerializedAs("m_dataSize")]
        [SerializeField]
        private long m_DataSize;

        [FormerlySerializedAs("m_headerSize")]
        [SerializeField]
        private long m_HeaderSize;

        [FormerlySerializedAs("m_latency")]
        [SerializeField]
        private float m_Latency;

        [SerializeField]
        private uint m_Crc;

        [SerializeField]
        private string m_Hash;

        [FormerlySerializedAs("m_serializedAssets")]
        [SerializeField]
        private List<VirtualAssetBundleEntry> m_SerializedAssets = new List<VirtualAssetBundleEntry>();

        public string Name => m_Name;
        public List<VirtualAssetBundleEntry> Assets => m_SerializedAssets;
        public float PercentComplete => 1f;

        public VirtualAssetBundle() { }

        public VirtualAssetBundle(string name, bool local, uint crc, string hash)
        {
            m_Name = name;
            m_IsLocal = local;
            m_Crc = crc;
            m_Hash = hash;
        }

        public void SetSize(long dataSize, long headerSize)
        {
            m_DataSize = dataSize;
            m_HeaderSize = headerSize;
        }

        public AssetBundle GetAssetBundle() => null;

        public void OnBeforeSerialize() { }

        public void OnAfterDeserialize()
        {
            if (m_SerializedAssets == null)
                m_SerializedAssets = new List<VirtualAssetBundleEntry>();
        }
    }

    [Serializable]
    public class VirtualAssetBundleRuntimeData
    {
        [FormerlySerializedAs("m_simulatedAssetBundles")]
        [SerializeField]
        private List<VirtualAssetBundle> m_SimulatedAssetBundles = new List<VirtualAssetBundle>();

        [FormerlySerializedAs("m_remoteLoadSpeed")]
        [SerializeField]
        private long m_RemoteLoadSpeed = 1024 * 1024;

        [FormerlySerializedAs("m_localLoadSpeed")]
        [SerializeField]
        private long m_LocalLoadSpeed = 10 * 1024 * 1024;

        public List<VirtualAssetBundle> AssetBundles => m_SimulatedAssetBundles;
        public long LocalLoadSpeed => m_LocalLoadSpeed;
        public long RemoteLoadSpeed => m_RemoteLoadSpeed;

        public VirtualAssetBundleRuntimeData() { }

        public VirtualAssetBundleRuntimeData(long localSpeed, long remoteSpeed)
        {
            m_LocalLoadSpeed = localSpeed;
            m_RemoteLoadSpeed = remoteSpeed;
        }
    }

    [Serializable]
    public class VirtualAssetBundleRequestOptions : AssetBundleRequestOptions
    {
        public override long ComputeSize(IResourceLocation location, ResourceManager resourceManager)
        {
            return base.ComputeSize(location, resourceManager);
        }
    }

    [DisplayName("Virtual AssetBundle Provider")]
    public class VirtualAssetBundleProvider : ResourceProviderBase, IUpdateReceiver
    {
        private VirtualAssetBundleRuntimeData m_RuntimeData;

        public VirtualAssetBundleProvider(VirtualAssetBundleRuntimeData data)
        {
            m_RuntimeData = data;
        }

        public override bool Initialize(string id, string data)
        {
            if (!string.IsNullOrEmpty(data))
                m_RuntimeData = JsonUtility.FromJson<VirtualAssetBundleRuntimeData>(data);
            return base.Initialize(id, data);
        }

        public override Type GetDefaultType(IResourceLocation location) => typeof(IAssetBundleResource);

        public override void Provide(ProvideHandle provideHandle)
        {
            string id = provideHandle.Location.InternalId;
            if (m_RuntimeData != null && m_RuntimeData.AssetBundles != null)
            {
                for (int i = 0; i < m_RuntimeData.AssetBundles.Count; i++)
                {
                    if (string.Equals(m_RuntimeData.AssetBundles[i].Name, id, StringComparison.Ordinal))
                    {
                        provideHandle.Complete(m_RuntimeData.AssetBundles[i], true, null);
                        return;
                    }
                }
            }
            provideHandle.Complete(new VirtualAssetBundle(id, true, 0, string.Empty), true, null);
        }

        public override void Release(IResourceLocation location, object asset) { }

        void IUpdateReceiver.Update(float unscaledDeltaTime) { }
    }

    [DisplayName("Assets from Virtual Bundles")]
    public class VirtualBundledAssetProvider : ResourceProviderBase
    {
        public override void Provide(ProvideHandle provideHandle)
        {
#if UNITY_EDITOR
            string path = provideHandle.ResourceManager.TransformInternalId(provideHandle.Location);
            var asset = UnityEditor.AssetDatabase.LoadAssetAtPath(path, provideHandle.Type);
            provideHandle.Complete(asset, asset != null, asset != null ? null : new ProviderException($"VirtualBundledAssetProvider failed to load {path}", provideHandle.Location));
#else
            provideHandle.Complete<object>(null, false, new ProviderException("VirtualBundledAssetProvider is only supported in the Editor.", provideHandle.Location));
#endif
        }
    }
}
