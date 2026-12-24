using System;
using System.Collections.Generic;
using UnityEngine;

namespace UnityEngine.U2D
{
    public enum ShapeTangentMode
    {
        Linear = 0,
        Continuous = 1,
        Broken = 2
    }

    public enum CornerType
    {
        OuterTopLeft = 0,
        OuterTopRight = 1,
        OuterBottomLeft = 2,
        OuterBottomRight = 3,
        InnerTopLeft = 4,
        InnerTopRight = 5,
        InnerBottomLeft = 6,
        InnerBottomRight = 7
    }

    public enum QualityDetail
    {
        High = 16,
        Mid = 8,
        Low = 4
    }

    public enum Corner
    {
        Disable = 0,
        Automatic = 1,
        Stretched = 2
    }

    [Serializable]
    public class AngleRange : ICloneable
    {
        [SerializeField]
        private float m_Start;

        [SerializeField]
        private float m_End;

        [SerializeField]
        private int m_Order;

        [SerializeField]
        private List<Sprite> m_Sprites = new List<Sprite>();

        public float start
        {
            get => m_Start;
            set => m_Start = value;
        }

        public float end
        {
            get => m_End;
            set => m_End = value;
        }

        public int order
        {
            get => m_Order;
            set => m_Order = value;
        }

        public List<Sprite> sprites
        {
            get => m_Sprites;
            set => m_Sprites = value;
        }

        public object Clone()
        {
            var copy = new AngleRange
            {
                m_Start = m_Start,
                m_End = m_End,
                m_Order = m_Order,
                m_Sprites = m_Sprites != null ? new List<Sprite>(m_Sprites) : new List<Sprite>()
            };
            return copy;
        }

        public override bool Equals(object obj)
        {
            if (!(obj is AngleRange other))
                return false;

            if (!m_Start.Equals(other.m_Start) || !m_End.Equals(other.m_End) || m_Order != other.m_Order)
                return false;

            int countA = m_Sprites != null ? m_Sprites.Count : 0;
            int countB = other.m_Sprites != null ? other.m_Sprites.Count : 0;
            if (countA != countB)
                return false;

            for (int i = 0; i < countA; i++)
            {
                if (m_Sprites[i] != other.m_Sprites[i])
                    return false;
            }

            return true;
        }

        public override int GetHashCode()
        {
            unchecked
            {
                int hash = 17;
                hash = hash * 31 + m_Start.GetHashCode();
                hash = hash * 31 + m_End.GetHashCode();
                hash = hash * 31 + m_Order.GetHashCode();
                if (m_Sprites != null)
                {
                    int count = m_Sprites.Count;
                    hash = hash * 31 + count;
                    for (int i = 0; i < count; i++)
                    {
                        var sp = m_Sprites[i];
                        if (sp != null)
                            hash = hash * 31 + sp.GetHashCode();
                    }
                }
                return hash;
            }
        }
    }

    [Serializable]
    public class CornerSprite : ICloneable
    {
        [SerializeField]
        private CornerType m_CornerType;

        [SerializeField]
        private List<Sprite> m_Sprites;

        public CornerType cornerType
        {
            get => m_CornerType;
            set => m_CornerType = value;
        }

        public List<Sprite> sprites
        {
            get => m_Sprites;
            set => m_Sprites = value;
        }

        public object Clone()
        {
            var copy = new CornerSprite
            {
                m_CornerType = m_CornerType,
                m_Sprites = m_Sprites != null ? new List<Sprite>(m_Sprites) : null
            };
            return copy;
        }

        public override bool Equals(object obj)
        {
            if (!(obj is CornerSprite other))
                return false;

            if (m_CornerType != other.m_CornerType)
                return false;

            int countA = m_Sprites != null ? m_Sprites.Count : 0;
            int countB = other.m_Sprites != null ? other.m_Sprites.Count : 0;
            if (countA != countB)
                return false;

            for (int i = 0; i < countA; i++)
            {
                if (m_Sprites[i] != other.m_Sprites[i])
                    return false;
            }

            return true;
        }

        public override int GetHashCode()
        {
            unchecked
            {
                int hash = 17;
                hash = hash * 31 + ((int)m_CornerType).GetHashCode();
                if (m_Sprites != null)
                {
                    int count = m_Sprites.Count;
                    hash = hash * 31 + count;
                    for (int i = 0; i < count; i++)
                    {
                        var sp = m_Sprites[i];
                        if (sp != null)
                            hash = hash * 31 + sp.GetHashCode();
                    }
                }
                return hash;
            }
        }
    }

    [HelpURL("https://docs.unity3d.com/Packages/com.unity.2d.spriteshape@10.1/manual/SSProfile.html")]
    public class SpriteShape : ScriptableObject
    {
        [SerializeField]
        private List<AngleRange> m_Angles = new List<AngleRange>();

        [SerializeField]
        private Texture2D m_FillTexture;

        [SerializeField]
        private List<CornerSprite> m_CornerSprites = new List<CornerSprite>();

        [SerializeField]
        private float m_FillOffset;

        [SerializeField]
        private bool m_UseSpriteBorders = true;

#if UNITY_EDITOR
        internal static Action<SpriteShape> onReset;
#endif

        public List<AngleRange> angleRanges
        {
            get => m_Angles;
            set => m_Angles = value;
        }

        public Texture2D fillTexture
        {
            get => m_FillTexture;
            set => m_FillTexture = value;
        }

        public List<CornerSprite> cornerSprites
        {
            get => m_CornerSprites;
            set => m_CornerSprites = value;
        }

        public float fillOffset
        {
            get => m_FillOffset;
            set => m_FillOffset = value;
        }

        public bool useSpriteBorders
        {
            get => m_UseSpriteBorders;
            set => m_UseSpriteBorders = value;
        }

        private void ResetCornerList()
        {
            if (m_CornerSprites == null)
                m_CornerSprites = new List<CornerSprite>(8);
            else
                m_CornerSprites.Clear();

            for (int i = 0; i < 8; i++)
            {
                m_CornerSprites.Add(new CornerSprite
                {
                    cornerType = (CornerType)i,
                    sprites = new List<Sprite> { null }
                });
            }
        }

        private void OnValidate()
        {
            if (m_CornerSprites == null || m_CornerSprites.Count != 8)
                ResetCornerList();
        }

        private void Reset()
        {
            if (m_Angles == null)
                m_Angles = new List<AngleRange>();
            else
                m_Angles.Clear();

            ResetCornerList();

#if UNITY_EDITOR
            onReset?.Invoke(this);
#endif
        }

        internal static int GetSpriteShapeHashCode(SpriteShape spriteShape)
        {
            if (spriteShape == null)
                return 0;

            unchecked
            {
                int hash = (int)2166136261u;
                var angles = spriteShape.m_Angles;
                if (angles != null)
                {
                    int angleCount = angles.Count;
                    hash = (hash ^ angleCount) * 16777619;
                    for (int i = 0; i < angleCount; i++)
                    {
                        var ar = angles[i];
                        if (ar != null)
                            hash = (hash ^ ar.GetHashCode()) * 16777619;
                    }
                }

                var corners = spriteShape.m_CornerSprites;
                if (corners != null)
                {
                    int cornerCount = corners.Count;
                    hash = (hash ^ cornerCount) * 16777619;
                    for (int i = 0; i < cornerCount; i++)
                    {
                        var cs = corners[i];
                        if (cs != null)
                            hash = (hash ^ cs.GetHashCode()) * 16777619;
                    }
                }

                return hash;
            }
        }
    }
}
