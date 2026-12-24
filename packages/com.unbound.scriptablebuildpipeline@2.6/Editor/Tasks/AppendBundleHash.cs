using System.Collections.Generic;
using System.IO;
using UnityEditor.Build.Pipeline.Injector;
using UnityEditor.Build.Pipeline.Interfaces;
using UnityEngine.Build.Pipeline;

namespace UnityEditor.Build.Pipeline.Tasks
{
    public class AppendBundleHash : IBuildTask
    {
        public int Version => 1;

        [InjectContext(ContextUsage.In)]
        private IBundleBuildParameters m_Parameters;

        [InjectContext(ContextUsage.InOut)]
        private IBundleBuildResults m_Results;

        public AppendBundleHash()
        {
        }

        public ReturnCode Run()
        {
            if (!m_Parameters.AppendHash)
                return ReturnCode.SuccessNotRun;

            var keys = new List<string>(m_Results.BundleInfos.Keys);
            for (int i = 0; i < keys.Count; i++)
            {
                string key = keys[i];
                BundleDetails details = m_Results.BundleInfos[key];
                string oldFile = details.FileName;
                if (string.IsNullOrEmpty(oldFile))
                    continue;

                string hashStr = details.Hash.ToString();
                string newFile = oldFile + "_" + hashStr;
                if (File.Exists(oldFile))
                {
                    if (File.Exists(newFile))
                        File.Delete(newFile);
                    File.Move(oldFile, newFile);
                }

                details.FileName = newFile;
                m_Results.BundleInfos[key] = details;
            }

            return ReturnCode.Success;
        }
    }
}
