using System.Collections.Generic;
using UnityEditor.Build.Content;
using UnityEditor.Build.Pipeline.Injector;
using UnityEditor.Build.Pipeline.Interfaces;

namespace UnityEditor.Build.Pipeline.Tasks
{
    public class GenerateSubAssetPathMaps : IBuildTask
    {
        public int Version => 1;

        [InjectContext(ContextUsage.In)]
        private IBundleBuildParameters m_Parameters;

        [InjectContext(ContextUsage.In)]
        private IBuildContent m_Content;

        [InjectContext(ContextUsage.InOut, true)]
        private IBuildExtendedAssetData m_ExtendedAssetData;

        public GenerateSubAssetPathMaps()
        {
        }

        public ReturnCode Run()
        {
            if (m_Parameters.DisableVisibleSubAssetRepresentations)
                return ReturnCode.SuccessNotRun;

            if (m_ExtendedAssetData == null)
                m_ExtendedAssetData = new BuildExtendedAssetData();

            if (m_Content.Assets == null || m_Content.Assets.Count == 0)
                return ReturnCode.SuccessNotRun;

            for (int i = 0; i < m_Content.Assets.Count; i++)
            {
                GUID asset = m_Content.Assets[i];
                var reps = ContentBuildInterface.GetPlayerAssetRepresentations(asset, m_Parameters.Target);
                if (reps != null && reps.Length > 1)
                {
                    m_ExtendedAssetData.ExtendedData[asset] = new ExtendedAssetData
                    {
                        Representations = new List<ObjectIdentifier>(reps)
                    };
                }
            }

            return ReturnCode.Success;
        }
    }
}
