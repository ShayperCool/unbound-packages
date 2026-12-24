using System;
using System.Collections.Generic;

namespace UnityEngine.ResourceManagement.ResourceLocations
{
    public interface ILocationSizeData
    {
        long ComputeSize(IResourceLocation location, ResourceManager resourceManager);
    }

    public interface IResourceLocation
    {
        string InternalId { get; }
        string ProviderId { get; }
        IList<IResourceLocation> Dependencies { get; }
        int DependencyHashCode { get; }
        bool HasDependencies { get; }
        object Data { get; }
        string PrimaryKey { get; }
        Type ResourceType { get; }
        int Hash(Type resultType);
    }

    public class ResourceLocationBase : IResourceLocation
    {
        private readonly string m_Name;
        private readonly string m_Id;
        private readonly string m_ProviderId;
        private object m_Data;
        private int m_HashCode;
        private int m_DependencyHashCode;
        private string m_PrimaryKey;
        private readonly Type m_Type;
        private readonly List<IResourceLocation> m_Dependencies;

        public string InternalId => m_Id;
        public string ProviderId => m_ProviderId;
        public IList<IResourceLocation> Dependencies => m_Dependencies;
        public bool HasDependencies => m_Dependencies != null && m_Dependencies.Count > 0;
        public object Data
        {
            get => m_Data;
            set => m_Data = value;
        }
        public string PrimaryKey
        {
            get => m_PrimaryKey;
            set => m_PrimaryKey = value;
        }
        public int DependencyHashCode => m_DependencyHashCode;
        public Type ResourceType => m_Type;

        public ResourceLocationBase(string name, string id, string providerId, Type t, params IResourceLocation[] dependencies)
        {
            m_Type = t;
            m_Name = name;
            m_Id = id;
            m_ProviderId = providerId;
            m_PrimaryKey = name;
            m_Dependencies = new List<IResourceLocation>(dependencies != null ? dependencies.Length : 0);
            if (dependencies != null)
            {
                for (int i = 0; i < dependencies.Length; i++)
                {
                    if (dependencies[i] != null)
                        m_Dependencies.Add(dependencies[i]);
                }
            }
            m_HashCode = ((m_Id != null ? m_Id.GetHashCode() : 0) * 31) + (m_ProviderId != null ? m_ProviderId.GetHashCode() : 0);
            ComputeDependencyHash();
        }

        public void ComputeDependencyHash()
        {
            m_DependencyHashCode = 0;
            if (m_Dependencies == null)
                return;
            for (int i = 0; i < m_Dependencies.Count; i++)
            {
                var dep = m_Dependencies[i];
                if (dep != null)
                    m_DependencyHashCode = (m_DependencyHashCode * 31) + dep.Hash(dep.ResourceType);
            }
        }

        public int Hash(Type t)
        {
            return (m_HashCode * 31) + (t != null ? t.GetHashCode() : 0);
        }

        public override string ToString()
        {
            return m_Id ?? string.Empty;
        }
    }

    public class ResourceLocationComparer : IEqualityComparer<IResourceLocation>
    {
        public bool Equals(IResourceLocation x, IResourceLocation y)
        {
            if (ReferenceEquals(x, y))
                return true;
            if (x == null || y == null)
                return false;
            return string.Equals(x.InternalId, y.InternalId, StringComparison.Ordinal)
                && string.Equals(x.ProviderId, y.ProviderId, StringComparison.Ordinal)
                && x.ResourceType == y.ResourceType;
        }

        public int GetHashCode(IResourceLocation obj)
        {
            if (obj == null)
                return 0;
            return obj.Hash(obj.ResourceType);
        }
    }

    internal class LocationWrapper : IResourceLocation
    {
        private readonly IResourceLocation m_InternalLocation;

        public LocationWrapper(IResourceLocation location)
        {
            m_InternalLocation = location ?? throw new ArgumentNullException(nameof(location));
        }

        public string InternalId => m_InternalLocation.InternalId;
        public string ProviderId => m_InternalLocation.ProviderId;
        public IList<IResourceLocation> Dependencies => m_InternalLocation.Dependencies;
        public int DependencyHashCode => m_InternalLocation.DependencyHashCode;
        public bool HasDependencies => m_InternalLocation.HasDependencies;
        public object Data => m_InternalLocation.Data;
        public string PrimaryKey => m_InternalLocation.PrimaryKey;
        public Type ResourceType => m_InternalLocation.ResourceType;

        public int Hash(Type resultType)
        {
            return m_InternalLocation.Hash(resultType);
        }

        public override string ToString()
        {
            return m_InternalLocation.ToString();
        }
    }
}

namespace UnityEngine.ResourceManagement.ResourceProviders
{
    internal class DownloadOnlyLocation : ResourceLocations.LocationWrapper
    {
        public DownloadOnlyLocation(ResourceLocations.IResourceLocation location) : base(location) { }
    }
}
