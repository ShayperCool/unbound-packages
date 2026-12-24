// Copyright (c) 2026 Unbound Engine Contributors
// Licensed under the MIT License. See LICENSE.md in the package root.

using System;
using UnityEngine;

namespace UnityEditor.Recorder
{
    internal class TextureFlipper : IDisposable
    {
        private Material m_Material;
        private RenderTexture m_WorkTexture;
        private bool m_Disposed;

        public RenderTexture Flip(RenderTexture source)
        {
            if (source == null)
                return null;

            EnsureResources(source);
            if (m_Material != null)
            {
                m_Material.EnableKeyword("VERTICAL_FLIP");
                m_Material.DisableKeyword("SRGB_CONVERSION");
                m_Material.DisableKeyword("LINEAR_CONVERSION");
                Graphics.Blit(source, m_WorkTexture, m_Material);
            }
            else
            {
                Graphics.Blit(source, m_WorkTexture, new Vector2(1.0f, -1.0f), new Vector2(0.0f, 1.0f));
            }
            return m_WorkTexture;
        }

        private void EnsureResources(RenderTexture source)
        {
            if (m_Material == null)
            {
                var shader = Shader.Find("Hidden/RenderTextureCopy");
                if (shader != null)
                    m_Material = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
            }

            if (m_WorkTexture == null ||
                m_WorkTexture.width != source.width ||
                m_WorkTexture.height != source.height ||
                m_WorkTexture.graphicsFormat != source.graphicsFormat)
            {
                ReleaseWorkTexture();
                var desc = source.descriptor;
                desc.depthBufferBits = 0;
                desc.msaaSamples = 1;
                m_WorkTexture = new RenderTexture(desc) { hideFlags = HideFlags.HideAndDontSave };
                m_WorkTexture.Create();
            }
        }

        private void ReleaseWorkTexture()
        {
            if (m_WorkTexture != null)
            {
                m_WorkTexture.Release();
                UnityHelpers.Destroy(m_WorkTexture);
                m_WorkTexture = null;
            }
        }

        public void Dispose()
        {
            if (m_Disposed)
                return;
            m_Disposed = true;
            ReleaseWorkTexture();
            if (m_Material != null)
            {
                UnityHelpers.Destroy(m_Material);
                m_Material = null;
            }
        }
    }
}
