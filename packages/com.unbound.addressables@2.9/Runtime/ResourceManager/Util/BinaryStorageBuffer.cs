using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace UnityEngine.ResourceManagement.Util
{
    public class BinaryStorageBuffer
    {
        public interface ISerializationAdapter
        {
            IEnumerable<ISerializationAdapter> Dependencies { get; }
            uint Serialize(Writer writer, object val);
            object Deserialize(Reader reader, Type t, uint offset, out uint size);
        }

        public interface ISerializationAdapter<T> : ISerializationAdapter
        {
        }

        public class Writer
        {
            private readonly MemoryStream m_Stream;
            private readonly BinaryWriter m_Writer;
            private readonly Dictionary<Type, ISerializationAdapter> m_Adapters = new Dictionary<Type, ISerializationAdapter>();

            public Writer(int capacity = 1024, params ISerializationAdapter[] adapters)
            {
                m_Stream = new MemoryStream(capacity);
                m_Writer = new BinaryWriter(m_Stream, Encoding.UTF8, true);
                if (adapters != null)
                {
                    for (int i = 0; i < adapters.Length; i++)
                        RegisterAdapter(adapters[i]);
                }
            }

            private void RegisterAdapter(ISerializationAdapter adapter)
            {
                if (adapter == null)
                    return;
                var ifaces = adapter.GetType().GetInterfaces();
                for (int i = 0; i < ifaces.Length; i++)
                {
                    if (ifaces[i].IsGenericType && ifaces[i].GetGenericTypeDefinition() == typeof(ISerializationAdapter<>))
                    {
                        m_Adapters[ifaces[i].GetGenericArguments()[0]] = adapter;
                    }
                }
                if (adapter.Dependencies != null)
                {
                    foreach (var dep in adapter.Dependencies)
                        RegisterAdapter(dep);
                }
            }

            public uint Write(string str, char sep = '\0', bool cache = true)
            {
                uint offset = (uint)m_Stream.Position;
                if (str == null)
                {
                    m_Writer.Write(-1);
                    return offset;
                }
                byte[] utf8 = Encoding.UTF8.GetBytes(str);
                m_Writer.Write(utf8.Length);
                m_Writer.Write(utf8);
                return offset;
            }

            public uint Write(byte[] bytes)
            {
                uint offset = (uint)m_Stream.Position;
                if (bytes == null)
                {
                    m_Writer.Write(-1);
                    return offset;
                }
                m_Writer.Write(bytes.Length);
                m_Writer.Write(bytes);
                return offset;
            }

            public uint WriteInt(int val)
            {
                uint offset = (uint)m_Stream.Position;
                m_Writer.Write(val);
                return offset;
            }

            public uint WriteBool(bool val)
            {
                uint offset = (uint)m_Stream.Position;
                m_Writer.Write(val);
                return offset;
            }

            public uint WriteObject(object obj, bool encodeType = false)
            {
                if (obj == null)
                    return uint.MaxValue;
                var t = obj.GetType();
                if (m_Adapters.TryGetValue(t, out var adapter))
                    return adapter.Serialize(this, obj);
                if (obj is string s)
                    return Write(s);
                return Write(JsonUtility.ToJson(obj));
            }

            public byte[] SerializeToByteArray()
            {
                m_Writer.Flush();
                return m_Stream.ToArray();
            }
        }

        public class Reader
        {
            private readonly byte[] m_Buffer;
            private readonly Dictionary<Type, ISerializationAdapter> m_Adapters = new Dictionary<Type, ISerializationAdapter>();

            public Reader(byte[] data, int maxCacheSize = 128, params ISerializationAdapter[] adapters)
            {
                m_Buffer = data ?? Array.Empty<byte>();
                if (adapters != null)
                {
                    for (int i = 0; i < adapters.Length; i++)
                        RegisterAdapter(adapters[i]);
                }
            }

            private void RegisterAdapter(ISerializationAdapter adapter)
            {
                if (adapter == null)
                    return;
                var ifaces = adapter.GetType().GetInterfaces();
                for (int i = 0; i < ifaces.Length; i++)
                {
                    if (ifaces[i].IsGenericType && ifaces[i].GetGenericTypeDefinition() == typeof(ISerializationAdapter<>))
                    {
                        m_Adapters[ifaces[i].GetGenericArguments()[0]] = adapter;
                    }
                }
                if (adapter.Dependencies != null)
                {
                    foreach (var dep in adapter.Dependencies)
                        RegisterAdapter(dep);
                }
            }

            public string ReadString(uint offset, out uint size)
            {
                if (offset == uint.MaxValue || offset + 4 > m_Buffer.Length)
                {
                    size = 0;
                    return null;
                }
                int len = BitConverter.ToInt32(m_Buffer, (int)offset);
                if (len < 0)
                {
                    size = 4;
                    return null;
                }
                size = (uint)(4 + len);
                return Encoding.UTF8.GetString(m_Buffer, (int)offset + 4, len);
            }

            public int ReadInt(uint offset, out uint size)
            {
                size = 4;
                if (offset + 4 > m_Buffer.Length)
                    return 0;
                return BitConverter.ToInt32(m_Buffer, (int)offset);
            }

            public bool ReadBool(uint offset, out uint size)
            {
                size = 1;
                if (offset + 1 > m_Buffer.Length)
                    return false;
                return m_Buffer[offset] != 0;
            }

            public object ReadObject(Type t, uint offset, out uint size)
            {
                if (offset == uint.MaxValue)
                {
                    size = 0;
                    return null;
                }
                if (t != null && m_Adapters.TryGetValue(t, out var adapter))
                    return adapter.Deserialize(this, t, offset, out size);
                var str = ReadString(offset, out size);
                if (t == typeof(string) || t == null)
                    return str;
                return string.IsNullOrEmpty(str) ? null : JsonUtility.FromJson(str, t);
            }
        }
    }

    public interface IOperationCacheKey : IEquatable<IOperationCacheKey>
    {
    }

    internal sealed class LocationCacheKey : IOperationCacheKey
    {
        private readonly ResourceLocations.IResourceLocation m_Location;
        private readonly Type m_DesiredType;

        public LocationCacheKey(ResourceLocations.IResourceLocation location, Type desiredType)
        {
            m_Location = location;
            m_DesiredType = desiredType;
        }

        public override int GetHashCode()
        {
            int h = m_Location != null ? m_Location.Hash(m_DesiredType) : 0;
            if (m_Location is ResourceProviders.DownloadOnlyLocation)
                h ^= 0x5A5A5A5A;
            return h;
        }

        public override bool Equals(object obj) => Equals(obj as LocationCacheKey);

        public bool Equals(IOperationCacheKey other) => Equals(other as LocationCacheKey);

        private bool Equals(LocationCacheKey other)
        {
            if (ReferenceEquals(this, other))
                return true;
            if (other == null)
                return false;
            return m_DesiredType == other.m_DesiredType
                && m_Location != null
                && other.m_Location != null
                && (m_Location is ResourceProviders.DownloadOnlyLocation) == (other.m_Location is ResourceProviders.DownloadOnlyLocation)
                && string.Equals(m_Location.InternalId, other.m_Location.InternalId, StringComparison.Ordinal)
                && string.Equals(m_Location.ProviderId, other.m_Location.ProviderId, StringComparison.Ordinal)
                && m_Location.DependencyHashCode == other.m_Location.DependencyHashCode;
        }
    }

    internal sealed class DependenciesCacheKey : IOperationCacheKey
    {
        private readonly IList<ResourceLocations.IResourceLocation> m_Dependencies;
        private readonly int m_DependenciesHash;

        public DependenciesCacheKey(IList<ResourceLocations.IResourceLocation> dependencies, int dependenciesHash)
        {
            m_Dependencies = dependencies;
            m_DependenciesHash = dependenciesHash;
        }

        public override int GetHashCode() => m_DependenciesHash;

        public override bool Equals(object obj) => Equals(obj as DependenciesCacheKey);

        public bool Equals(IOperationCacheKey other) => Equals(other as DependenciesCacheKey);

        private bool Equals(DependenciesCacheKey other)
        {
            if (ReferenceEquals(this, other))
                return true;
            if (other == null || m_DependenciesHash != other.m_DependenciesHash)
                return false;
            if (m_Dependencies == null && other.m_Dependencies == null)
                return true;
            if (m_Dependencies == null || other.m_Dependencies == null)
                return false;
            if (m_Dependencies.Count != other.m_Dependencies.Count)
                return false;
            for (int i = 0; i < m_Dependencies.Count; i++)
            {
                var a = m_Dependencies[i];
                var b = other.m_Dependencies[i];
                if (!ReferenceEquals(a, b))
                {
                    if (a == null || b == null)
                        return false;
                    if (!string.Equals(a.InternalId, b.InternalId, StringComparison.Ordinal)
                        || !string.Equals(a.ProviderId, b.ProviderId, StringComparison.Ordinal)
                        || a.ResourceType != b.ResourceType)
                        return false;
                }
            }
            return true;
        }
    }
}

namespace UnityEngine.ResourceManagement.Profiling
{
    public interface IProfilerEmitter
    {
        bool IsEnabled { get; }
        void EmitFrameMetaData(Guid id, int tag, Array data);
        void InitialiseCallbacks(Action<float> d);
    }

    public class EngineEmitter : IProfilerEmitter
    {
        public bool IsEnabled => false;

        public void EmitFrameMetaData(Guid id, int tag, Array data)
        {
        }

        public void InitialiseCallbacks(Action<float> d)
        {
        }
    }
}
