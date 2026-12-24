using System.Collections.Generic;
using UnityEngine;

namespace UnityEditor.U2D.Animation
{
    internal class CharacterCache : SkinningObject
    {
        [SerializeField]
        private SkeletonCache m_Skeleton;

        [SerializeField]
        private List<CharacterPartCache> m_Parts = new List<CharacterPartCache>();

        [SerializeField]
        private Vector2Int m_Dimension;

        [SerializeField]
        private List<CharacterGroupCache> m_Groups = new List<CharacterGroupCache>();

        [SerializeField]
        private Vector2 m_Pivot;
    }
}
