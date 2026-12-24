// Copyright (c) 2026 Unbound Engine Contributors
// Licensed under the MIT License. See LICENSE.md in the package root.

using System;
using UnityEngine;

namespace UnityEditor.Recorder
{
    [Serializable]
    internal class AspectRatio
    {
        [SerializeField]
        private float m_CustomAspectX = 1.0f;

        [SerializeField]
        private float m_CustomAspectY = 1.0f;

        [SerializeField]
        private ImageAspect m_ImageAspect = ImageAspect.a16x9;

        public ImageAspect ImageAspect
        {
            get => m_ImageAspect;
            set => m_ImageAspect = value;
        }

        public float CustomAspectX
        {
            get => m_CustomAspectX;
            set => m_CustomAspectX = Mathf.Max(0.001f, value);
        }

        public float CustomAspectY
        {
            get => m_CustomAspectY;
            set => m_CustomAspectY = Mathf.Max(0.001f, value);
        }

        public float GetAspect()
        {
            switch (m_ImageAspect)
            {
                case ImageAspect.a16x9: return 16.0f / 9.0f;
                case ImageAspect.a16x10: return 16.0f / 10.0f;
                case ImageAspect.a19x10: return 19.0f / 10.0f;
                case ImageAspect.a5x4: return 5.0f / 4.0f;
                case ImageAspect.a4x3: return 4.0f / 3.0f;
                case ImageAspect.a3x2: return 3.0f / 2.0f;
                case ImageAspect.a1x1: return 1.0f;
                default: return m_CustomAspectY > 0.0f ? m_CustomAspectX / m_CustomAspectY : 1.0f;
            }
        }
    }
}
