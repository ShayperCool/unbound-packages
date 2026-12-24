using UnityEditor.Build.Pipeline.Injector;
using UnityEditor.Build.Pipeline.Interfaces;

namespace UnityEditor.Build.Pipeline.Tasks
{
    public class SwitchToBuildPlatform : IBuildTask
    {
        public int Version => 1;

        [InjectContext(ContextUsage.In)]
        private IBuildParameters m_Parameters;

        public SwitchToBuildPlatform()
        {
        }

        public ReturnCode Run()
        {
            if (EditorUserBuildSettings.activeBuildTarget != m_Parameters.Target)
            {
                if (!EditorUserBuildSettings.SwitchActiveBuildTarget(m_Parameters.Group, m_Parameters.Target))
                    return ReturnCode.Error;
            }
            return ReturnCode.Success;
        }
    }
}
