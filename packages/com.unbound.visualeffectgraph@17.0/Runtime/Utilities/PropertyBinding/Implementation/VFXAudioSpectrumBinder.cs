#if VFX_HAS_AUDIO
using UnityEngine.Serialization;

namespace UnityEngine.VFX.Utility
{
    [VFXBinder("Audio/Audio Spectrum to AttributeMap")]
    internal class VFXAudioSpectrumBinder : VFXBinderBase
    {
        public enum AudioSourceMode
        {
            AudioSource = 0,
            AudioListener = 1
        }

        [VFXPropertyBinding("System.UInt32"), SerializeField, FormerlySerializedAs("m_CountParameter")]
        protected ExposedProperty m_CountProperty = "Count";

        [VFXPropertyBinding("UnityEngine.Texture2D"), SerializeField, FormerlySerializedAs("m_TextureParameter")]
        protected ExposedProperty m_TextureProperty = "SpectrumTexture";

        public FFTWindow FFTWindow = FFTWindow.BlackmanHarris;
        public uint Samples = 64;
        public AudioSourceMode Mode = AudioSourceMode.AudioSource;
        public AudioSource AudioSource = null;

        private Texture2D m_Texture;
        private float[] m_AudioCache;
        private Color[] m_ColorCache;

        protected override void OnDestroy()
        {
            base.OnDestroy();
            if (m_Texture != null)
            {
                if (Application.isPlaying) Destroy(m_Texture);
                else DestroyImmediate(m_Texture);
                m_Texture = null;
            }
        }

        public override bool IsValid(VisualEffect component)
        {
            bool hasMode = Mode == AudioSourceMode.AudioListener || AudioSource != null;
            return hasMode
                && m_CountProperty != null && m_TextureProperty != null
                && component.HasTexture((int)m_TextureProperty)
                && component.HasUInt((int)m_CountProperty);
        }

        public override void UpdateBinding(VisualEffect component)
        {
            int count = Mathf.Clamp(Mathf.ClosestPowerOfTwo((int)Samples), 64, 8192);
            if (m_Texture == null || m_Texture.width != count)
            {
                if (m_Texture != null)
                {
                    if (Application.isPlaying) Destroy(m_Texture);
                    else DestroyImmediate(m_Texture);
                }
                m_Texture = new Texture2D(count, 1, TextureFormat.RFloat, false);
                m_AudioCache = new float[count];
                m_ColorCache = new Color[count];
            }

            if (Mode == AudioSourceMode.AudioSource && AudioSource != null)
                AudioSource.GetSpectrumData(m_AudioCache, 0, FFTWindow);
            else
                AudioListener.GetSpectrumData(m_AudioCache, 0, FFTWindow);

            for (int i = 0; i < count; i++)
                m_ColorCache[i] = new Color(m_AudioCache[i], 0f, 0f, 0f);

            m_Texture.SetPixels(m_ColorCache);
            m_Texture.Apply(false, false);

            component.SetTexture((int)m_TextureProperty, m_Texture);
            component.SetUInt((int)m_CountProperty, (uint)count);
        }
    }
}
#endif
