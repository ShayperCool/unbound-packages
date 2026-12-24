using UnityEngine;

namespace UnityEngine.Rendering.Universal
{
    [System.Serializable]
    public partial struct Light2DBlendStyle
    {
        public string name;
        [SerializeField]
        internal TextureChannel maskTextureChannel;
        [SerializeField]
        internal BlendMode blendMode;

        [System.Serializable]
        internal partial struct BlendFactors
        {
            public float multiplicative;
            public float additive;
        }

        // Serialized Unity URP 2D enum order: Additive=0, Multiply=1, Subtractive=2
        internal enum BlendMode
        {
            Additive = 0,
            Multiply = 1,
            Subtractive = 2,
        }

        internal enum TextureChannel
        {
            None = 0,
            R = 1,
            G = 2,
            B = 3,
            A = 4,
            OneMinusR = 5,
            OneMinusG = 6,
            OneMinusB = 7,
            OneMinusA = 8,
        }

        internal BlendFactors blendFactors
        {
            get
            {
                switch (blendMode)
                {
                    case BlendMode.Additive:
                        return new BlendFactors { multiplicative = 0f, additive = 1f };
                    case BlendMode.Subtractive:
                        return new BlendFactors { multiplicative = 0f, additive = -1f };
                    case BlendMode.Multiply:
                    default:
                        return new BlendFactors { multiplicative = 1f, additive = 0f };
                }
            }
        }

        // Exact URP 17 mask & inverted filter routing (SPEC_PROTOCOLS_ADDENDUM.md §1.1)
        internal void GetMaskFilters(out Vector4 maskFilter, out Vector4 invertedFilter)
        {
            switch (maskTextureChannel)
            {
                case TextureChannel.R:
                    maskFilter = new Vector4(1f, 0f, 0f, 0f);
                    invertedFilter = Vector4.zero;
                    break;
                case TextureChannel.G:
                    maskFilter = new Vector4(0f, 1f, 0f, 0f);
                    invertedFilter = Vector4.zero;
                    break;
                case TextureChannel.B:
                    maskFilter = new Vector4(0f, 0f, 1f, 0f);
                    invertedFilter = Vector4.zero;
                    break;
                case TextureChannel.A:
                    maskFilter = new Vector4(0f, 0f, 0f, 1f);
                    invertedFilter = Vector4.zero;
                    break;
                case TextureChannel.OneMinusR:
                    maskFilter = new Vector4(1f, 0f, 0f, 0f);
                    invertedFilter = new Vector4(1f, 0f, 0f, 0f);
                    break;
                case TextureChannel.OneMinusG:
                    maskFilter = new Vector4(0f, 1f, 0f, 0f);
                    invertedFilter = new Vector4(0f, 1f, 0f, 0f);
                    break;
                case TextureChannel.OneMinusB:
                    maskFilter = new Vector4(0f, 0f, 1f, 0f);
                    invertedFilter = new Vector4(0f, 0f, 1f, 0f);
                    break;
                case TextureChannel.OneMinusA:
                    maskFilter = new Vector4(0f, 0f, 0f, 1f);
                    invertedFilter = new Vector4(0f, 0f, 0f, 1f);
                    break;
                case TextureChannel.None:
                default:
                    maskFilter = Vector4.zero;
                    invertedFilter = Vector4.zero;
                    break;
            }
        }
    }
}
