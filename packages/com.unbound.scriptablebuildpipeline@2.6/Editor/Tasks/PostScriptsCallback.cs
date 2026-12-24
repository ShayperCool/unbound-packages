using UnityEditor.Build.Pipeline.Injector;
using UnityEditor.Build.Pipeline.Interfaces;

namespace UnityEditor.Build.Pipeline.Tasks
{
    public class PostScriptsCallback : IBuildTask
    {
        public int Version => 1;

        [InjectContext(ContextUsage.In)]
        private IBuildParameters m_Parameters;

        [InjectContext(ContextUsage.In)]
        private IBuildResults m_Results;

        [InjectContext(ContextUsage.In, true)]
        private IScriptsCallback m_Callback;

        public PostScriptsCallback()
        {
        }

        public ReturnCode Run()
        {
            if (m_Callback == null)
                return ReturnCode.SuccessNotRun;
            return m_Callback.PostScripts(m_Parameters, m_Results);
        }
    }
}
