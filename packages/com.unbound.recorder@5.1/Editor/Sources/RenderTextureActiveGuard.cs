// Copyright (c) 2026 Unbound Engine Contributors
// Licensed under the MIT License. See LICENSE.md in the package root.

using System;
using UnityEngine;

namespace UnityEditor.Recorder
{
    internal readonly struct RenderTextureActiveGuard : IDisposable
    {
        private readonly RenderTexture m_Previous;

        public RenderTextureActiveGuard(RenderTexture target)
        {
            m_Previous = RenderTexture.active;
            RenderTexture.active = target;
        }

        public void Dispose()
        {
            RenderTexture.active = m_Previous;
        }
    }
}
