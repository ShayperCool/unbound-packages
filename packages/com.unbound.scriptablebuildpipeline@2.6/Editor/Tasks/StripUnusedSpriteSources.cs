using System.Collections.Generic;
using UnityEditor.Build.Content;
using UnityEditor.Build.Pipeline.Injector;
using UnityEditor.Build.Pipeline.Interfaces;

namespace UnityEditor.Build.Pipeline.Tasks
{
    public class StripUnusedSpriteSources : IBuildTask
    {
        public int Version => 2;

        [InjectContext(ContextUsage.InOut)]
        private IDependencyData m_DependencyData;

        [InjectContext(ContextUsage.In, true)]
        private IBuildSpriteData m_SpriteData;

        public StripUnusedSpriteSources()
        {
        }

        public ReturnCode Run()
        {
            if (m_SpriteData == null || m_SpriteData.ImporterData == null || m_SpriteData.ImporterData.Count == 0)
                return ReturnCode.SuccessNotRun;

            var packedSources = new HashSet<ObjectIdentifier>();
            foreach (var kvp in m_SpriteData.ImporterData)
            {
                if (kvp.Value != null && kvp.Value.PackedSprite)
                    packedSources.Add(kvp.Value.SourceTexture);
            }

            if (packedSources.Count == 0)
                return ReturnCode.SuccessNotRun;

            foreach (var kvp in m_DependencyData.AssetInfo)
            {
                var included = kvp.Value?.includedObjects;
                if (included != null)
                    included.RemoveAll(id => packedSources.Contains(id));
            }

            return ReturnCode.Success;
        }
    }
}
