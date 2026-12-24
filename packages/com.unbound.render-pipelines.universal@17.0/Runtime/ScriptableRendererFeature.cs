using System;
using UnityEngine;

namespace UnityEngine.Rendering.Universal
{
    public abstract partial class ScriptableRendererFeature : ScriptableObject, IDisposable
    {
        [SerializeField]
        private bool m_Active = true;

        public bool isActive => m_Active;

        public abstract void Create();

        public virtual void OnCameraPreCull(ScriptableRenderer renderer, in CameraData cameraData) { }

        public abstract void AddRenderPasses(ScriptableRenderer renderer, ref RenderingData renderingData);

        public virtual void SetupRenderPasses(ScriptableRenderer renderer, in RenderingData renderingData) { }

        public void SetActive(bool active)
        {
            m_Active = active;
        }

        public void Dispose()
        {
            Dispose(true);
            GC.SuppressFinalize(this);
        }

        protected virtual void Dispose(bool disposing) { }

        private void OnEnable()
        {
            Create();
        }

        private void OnValidate()
        {
            Create();
        }
    }
}
