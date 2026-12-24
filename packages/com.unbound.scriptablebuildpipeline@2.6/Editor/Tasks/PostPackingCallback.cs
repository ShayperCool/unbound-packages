using UnityEditor.Build.Pipeline.Injector;
using UnityEditor.Build.Pipeline.Interfaces;

namespace UnityEditor.Build.Pipeline.Tasks
{
    public class PostPackingCallback : IBuildTask
    {
        public int Version => 1;

        [InjectContext(ContextUsage.In)]
        private IBuildParameters m_Parameters;

        [InjectContext(ContextUsage.In)]
        private IDependencyData m_DependencyData;

        [InjectContext(ContextUsage.In)]
        private IWriteData m_WriteData;

        [InjectContext(ContextUsage.In, true)]
        private IPackingCallback m_Callback;

        public PostPackingCallback()
        {
        }

        public ReturnCode Run()
        {
            if (m_Callback == null)
                return ReturnCode.SuccessNotRun;
            return m_Callback.PostPacking(m_Parameters, m_DependencyData, m_WriteData);
        }
    }
}
