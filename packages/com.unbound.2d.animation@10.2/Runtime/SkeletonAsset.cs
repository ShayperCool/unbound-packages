using System;
using UnityEngine;
using UnityEngine.U2D;

namespace UnityEngine.U2D.Animation
{
    public class SkeletonAsset : ScriptableObject
    {
        [SerializeField]
        private SpriteBone[] m_SpriteBones = Array.Empty<SpriteBone>();

        public SpriteBone[] GetSpriteBones()
        {
            return m_SpriteBones;
        }

        public void SetSpriteBones(SpriteBone[] spriteBones)
        {
            m_SpriteBones = spriteBones ?? Array.Empty<SpriteBone>();
        }
    }
}
