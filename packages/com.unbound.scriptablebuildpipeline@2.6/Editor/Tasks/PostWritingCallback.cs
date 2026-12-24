using UnityEditor.Build.Pipeline.Injector;
using UnityEditor.Build.Pipeline.Interfaces;

namespace UnityEditor.Build.Pipeline.Tasks
{
    public class PostWritingCallback : IBuildTask
    {
        public int Version => 1;

        [InjectContext(ContextUsage.In)]
        private IBuildParameters m_Parameters;

        [InjectContext(ContextUsage.In)]
        private IDependencyData m_DependencyData;

        [InjectContext(ContextUsage.In)]
        private IWriteData m_WriteData;

        [InjectContext(ContextUsage.In)]
        private IBuildResults m_Results;

        [InjectContext(ContextUsage.In, true)]
        private IWritingCallback m_Callback;

        public PostWritingCallback()
        {
        }

        public ReturnCode Run()
        {
            if (m_Callback == null)
                return ReturnCode.SuccessNotRun;
            return m_Callback.PostWriting(m_Parameters, m_DependencyData, m_WriteData, m_Results);
        }
    }
}
