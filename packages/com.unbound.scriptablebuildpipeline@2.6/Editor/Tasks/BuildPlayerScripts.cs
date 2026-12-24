using System.IO;
using UnityEditor.Build.Pipeline.Injector;
using UnityEditor.Build.Pipeline.Interfaces;
using UnityEditor.Build.Player;

namespace UnityEditor.Build.Pipeline.Tasks
{
    public class BuildPlayerScripts : IBuildTask
    {
        public int Version => 1;

        [InjectContext(ContextUsage.In)]
        private IBuildParameters m_Parameters;

        [InjectContext(ContextUsage.InOut)]
        private IBuildResults m_Results;

        public BuildPlayerScripts()
        {
        }

        public ReturnCode Run()
        {
            string outDir = m_Parameters.ScriptOutputFolder;
            if (!string.IsNullOrEmpty(outDir))
                Directory.CreateDirectory(outDir);

            var settings = m_Parameters.GetScriptCompilationSettings();
            var result = PlayerBuildInterface.CompilePlayerScripts(settings, outDir);
            m_Results.ScriptResults = result;
            m_Parameters.ScriptInfo = result.typeDB;
            return ReturnCode.Success;
        }
    }
}
