using System;

namespace UnityEngine.Rendering.PostProcessing
{
    public sealed class PostProcessBundle
    {
        public PostProcessAttribute attribute { get; private set; }
        public PostProcessEffectSettings settings { get; private set; }

        internal PostProcessEffectRenderer renderer
        {
            get
            {
                if (m_Renderer == null)
                {
                    var rendererType = attribute.renderer;
                    m_Renderer = (PostProcessEffectRenderer)Activator.CreateInstance(rendererType);
                    m_Renderer.SetSettings(settings);
                    m_Renderer.Init();
                }
                return m_Renderer;
            }
        }

        PostProcessEffectRenderer m_Renderer;
        internal PostProcessEffectSettings defaultSettings { get; private set; }

        internal PostProcessBundle(PostProcessEffectSettings settings)
        {
            this.settings = settings;
            this.attribute = settings.GetType().GetAttribute<PostProcessAttribute>();
            this.defaultSettings = Object.Instantiate(settings);
            this.defaultSettings.hideFlags = HideFlags.HideAndDontSave;
        }

        internal void Release()
        {
            if (m_Renderer != null)
            {
                m_Renderer.Release();
                m_Renderer = null;
            }

            RuntimeUtilities.Destroy(settings);
            RuntimeUtilities.Destroy(defaultSettings);
            settings = null;
            defaultSettings = null;
        }

        internal void ResetHistory()
        {
            if (m_Renderer != null)
                m_Renderer.ResetHistory();
        }

        internal T CastSettings<T>() where T : PostProcessEffectSettings
        {
            return (T)settings;
        }

        internal T CastRenderer<T>() where T : PostProcessEffectRenderer
        {
            return (T)renderer;
        }
    }
}
