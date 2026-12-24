using System.Collections.Generic;
using UnityEngine;

namespace UnityEditor.U2D.Animation
{
    internal class SkeletonCache : TransformCache
    {
        [SerializeField]
        private bool m_IsPosePreview;

        [SerializeField]
        private List<BoneCache> m_Bones = new List<BoneCache>();
    }
}
