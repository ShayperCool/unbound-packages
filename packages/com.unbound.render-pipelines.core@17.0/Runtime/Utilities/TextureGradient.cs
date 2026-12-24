// Auto-generated clean-room contract scaffold for com.unbound.render-pipelines.core.
// Authored exclusively from frozen Room A public API and serialization contracts.
#pragma warning disable 0108, 0109, 0114, 0169, 0414, 0618, 0649, 0659, 0660, 0661, 8600, 8601, 8602, 8603, 8604, 8618, 8625

using System;
using UnityEngine;
using UnityEngine.Experimental.Rendering;

namespace UnityEngine.Rendering
{
    [Serializable]
    public partial class TextureGradient : IDisposable
    {
        private const int k_DefaultSize = 128;

        [SerializeField]
        public ColorSpace colorSpace;
        [SerializeField]
        public GradientMode mode;
        [SerializeField]
        private Gradient m_Gradient;

        private Texture2D m_Texture;
        private bool m_IsTextureDirty = true;
        private bool m_Precise;

        [field: SerializeField]
        public int textureSize { get; private set; }

        public GradientAlphaKey[] alphaKeys => m_Gradient != null ? m_Gradient.alphaKeys : Array.Empty<GradientAlphaKey>();
        public GradientColorKey[] colorKeys => m_Gradient != null ? m_Gradient.colorKeys : Array.Empty<GradientColorKey>();

        public TextureGradient(Gradient baseCurve)
        {
            m_Gradient = baseCurve ?? new Gradient();
            mode = m_Gradient.mode;
            colorSpace = ColorSpace.Uninitialized;
            textureSize = k_DefaultSize;
            m_IsTextureDirty = true;
        }

        public TextureGradient(GradientColorKey[] colorKeys, GradientAlphaKey[] alphaKeys, GradientMode mode = GradientMode.PerceptualBlend, ColorSpace colorSpace = ColorSpace.Uninitialized, int requestedTextureSize = -1, bool precise = false)
        {
            m_Gradient = new Gradient();
            this.mode = mode;
            this.colorSpace = colorSpace;
            textureSize = requestedTextureSize > 0 ? requestedTextureSize : k_DefaultSize;
            m_Precise = precise;
            SetKeys(colorKeys, alphaKeys, mode, colorSpace);
        }

        public void SetKeys(GradientColorKey[] colorKeys, GradientAlphaKey[] alphaKeys, GradientMode mode, ColorSpace colorSpace)
        {
            if (m_Gradient == null) m_Gradient = new Gradient();
            this.mode = mode;
            this.colorSpace = colorSpace;
            m_Gradient.mode = mode;
            m_Gradient.SetKeys(
                colorKeys ?? new[] { new GradientColorKey(Color.black, 0f), new GradientColorKey(Color.white, 1f) },
                alphaKeys ?? new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 1f) });
            SetDirty();
        }

        public void SetDirty()
        {
            m_IsTextureDirty = true;
        }

        public void Dispose()
        {
            Release();
        }

        public void Release()
        {
            if (m_Texture != null)
            {
                CoreUtils.Destroy(m_Texture);
                m_Texture = null;
            }
        }

        public Color Evaluate(float time)
        {
            if (m_Gradient == null) return Color.clear;
            return m_Gradient.Evaluate(Mathf.Clamp01(time));
        }

        public Texture2D GetTexture()
        {
            int size = textureSize > 0 ? textureSize : k_DefaultSize;
            if (m_Texture == null || m_Texture.width != size)
            {
                Release();
                var fmt = m_Precise && SystemInfo.IsFormatSupported(GraphicsFormat.R16G16B16A16_SFloat, GraphicsFormatUsage.Sample)
                    ? GraphicsFormat.R16G16B16A16_SFloat
                    : GraphicsFormat.R8G8B8A8_UNorm;
                m_Texture = new Texture2D(size, 1, fmt, TextureCreationFlags.None)
                {
                    name = "GradientTexture",
                    hideFlags = HideFlags.HideAndDontSave,
                    filterMode = FilterMode.Bilinear,
                    wrapMode = TextureWrapMode.Clamp,
                    anisoLevel = 0,
                };
                m_IsTextureDirty = true;
            }

            if (m_IsTextureDirty)
            {
                var pixels = new Color[size];
                float inv = size > 1 ? 1.0f / (size - 1) : 0.0f;
                for (int i = 0; i < size; i++)
                    pixels[i] = Evaluate(i * inv);
                m_Texture.SetPixels(pixels);
                m_Texture.Apply(false, false);
                m_IsTextureDirty = false;
            }

            return m_Texture;
        }
    }
}
