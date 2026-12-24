using System;

namespace UnityEngine.Rendering.Sampling
{
    public sealed class SamplingResources : IDisposable
    {
        public enum ResourceType
        {
            BlueNoiseTextures = 1,
            SobolMatrices = 2,
            All = BlueNoiseTextures | SobolMatrices
        }

        public static readonly uint[] sobolMatrices = SobolData.SobolMatrices;

        private static readonly int s_ScramblingTileId = Shader.PropertyToID("_SobolScramblingTile");
        private static readonly int s_RankingTileId = Shader.PropertyToID("_SobolRankingTile");
        private static readonly int s_OwenScrambledId = Shader.PropertyToID("_SobolOwenScrambledSequence");
        private static readonly int s_SobolMatricesBufferId = Shader.PropertyToID("_SobolMatricesBuffer");

        private const string TexturesRoot =
            "Packages/com.unity.rendering.light-transport/Runtime/Sampling/Textures/SobolBlueNoise/";

        private Texture2D m_ScramblingTile;
        private Texture2D m_RankingTile;
        private Texture2D m_OwenScrambledSequence;
        private GraphicsBuffer m_SobolMatricesBuffer;

        public SamplingResources()
        {
        }

        public void Load(uint resourceBitmask = 1u)
        {
            if ((resourceBitmask & (uint)ResourceType.BlueNoiseTextures) != 0u)
            {
#if UNITY_EDITOR
                m_ScramblingTile = UnityEditor.AssetDatabase.LoadAssetAtPath<Texture2D>(
                    TexturesRoot + "ScramblingTile256SPP.png");
                m_RankingTile = UnityEditor.AssetDatabase.LoadAssetAtPath<Texture2D>(
                    TexturesRoot + "RankingTile256SPP.png");
                m_OwenScrambledSequence = UnityEditor.AssetDatabase.LoadAssetAtPath<Texture2D>(
                    TexturesRoot + "SobolOwenScrambled256.png");
#endif
            }

            if ((resourceBitmask & (uint)ResourceType.SobolMatrices) != 0u)
            {
                m_SobolMatricesBuffer?.Dispose();
                m_SobolMatricesBuffer = new GraphicsBuffer(
                    GraphicsBuffer.Target.Structured,
                    SobolData.SobolMatrices.Length,
                    sizeof(uint));
                m_SobolMatricesBuffer.SetData(SobolData.SobolMatrices);
            }
        }

        public static void BindSobolBlueNoiseTextures(CommandBuffer cmd, SamplingResources resources)
        {
            if (cmd == null || resources == null)
                return;

            if (resources.m_ScramblingTile != null)
                cmd.SetGlobalTexture(s_ScramblingTileId, resources.m_ScramblingTile);
            if (resources.m_RankingTile != null)
                cmd.SetGlobalTexture(s_RankingTileId, resources.m_RankingTile);
            if (resources.m_OwenScrambledSequence != null)
                cmd.SetGlobalTexture(s_OwenScrambledId, resources.m_OwenScrambledSequence);
            if (resources.m_SobolMatricesBuffer != null)
                cmd.SetGlobalBuffer(s_SobolMatricesBufferId, resources.m_SobolMatricesBuffer);
        }

        public void Dispose()
        {
            if (m_SobolMatricesBuffer != null)
            {
                m_SobolMatricesBuffer.Dispose();
                m_SobolMatricesBuffer = null;
            }
            m_ScramblingTile = null;
            m_RankingTile = null;
            m_OwenScrambledSequence = null;
        }
    }
}
