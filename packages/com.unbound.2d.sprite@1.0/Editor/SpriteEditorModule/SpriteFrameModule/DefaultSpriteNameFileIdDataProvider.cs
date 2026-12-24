#if UNITY_EDITOR
using System.Collections.Generic;

namespace UnityEditor.U2D.Sprites
{
    internal class DefaultSpriteNameFileIdDataProvider : ISpriteNameFileIdDataProvider
    {
        private readonly List<SpriteNameFileIdPair> m_Pairs = new List<SpriteNameFileIdPair>();

        public DefaultSpriteNameFileIdDataProvider(SpriteRect[] spriteRects)
        {
            if (spriteRects == null)
                return;
            for (int i = 0; i < spriteRects.Length; i++)
            {
                SpriteRect sr = spriteRects[i];
                if (sr != null)
                    m_Pairs.Add(new SpriteNameFileIdPair(sr.name, sr.spriteID));
            }
        }

        public IEnumerable<SpriteNameFileIdPair> GetNameFileIdPairs()
        {
            return m_Pairs;
        }

        public void SetNameFileIdPairs(IEnumerable<SpriteNameFileIdPair> nameFileIdPairs)
        {
            m_Pairs.Clear();
            if (nameFileIdPairs == null)
                return;
            foreach (SpriteNameFileIdPair pair in nameFileIdPairs)
            {
                if (pair != null)
                    m_Pairs.Add(pair);
            }
        }
    }
}
#endif
