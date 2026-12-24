// Copyright (c) 2026 Unbound Engine Contributors
// Licensed under the MIT License. See LICENSE.md in the package root.

using System;
using UnityEngine;

namespace UnityEditor.Recorder
{
    public abstract class BaseRenderTextureInput : RecorderInput
    {
        public int OutputWidth { get; protected set; }
        public int OutputHeight { get; protected set; }

        protected internal RenderTexture OutputRenderTexture { get; set; }

        [Obsolete]
        protected internal Texture2D ReadbackTexture { get; set; }

        protected void ReleaseBuffer()
        {
            if (OutputRenderTexture != null)
            {
                if (OutputRenderTexture == RenderTexture.active)
                    RenderTexture.active = null;
                OutputRenderTexture.Release();
                UnityHelpers.Destroy(OutputRenderTexture);
                OutputRenderTexture = null;
            }

#pragma warning disable CS0612
            if (ReadbackTexture != null)
            {
                UnityHelpers.Destroy(ReadbackTexture);
                ReadbackTexture = null;
            }
#pragma warning restore CS0612
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
                ReleaseBuffer();
            base.Dispose(disposing);
        }
    }
}
