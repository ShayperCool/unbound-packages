using System.Collections.Generic;
using UnityEditor.Build.Content;
using UnityEditor.Build.Pipeline.Injector;
using UnityEditor.Build.Pipeline.Interfaces;
using UnityEditor.Build.Pipeline.Utilities;
using UnityEngine;

namespace UnityEditor.Build.Pipeline.Tasks
{
    public interface IClusterOutput : IContextObject
    {
        Dictionary<ObjectIdentifier, Hash128> ObjectToCluster { get; }
        Dictionary<ObjectIdentifier, long> ObjectToLocalID { get; }
    }

    public class ClusterOutput : IClusterOutput
    {
        public Dictionary<ObjectIdentifier, Hash128> ObjectToCluster { get; }
        public Dictionary<ObjectIdentifier, long> ObjectToLocalID { get; }

        public ClusterOutput()
        {
            ObjectToCluster = new Dictionary<ObjectIdentifier, Hash128>();
            ObjectToLocalID = new Dictionary<ObjectIdentifier, long>();
        }
    }

    public class ClusterBuildLayout : IBuildTask
    {
        private readonly bool m_UseContentIdsForClusterName;

        public int Version => 2;

        [InjectContext(ContextUsage.In)]
        private IBuildContent m_Content;

        [InjectContext(ContextUsage.In)]
        private IDependencyData m_DependencyData;

        [InjectContext(ContextUsage.InOut, true)]
        private IWriteData m_WriteData;

        [InjectContext(ContextUsage.InOut, true)]
        private IClusterOutput m_ClusterOutput;

        [InjectContext(ContextUsage.In, true)]
        private IDeterministicIdentifiers m_PackingMethod;

        public ClusterBuildLayout()
            : this(false)
        {
        }

        public ClusterBuildLayout(bool useContentIdsForClusterName)
        {
            m_UseContentIdsForClusterName = useContentIdsForClusterName;
        }

        public ReturnCode Run()
        {
            if (m_WriteData == null)
                m_WriteData = new BuildWriteData();
            if (m_ClusterOutput == null)
                m_ClusterOutput = new ClusterOutput();

            var packing = m_PackingMethod ?? new ContentFileIdentifiers();
            var fileObjectSets = new Dictionary<string, HashSet<ObjectIdentifier>>();

            foreach (var kvp in m_DependencyData.AssetInfo)
            {
                GUID asset = kvp.Key;
                var info = kvp.Value;
                if (info?.includedObjects == null)
                    continue;

                Hash128 clusterId = m_UseContentIdsForClusterName
                    ? HashingMethods.Calculate(info.includedObjects).ToHash128()
                    : HashingMethods.Calculate(asset).ToHash128();
                string fileName = packing.GenerateInternalFileName(clusterId.ToString());

                if (!m_WriteData.AssetToFiles.TryGetValue(asset, out var files))
                {
                    files = new List<string>();
                    m_WriteData.AssetToFiles[asset] = files;
                }
                if (!files.Contains(fileName))
                    files.Add(fileName);

                if (!m_WriteData.FileToObjects.TryGetValue(fileName, out var objects))
                {
                    objects = new List<ObjectIdentifier>();
                    m_WriteData.FileToObjects[fileName] = objects;
                }

                if (!fileObjectSets.TryGetValue(fileName, out var objectSet))
                {
                    objectSet = new HashSet<ObjectIdentifier>(objects);
                    fileObjectSets[fileName] = objectSet;
                }

                for (int i = 0; i < info.includedObjects.Count; i++)
                {
                    var obj = info.includedObjects[i];
                    if (objectSet.Add(obj))
                        objects.Add(obj);
                    m_ClusterOutput.ObjectToCluster[obj] = clusterId;
                    m_ClusterOutput.ObjectToLocalID[obj] = packing.SerializationIndexFromObjectIdentifier(obj);
                }
            }

            return ReturnCode.Success;
        }
    }
}
