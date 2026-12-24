using UnityEditor.Build.Pipeline.Injector;
using UnityEditor.Build.Pipeline.Interfaces;

namespace UnityEditor.Build.Pipeline.Tasks
{
    public class PostDependencyCallback : IBuildTask
    {
        public int Version => 1;

        [InjectContext(ContextUsage.In)]
        private IBuildParameters m_Parameters;

        [InjectContext(ContextUsage.In)]
        private IDependencyData m_DependencyData;

        [InjectContext(ContextUsage.In, true)]
        private IDependencyCallback m_Callback;

        public PostDependencyCallback()
        {
        }

        public ReturnCode Run()
        {
            if (m_Callback == null)
                return ReturnCode.SuccessNotRun;
            return m_Callback.PostDependency(m_Parameters, m_DependencyData);
        }
    }
}
