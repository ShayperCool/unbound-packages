// Copyright (c) 2026 Unbound Engine Contributors
// Licensed under the MIT License. See LICENSE.md in the package root.

using System;
using UnityEngine;

namespace UnityEditor.Recorder
{
    internal class PostProcessor : IDisposable
    {
        private Material m_Material;
        private RenderTexture m_Output;
        private bool m_Disposed;

        public RenderTexture Process(RenderTexture source, bool convertToSrgb, bool dropAlpha, bool flipY)
        {
            if (source == null)
                return null;

            if (!convertToSrgb && !dropAlpha && !flipY)
                return source;

            EnsureResources(source);
            if (m_Material == null)
            {
                Graphics.Blit(source, m_Output);
                return m_Output;
            }

            SetKeyword(m_Material, "CONVERT_TO_SRGB", convertToSrgb);
            SetKeyword(m_Material, "DROP_ALPHA", dropAlpha);
            SetKeyword(m_Material, "FLIP_Y", flipY);
            Graphics.Blit(source, m_Output, m_Material);
            return m_Output;
        }

        private void EnsureResources(RenderTexture source)
        {
            if (m_Material == null)
            {
                var shader = Shader.Find("Hidden/Recorder/PostProcessor");
                if (shader != null)
                    m_Material = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
            }

            if (m_Output == null ||
                m_Output.width != source.width ||
                m_Output.height != source.height ||
                m_Output.graphicsFormat != source.graphicsFormat)
            {
                ReleaseOutput();
                var desc = source.descriptor;
                desc.depthBufferBits = 0;
                desc.msaaSamples = 1;
                m_Output = new RenderTexture(desc) { hideFlags = HideFlags.HideAndDontSave };
                m_Output.Create();
            }
        }

        private static void SetKeyword(Material mat, string keyword, bool enabled)
        {
            if (enabled)
                mat.EnableKeyword(keyword);
            else
                mat.DisableKeyword(keyword);
        }

        private void ReleaseOutput()
        {
            if (m_Output != null)
            {
                m_Output.Release();
                UnityHelpers.Destroy(m_Output);
                m_Output = null;
            }
        }

        public void Dispose()
        {
            if (m_Disposed)
                return;
            m_Disposed = true;
            ReleaseOutput();
            if (m_Material != null)
            {
                UnityHelpers.Destroy(m_Material);
                m_Material = null;
            }
        }
    }
}
