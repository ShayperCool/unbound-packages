// Copyright (c) 2026 Unbound Engine Contributors
// Licensed under the MIT License. See LICENSE.md in the package root.

using System;
using UnityEngine;

namespace UnityEditor.Recorder
{
    [Serializable]
    internal class OutputResolution
    {
        [SerializeField]
        private int m_CustomWidth = 1024;

        [SerializeField]
        private int m_CustomHeight = 1024;

        [SerializeField]
        internal ImageHeight imageHeight = ImageHeight.x720p_HD;

        [SerializeField]
        internal ImageHeight maxSupportedHeight = ImageHeight.x4320p_8K;

        [SerializeField]
        private AspectRatio m_AspectRatio = new AspectRatio();

        public AspectRatio AspectRatio => m_AspectRatio ?? (m_AspectRatio = new AspectRatio());

        public int GetWidth()
        {
            if (imageHeight == ImageHeight.Custom)
                return m_CustomWidth;

            if (imageHeight == ImageHeight.Window)
            {
                Input.GameViewSize.GetGameRenderSize(out int gw, out _);
                return gw > 0 ? gw : m_CustomWidth;
            }

            int h = (int)imageHeight;
            return Mathf.Max(1, Mathf.RoundToInt(h * AspectRatio.GetAspect()));
        }

        public int GetHeight()
        {
            if (imageHeight == ImageHeight.Custom)
                return m_CustomHeight;

            if (imageHeight == ImageHeight.Window)
            {
                Input.GameViewSize.GetGameRenderSize(out _, out int gh);
                return gh > 0 ? gh : m_CustomHeight;
            }

            return (int)imageHeight;
        }

        public void SetWidth(int width)
        {
            if (imageHeight != ImageHeight.Custom)
            {
                m_CustomHeight = GetHeight();
                imageHeight = ImageHeight.Custom;
            }
            m_CustomWidth = width;
        }

        public void SetHeight(int height)
        {
            if (imageHeight != ImageHeight.Custom)
            {
                m_CustomWidth = GetWidth();
                imageHeight = ImageHeight.Custom;
            }
            m_CustomHeight = height;
        }
    }
}
