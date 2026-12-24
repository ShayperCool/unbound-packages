#pragma warning disable 0108, 0109, 0114, 0169, 0414, 0649, 0618
using UnityEditor.Build.Pipeline;
using UnityEditor.Build.Pipeline.Injector;
using UnityEditor.Build.Pipeline.Interfaces;

namespace UnityEditor.AddressableAssets.Build.BuildPipelineTasks
{
    public partial class ExtractDataTask : IBuildTask
    {
        [InjectContext(ContextUsage.In, true)]
        private IBuildCache m_BuildCache;

        [InjectContext(ContextUsage.In, true)]
        private IBuildContext m_BuildContext;

        [InjectContext(ContextUsage.In, true)]
        private IDependencyData m_DependencyData;

        [InjectContext(ContextUsage.In, true)]
        private IBundleWriteData m_WriteData;

        public IBuildCache BuildCache => m_BuildCache;
        public IBuildContext BuildContext => m_BuildContext;
        public IDependencyData DependencyData => m_DependencyData;
        public int Version => 1;
        public IBundleWriteData WriteData => m_WriteData;

        public ExtractDataTask()
        {
        }

        public ReturnCode Run()
        {
            return ReturnCode.Success;
        }
    }
}
