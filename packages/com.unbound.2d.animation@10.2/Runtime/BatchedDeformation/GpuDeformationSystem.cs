using UnityEngine;

namespace UnityEngine.U2D.Animation
{
    internal class GpuDeformationSystem : BaseDeformationSystem
    {
        private readonly SkinnedSpriteKeyword m_KeywordTracker = new SkinnedSpriteKeyword();

        public override DeformationMethods deformationMethod => DeformationMethods.Gpu;

        public static bool DoesShaderSupportGpuDeformation(Material material)
        {
            if (material == null || material.shader == null || !SpriteRendererBridge.IsGPUSkinningEnabled())
                return false;

            // Only route to GPU deformation when a GPU bone-matrix buffer path is supported by the active backend.
            return false;
        }

        public override bool AddSpriteSkin(SpriteSkin spriteSkin)
        {
            if (!base.AddSpriteSkin(spriteSkin))
                return false;

            var sr = spriteSkin.spriteRenderer;
            if (sr != null && sr.sharedMaterial != null && DoesShaderSupportGpuDeformation(sr.sharedMaterial))
                m_KeywordTracker.Acquire(spriteSkin, sr.sharedMaterial);

            return true;
        }

        public override bool RemoveSpriteSkin(SpriteSkin spriteSkin)
        {
            m_KeywordTracker.Release(spriteSkin);
            return base.RemoveSpriteSkin(spriteSkin);
        }

        public override void Cleanup()
        {
            m_KeywordTracker.Clear();
            base.Cleanup();
        }

        public override void Update()
        {
            int count = m_SpriteSkins.Count;
            for (int i = 0; i < count; i++)
            {
                SpriteSkin skin = m_SpriteSkins[i];
                if (skin == null || !skin.isActiveAndEnabled)
                {
                    if (!ReferenceEquals(skin, null))
                        m_KeywordTracker.Release(skin);
                    continue;
                }

                var sr = skin.spriteRenderer;
                Material mat = sr != null ? sr.sharedMaterial : null;
                if (mat != null && DoesShaderSupportGpuDeformation(mat))
                {
                    m_KeywordTracker.Acquire(skin, mat);
                }
                else
                {
                    m_KeywordTracker.Release(skin);
                    skin.DeformCpu();
                }
            }
        }
    }
}
