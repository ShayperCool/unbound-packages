using System.Collections.Generic;
using UnityEngine;

namespace UnityEngine.U2D.Animation
{
    /// <summary>
    /// Reference-counted manager for the SKINNED_SPRITE shader keyword on shared materials.
    /// Ensures disabling or switching one GPU-deformed SpriteSkin never strips SKINNED_SPRITE
    /// from a shared material still referenced by another active GPU-deformed SpriteSkin.
    /// Uses ReferenceEquals for dictionary removal so destroyed UnityEngine.Objects never leak.
    /// </summary>
    internal class SkinnedSpriteKeyword
    {
        public const string KeywordName = "SKINNED_SPRITE";

        private readonly Dictionary<Material, int> m_MaterialRefCounts = new Dictionary<Material, int>();
        private readonly Dictionary<SpriteSkin, Material> m_SkinMaterialMap = new Dictionary<SpriteSkin, Material>();

        public void Acquire(SpriteSkin skin, Material material)
        {
            if (ReferenceEquals(skin, null) || material == null)
                return;

            if (m_SkinMaterialMap.TryGetValue(skin, out Material existing))
            {
                if (ReferenceEquals(existing, material))
                    return;
                Release(skin);
            }

            m_SkinMaterialMap[skin] = material;
            if (m_MaterialRefCounts.TryGetValue(material, out int count))
            {
                m_MaterialRefCounts[material] = count + 1;
            }
            else
            {
                m_MaterialRefCounts[material] = 1;
                material.EnableKeyword(KeywordName);
            }
        }

        public void Release(SpriteSkin skin)
        {
            if (ReferenceEquals(skin, null) || !m_SkinMaterialMap.TryGetValue(skin, out Material mat))
                return;

            m_SkinMaterialMap.Remove(skin);
            if (!ReferenceEquals(mat, null) && m_MaterialRefCounts.TryGetValue(mat, out int count))
            {
                count--;
                if (count <= 0)
                {
                    m_MaterialRefCounts.Remove(mat);
                    if (mat != null)
                        mat.DisableKeyword(KeywordName);
                }
                else
                {
                    m_MaterialRefCounts[mat] = count;
                }
            }
        }

        public void Clear()
        {
            foreach (var kv in m_MaterialRefCounts)
            {
                if (kv.Key != null)
                    kv.Key.DisableKeyword(KeywordName);
            }
            m_MaterialRefCounts.Clear();
            m_SkinMaterialMap.Clear();
        }
    }
}
