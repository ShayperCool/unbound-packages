using System.Collections.Generic;
using UnityEditor.Build.Content;
using UnityEditor.Build.Pipeline.Injector;
using UnityEditor.Build.Pipeline.Interfaces;

namespace UnityEditor.Build.Pipeline.Tasks
{
    public class UpdateBundleObjectLayout : IBuildTask
    {
        public int Version => 1;

        [InjectContext(ContextUsage.In, true)]
        private IBundleExplictObjectLayout m_Layout;

        [InjectContext(ContextUsage.In)]
        private IDeterministicIdentifiers m_PackingMethod;

        [InjectContext(ContextUsage.InOut)]
        private IBundleWriteData m_WriteData;

        public UpdateBundleObjectLayout()
        {
        }

        public ReturnCode Run()
        {
            if (m_Layout == null || m_Layout.ExplicitObjectLocation == null || m_Layout.ExplicitObjectLocation.Count == 0)
                return ReturnCode.SuccessNotRun;

            var bundleToFile = new Dictionary<string, string>();
            foreach (var kvp in m_WriteData.FileToBundle)
                bundleToFile[kvp.Value] = kvp.Key;

            // Map each explicitly relocated object to its destination internal file in O(E)
            var objectToTargetFile = new Dictionary<ObjectIdentifier, string>(m_Layout.ExplicitObjectLocation.Count);
            var targetFileSets = new Dictionary<string, HashSet<ObjectIdentifier>>();

            foreach (var kvp in m_Layout.ExplicitObjectLocation)
            {
                ObjectIdentifier obj = kvp.Key;
                string targetBundle = kvp.Value;
                if (string.IsNullOrEmpty(targetBundle))
                    continue;

                if (!bundleToFile.TryGetValue(targetBundle, out string targetFile))
                {
                    targetFile = m_PackingMethod.GenerateInternalFileName(targetBundle);
                    bundleToFile[targetBundle] = targetFile;
                    m_WriteData.FileToBundle[targetFile] = targetBundle;
                    m_WriteData.FileToObjects[targetFile] = new List<ObjectIdentifier>();
                    m_WriteData.FileToUsageSet[targetFile] = new BuildUsageTagSet();
                }

                objectToTargetFile[obj] = targetFile;
                if (!targetFileSets.ContainsKey(targetFile))
                    targetFileSets[targetFile] = new HashSet<ObjectIdentifier>(m_WriteData.FileToObjects[targetFile]);
            }

            // Single-pass O(total objects) removal from non-target files
            foreach (var fileObjects in m_WriteData.FileToObjects)
            {
                string fileName = fileObjects.Key;
                List<ObjectIdentifier> list = fileObjects.Value;
                int writeIdx = 0;
                for (int i = 0; i < list.Count; i++)
                {
                    ObjectIdentifier obj = list[i];
                    if (objectToTargetFile.TryGetValue(obj, out string targetFile) && targetFile != fileName)
                        continue;
                    list[writeIdx++] = obj;
                }
                if (writeIdx < list.Count)
                    list.RemoveRange(writeIdx, list.Count - writeIdx);
            }

            // O(E) insertion into target files using HashSet lookup
            foreach (var kvp in objectToTargetFile)
            {
                ObjectIdentifier obj = kvp.Key;
                string targetFile = kvp.Value;
                var set = targetFileSets[targetFile];
                if (set.Add(obj))
                    m_WriteData.FileToObjects[targetFile].Add(obj);
            }

            return ReturnCode.Success;
        }
    }
}
