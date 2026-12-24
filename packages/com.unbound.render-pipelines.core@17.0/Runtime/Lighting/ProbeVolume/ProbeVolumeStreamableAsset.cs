// Clean-room ProbeVolumeStreamableAsset supporting CPU TextAsset & disk streaming reads.
using System;
using System.Collections.Generic;
using System.IO;
using Unity.Collections;
using UnityEngine;

namespace UnityEngine.Rendering
{
    [global::System.Serializable]
    internal partial class ProbeVolumeStreamableAsset
    {
        [global::UnityEngine.Serialization.FormerlySerializedAs("assetGUID")]
        [global::UnityEngine.SerializeField]
        private string m_AssetGUID;
        [global::UnityEngine.Serialization.FormerlySerializedAs("streamableAssetPath")]
        [global::UnityEngine.SerializeField]
        private string m_StreamableAssetPath;
        [global::UnityEngine.Serialization.FormerlySerializedAs("elementSize")]
        [global::UnityEngine.SerializeField]
        private int m_ElementSize;
        [global::UnityEngine.Serialization.FormerlySerializedAs("streamableCellDescs")]
        [global::UnityEngine.SerializeField]
        private SerializedDictionary<int, StreamableCellDesc> m_StreamableCellDescs;
        [global::UnityEngine.SerializeField]
        private TextAsset m_Asset;

        [NonSerialized]
        private NativeArray<byte> m_DiskBuffer;
        [NonSerialized]
        private bool m_OwnsDiskBuffer;

        [global::System.Serializable]
        internal partial class StreamableCellDesc
        {
            public int offset;
            public int elementCount;
        }

        internal string assetGUID => m_AssetGUID;
        internal int elementSize => m_ElementSize;
        internal TextAsset asset => m_Asset;
        internal SerializedDictionary<int, StreamableCellDesc> streamableCellDescs => m_StreamableCellDescs;

        internal bool IsValid()
        {
            if (m_StreamableCellDescs == null || m_StreamableCellDescs.Count == 0)
                return false;
            if (m_Asset != null || m_OwnsDiskBuffer)
                return true;
            return !string.IsNullOrEmpty(m_StreamableAssetPath);
        }

        internal bool TryGetCellDesc(int cellIndex, out StreamableCellDesc desc)
        {
            if (m_StreamableCellDescs != null && m_StreamableCellDescs.TryGetValue(cellIndex, out desc) && desc != null)
                return true;
            desc = null;
            return false;
        }

        internal NativeArray<byte> GetNativeBytes()
        {
            if (m_OwnsDiskBuffer && m_DiskBuffer.IsCreated)
                return m_DiskBuffer;

            if (m_Asset != null)
                return m_Asset.GetData<byte>();

            if (!string.IsNullOrEmpty(m_StreamableAssetPath))
            {
                string normalized = m_StreamableAssetPath.Replace('\\', '/');
                string fullPath = Path.Combine(Application.streamingAssetsPath ?? string.Empty, normalized);
                if (File.Exists(fullPath))
                {
                    byte[] raw = File.ReadAllBytes(fullPath);
                    m_DiskBuffer = new NativeArray<byte>(raw, Allocator.Persistent);
                    m_OwnsDiskBuffer = true;
                    return m_DiskBuffer;
                }
            }

            return default;
        }

        internal void SetRuntimeData(byte[] rawBytes, int elemSize, Dictionary<int, StreamableCellDesc> descs)
        {
            ReleaseDiskBuffer();
            m_ElementSize = elemSize;
            m_StreamableCellDescs = new SerializedDictionary<int, StreamableCellDesc>();
            if (descs != null)
            {
                foreach (var kv in descs)
                    m_StreamableCellDescs[kv.Key] = kv.Value;
            }
            if (rawBytes != null && rawBytes.Length > 0)
            {
                m_DiskBuffer = new NativeArray<byte>(rawBytes, Allocator.Persistent);
                m_OwnsDiskBuffer = true;
            }
        }

        internal void ReleaseDiskBuffer()
        {
            if (m_OwnsDiskBuffer && m_DiskBuffer.IsCreated)
                m_DiskBuffer.Dispose();
            m_DiskBuffer = default;
            m_OwnsDiskBuffer = false;
        }
    }
}
