using System.Collections.Generic;
using UnityEditor.Build.Content;
using UnityEditor.Build.Pipeline.Injector;
using UnityEditor.Build.Pipeline.Interfaces;
using UnityEditor.Build.Pipeline.Utilities;

namespace UnityEditor.Build.Pipeline.Tasks
{
    public class CalculateSceneDependencyData : IBuildTask
    {
        public int Version => 7;

        [InjectContext(ContextUsage.In)]
        private IBuildParameters m_Parameters;

        [InjectContext(ContextUsage.In)]
        private IBuildContent m_Content;

        [InjectContext(ContextUsage.InOut, true)]
        private IDependencyData m_DependencyData;

        [InjectContext(ContextUsage.In, true)]
        private IBuildLogger m_Log;

        public CalculateSceneDependencyData()
        {
        }

        public ReturnCode Run()
        {
            if (m_DependencyData == null)
                m_DependencyData = new BuildDependencyData();

            if (m_Content.Scenes == null || m_Content.Scenes.Count == 0)
                return ReturnCode.SuccessNotRun;

            var buildSettings = m_Parameters.GetContentBuildSettings();
            var globalUsage = m_DependencyData.GlobalUsage | ContentBuildInterface.GetGlobalUsageFromGraphicsSettings();

            for (int i = 0; i < m_Content.Scenes.Count; i++)
            {
                GUID sceneGuid = m_Content.Scenes[i];
                string scenePath = AssetDatabase.GUIDToAssetPath(sceneGuid.ToString());
                if (string.IsNullOrEmpty(scenePath))
                    continue;

                var usageSet = new BuildUsageTagSet();
                var depInfo = ContentBuildInterface.CalculatePlayerDependenciesForScene(
                    scenePath,
                    buildSettings,
                    usageSet,
                    m_DependencyData.DependencyUsageCache,
                    DependencyType.DefaultDependencies);

                m_DependencyData.SceneInfo[sceneGuid] = depInfo;
                m_DependencyData.SceneUsage[sceneGuid] = usageSet;
                globalUsage |= depInfo.globalUsage;
            }

            m_DependencyData.GlobalUsage = globalUsage;
            return ReturnCode.Success;
        }
    }
}
