using System.IO;
using UnityEditor.Build.Pipeline.Injector;
using UnityEditor.Build.Pipeline.Interfaces;
using UnityEditor.Build.Pipeline.Utilities;

namespace UnityEditor.Build.Pipeline.Tasks
{
    public class GenerateLinkXml : IBuildTask
    {
        public int Version => 1;

        [InjectContext(ContextUsage.In)]
        private IBuildParameters m_Parameters;

        [InjectContext(ContextUsage.In)]
        private IBuildResults m_Results;

        public GenerateLinkXml()
        {
        }

        public ReturnCode Run()
        {
            if (!m_Parameters.WriteLinkXML)
                return ReturnCode.SuccessNotRun;

            var generator = LinkXmlGenerator.CreateDefault();
            foreach (var kvp in m_Results.WriteResults)
            {
                var result = kvp.Value;
                if (result.includedTypes != null)
                    generator.AddTypes(result.includedTypes);
                if (result.includedSerializeReferenceFQN != null)
                    generator.AddSerializedClass(result.includedSerializeReferenceFQN);
            }

            string linkPath = m_Parameters.GetOutputFilePathForIdentifier("link.xml");
            if (!string.IsNullOrEmpty(linkPath))
                generator.Save(linkPath);

            return ReturnCode.Success;
        }
    }
}
