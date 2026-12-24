using System.Collections.Generic;
using UnityEditor.Build.Content;
using UnityEditor.Build.Pipeline.Injector;
using UnityEditor.Build.Pipeline.Interfaces;

namespace UnityEditor.Build.Pipeline.Tasks
{
    public class GenerateBundleMaps : IBuildTask
    {
        public int Version => 1;

        [InjectContext(ContextUsage.In)]
        private IDependencyData m_DependencyData;

        [InjectContext(ContextUsage.InOut)]
        private IBundleWriteData m_WriteData;

        public GenerateBundleMaps()
        {
        }

        public ReturnCode Run()
        {
            if (m_WriteData.WriteOperations == null || m_WriteData.WriteOperations.Count == 0)
                return ReturnCode.SuccessNotRun;

            var globalMap = new BuildReferenceMap();
            var globalCanonicalEntries = new Dictionary<ObjectIdentifier, (string internalName, long index)>();
            var perOpCanonicalEntries = new Dictionary<string, Dictionary<ObjectIdentifier, (string internalName, long index)>>();

            for (int i = 0; i < m_WriteData.WriteOperations.Count; i++)
            {
                var cmd = m_WriteData.WriteOperations[i]?.Command;
                if (cmd?.serializeObjects == null)
                    continue;

                string fileKey = !string.IsNullOrEmpty(cmd.fileName) ? cmd.fileName : cmd.internalName;
                string internalName = !string.IsNullOrEmpty(cmd.internalName) ? cmd.internalName : cmd.fileName;
                var localMap = new Dictionary<ObjectIdentifier, (string internalName, long index)>();
                perOpCanonicalEntries[fileKey] = localMap;

                for (int j = 0; j < cmd.serializeObjects.Count; j++)
                {
                    var s = cmd.serializeObjects[j];
                    if (s != null)
                    {
                        globalMap.AddMapping(internalName, s.serializationIndex, s.serializationObject);
                        localMap[s.serializationObject] = (internalName, s.serializationIndex);
                        if (!globalCanonicalEntries.ContainsKey(s.serializationObject))
                            globalCanonicalEntries[s.serializationObject] = (internalName, s.serializationIndex);
                    }
                }
            }

            // Map aliased MonoScript ObjectIdentifiers (e.g. canonical package compat GUIDs) to their
            // canonicalized serialized entry so referencing prefabs/scenes resolve cleanly in bundles.
            if (m_WriteData.FileToObjects != null)
            {
                for (int i = 0; i < m_WriteData.WriteOperations.Count; i++)
                {
                    var cmd = m_WriteData.WriteOperations[i]?.Command;
                    if (cmd == null)
                        continue;

                    string fileKey = !string.IsNullOrEmpty(cmd.fileName) ? cmd.fileName : cmd.internalName;
                    if (!m_WriteData.FileToObjects.TryGetValue(fileKey, out var fileObjects) || fileObjects == null)
                        continue;

                    perOpCanonicalEntries.TryGetValue(fileKey, out var localMap);
                    for (int j = 0; j < fileObjects.Count; j++)
                    {
                        var obj = fileObjects[j];
                        if (!GenerateBundleCommands.TryResolveCanonicalMonoScript(obj, out var canonical))
                            continue;

                        if ((localMap != null && localMap.TryGetValue(canonical, out var entry)) ||
                            globalCanonicalEntries.TryGetValue(canonical, out entry))
                        {
                            globalMap.AddMapping(entry.internalName, entry.index, obj);
                        }
                    }
                }
            }

            for (int i = 0; i < m_WriteData.WriteOperations.Count; i++)
            {
                var op = m_WriteData.WriteOperations[i];
                if (op?.Command == null)
                    continue;

                string fileKey = !string.IsNullOrEmpty(op.Command.fileName) ? op.Command.fileName : op.Command.internalName;
                m_WriteData.FileToReferenceMap[fileKey] = globalMap;
                op.ReferenceMap = globalMap;
            }

            return ReturnCode.Success;
        }
    }
}
