using System;
using System.Collections.Generic;
using UnityEngine;

namespace UnityEngine.Rendering.Universal
{
    public abstract partial class ScriptableRendererData : ScriptableObject
    {
        public DebugShaderResources debugShaders;
        public ProbeVolumeResources probeVolumeResources;

        [SerializeField]
        internal List<ScriptableRendererFeature> m_RendererFeatures = new List<ScriptableRendererFeature>(4);

        [SerializeField]
        internal List<long> m_RendererFeatureMap = new List<long>(4);

        [SerializeField]
        private bool m_UseNativeRenderPass = false;

        [NonSerialized]
        internal bool isInvalidated;

        public List<ScriptableRendererFeature> rendererFeatures
        {
            get
            {
                if (m_RendererFeatures == null)
                    m_RendererFeatures = new List<ScriptableRendererFeature>();
                return m_RendererFeatures;
            }
        }

        public bool useNativeRenderPass
        {
            get => m_UseNativeRenderPass;
            set { SetDirty(); m_UseNativeRenderPass = value; }
        }

        protected abstract ScriptableRenderer Create();

        internal virtual Material GetDefaultMaterial(DefaultMaterialType materialType) => null;

        internal virtual Shader GetDefaultShader() => null;

        internal ScriptableRenderer InternalCreateRenderer()
        {
            isInvalidated = false;
            return Create();
        }

        protected virtual void OnEnable()
        {
            SetDirty();
        }

        protected virtual void OnValidate()
        {
            SetDirty();
        }

        public void SetDirty()
        {
            isInvalidated = true;
        }

        public bool TryGetRendererFeature<T>(out T rendererFeature) where T : ScriptableRendererFeature
        {
            if (m_RendererFeatures != null)
            {
                for (int i = 0; i < m_RendererFeatures.Count; i++)
                {
                    if (m_RendererFeatures[i] is T match)
                    {
                        rendererFeature = match;
                        return true;
                    }
                }
            }
            rendererFeature = null;
            return false;
        }

        [Serializable]
        public sealed partial class DebugShaderResources
        {
            public Shader debugReplacementPS;
            public Shader hdrDebugViewPS;
            public ComputeShader probeVolumeSamplingDebugComputeShader;
            public DebugShaderResources() { }
        }

        [Serializable]
        public sealed partial class ProbeVolumeResources
        {
            public Mesh probeSamplingDebugMesh;
            public Texture2D probeSamplingDebugTexture;
            public ComputeShader probeVolumeBlendStatesCS;
            public Shader probeVolumeDebugShader;
            public Shader probeVolumeFragmentationDebugShader;
            public Shader probeVolumeOffsetDebugShader;
            public Shader probeVolumeSamplingDebugShader;
            public ProbeVolumeResources() { }
        }
    }
}
