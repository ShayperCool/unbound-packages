using System.Collections.Generic;
using UnityEngine;

namespace UnityEngine.U2D.Animation
{
    internal abstract class BaseDeformationSystem
    {
        protected readonly List<SpriteSkin> m_SpriteSkins = new List<SpriteSkin>(32);

        public abstract DeformationMethods deformationMethod { get; }

        public int activeCount => m_SpriteSkins.Count;

        public virtual void Initialize()
        {
        }

        public virtual void Cleanup()
        {
            for (int i = 0; i < m_SpriteSkins.Count; i++)
            {
                var skin = m_SpriteSkins[i];
                if (skin != null)
                {
                    skin.deformationIndex = -1;
                    skin.activeDeformationMethod = DeformationMethods.None;
                }
            }
            m_SpriteSkins.Clear();
        }

        public virtual bool AddSpriteSkin(SpriteSkin spriteSkin)
        {
            if (spriteSkin == null || spriteSkin.deformationIndex >= 0)
                return false;

            spriteSkin.deformationIndex = m_SpriteSkins.Count;
            spriteSkin.activeDeformationMethod = deformationMethod;
            m_SpriteSkins.Add(spriteSkin);
            return true;
        }

        public virtual bool RemoveSpriteSkin(SpriteSkin spriteSkin)
        {
            if (ReferenceEquals(spriteSkin, null))
                return false;

            int idx = spriteSkin.deformationIndex;
            if (idx < 0 || idx >= m_SpriteSkins.Count || !ReferenceEquals(m_SpriteSkins[idx], spriteSkin))
                return false;

            int last = m_SpriteSkins.Count - 1;
            if (idx != last)
            {
                SpriteSkin moved = m_SpriteSkins[last];
                m_SpriteSkins[idx] = moved;
                moved.deformationIndex = idx;
            }
            m_SpriteSkins.RemoveAt(last);
            spriteSkin.deformationIndex = -1;
            spriteSkin.activeDeformationMethod = DeformationMethods.None;
            return true;
        }

        public abstract void Update();
    }
}
