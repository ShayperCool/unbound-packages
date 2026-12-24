using UnityEditor.Build.Pipeline.Injector;
using UnityEditor.Build.Pipeline.Interfaces;
using UnityEditor.U2D;

namespace UnityEditor.Build.Pipeline.Tasks
{
    public class RebuildSpriteAtlasCache : IBuildTask
    {
        public int Version => 1;

        [InjectContext(ContextUsage.In)]
        private IBuildParameters m_Parameters;

        public RebuildSpriteAtlasCache()
        {
        }

        public ReturnCode Run()
        {
            SpriteAtlasUtility.PackAllAtlases(m_Parameters.Target, false);
            return ReturnCode.Success;
        }
    }
}
