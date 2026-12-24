using UnityEditor.Build.Pipeline.Interfaces;

namespace UnityEditor.Build.Pipeline.Tasks
{
    public class CombineExtractedTypeTreeData : IBuildTask
    {
        public int Version => 1;
        public string OutputPath { get; set; }

        public CombineExtractedTypeTreeData()
        {
        }

        public ReturnCode Run()
        {
            return ReturnCode.SuccessNotRun;
        }
    }
}
