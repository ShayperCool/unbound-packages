using UnityEditor.Build.Pipeline.Injector;
using UnityEditor.Build.Pipeline.Interfaces;

namespace UnityEditor.Build.Pipeline.Tasks
{
    public class PreviewSceneDependencyData : IBuildTask
    {
        public int Version => 1;

        [InjectContext(ContextUsage.In)]
        private IBuildParameters m_Parameters;

        [InjectContext(ContextUsage.In)]
        private IBuildContent m_Content;

        [InjectContext(ContextUsage.InOut, true)]
        private IDependencyData m_DependencyData;

        public PreviewSceneDependencyData()
        {
        }

        public ReturnCode Run()
        {
            if (m_DependencyData == null)
                m_DependencyData = new BuildDependencyData();

            if (m_Content.Scenes == null || m_Content.Scenes.Count == 0)
                return ReturnCode.SuccessNotRun;

            return ReturnCode.Success;
        }
    }
}
