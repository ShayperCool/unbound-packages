#pragma warning disable 0108, 0109, 0114, 0169, 0414, 0649, 0618
using System.Collections.Generic;
using System.IO;
using UnityEditor.Build.Pipeline;
using UnityEditor.Build.Pipeline.Injector;
using UnityEditor.Build.Pipeline.Interfaces;
using UnityEngine.Build.Pipeline;

namespace UnityEditor.AddressableAssets.Build.BuildPipelineTasks
{
    public partial class AddHashToBundleNameTask : IBuildTask
    {
        public int Version => 1;

        [InjectContext(ContextUsage.In, true)]
        private IBundleBuildParameters m_Parameters;

        [InjectContext(ContextUsage.InOut, true)]
        private IBundleBuildResults m_Results;

        public AddHashToBundleNameTask()
        {
        }

        public ReturnCode Run()
        {
            if (m_Results?.BundleInfos == null || m_Results.BundleInfos.Count == 0)
                return ReturnCode.SuccessNotRun;

            if (m_Parameters == null || !m_Parameters.AppendHash)
                return ReturnCode.SuccessNotRun;

            var keys = new List<string>(m_Results.BundleInfos.Keys);
            for (int i = 0; i < keys.Count; i++)
            {
                string key = keys[i];
                BundleDetails details = m_Results.BundleInfos[key];
                if (string.IsNullOrEmpty(details.FileName))
                    continue;
                string hashStr = details.Hash.ToString();
                if (string.IsNullOrEmpty(hashStr) || details.FileName.Contains(hashStr))
                    continue;

                string dir = Path.GetDirectoryName(details.FileName) ?? string.Empty;
                string ext = Path.GetExtension(details.FileName);
                string stem = Path.GetFileNameWithoutExtension(details.FileName);
                string newFile = Path.Combine(dir, stem + "_" + hashStr + ext);
                if (File.Exists(details.FileName))
                {
                    if (File.Exists(newFile))
                        File.Delete(newFile);
                    File.Move(details.FileName, newFile);
                }
                details.FileName = newFile;
                m_Results.BundleInfos[key] = details;
            }

            return ReturnCode.Success;
        }
    }
}
