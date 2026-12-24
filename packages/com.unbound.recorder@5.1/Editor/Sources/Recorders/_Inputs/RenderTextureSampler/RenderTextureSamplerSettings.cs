// Copyright (c) 2026 Unbound Engine Contributors
// Licensed under the MIT License. See LICENSE.md in the package root.

using System;
using System.Collections.Generic;
using System.ComponentModel;
using UnityEngine;

namespace UnityEditor.Recorder.Input
{
    [DisplayName("Texture Sampling")]
    [Serializable]
    public class RenderTextureSamplerSettings : ImageInputSettings
    {
        [SerializeField]
        internal ImageSource source = ImageSource.ActiveCamera;

        [SerializeField]
        private int m_RenderWidth = 1280;

        [SerializeField]
        private int m_RenderHeight = 720;

        [SerializeField]
        private int m_OutputWidth = 1280;

        [SerializeField]
        private int m_OutputHeight = 720;

        [SerializeField]
        internal AspectRatio outputAspectRatio = new AspectRatio();

        [SerializeField]
        private SuperSamplingCount superSampling = SuperSamplingCount.X1;

        [SerializeField]
        internal float superKernelPower = 16.0f;

        [SerializeField]
        internal float superKernelScale = 1.0f;

        [SerializeField]
        private string cameraTag = string.Empty;

        [SerializeField]
        private ColorSpace colorSpace = ColorSpace.Gamma;

        [SerializeField]
        private bool flipFinalOutput;

        public RenderTextureSamplerSettings()
        {
        }

        protected internal override Type InputType => typeof(RenderTextureSampler);

        public int RenderWidth
        {
            get => m_RenderWidth;
            set => m_RenderWidth = value;
        }

        public int RenderHeight
        {
            get => m_RenderHeight;
            set => m_RenderHeight = value;
        }

        public override int OutputWidth
        {
            get => m_OutputWidth;
            set => m_OutputWidth = value;
        }

        public override int OutputHeight
        {
            get => m_OutputHeight;
            set => m_OutputHeight = value;
        }

        public SuperSamplingCount SuperSampling
        {
            get => superSampling;
            set => superSampling = value;
        }

        public string CameraTag
        {
            get => cameraTag;
            set => cameraTag = value ?? string.Empty;
        }

        public ColorSpace ColorSpace
        {
            get => colorSpace;
            set => colorSpace = value;
        }

        public bool FlipFinalOutput
        {
            get => flipFinalOutput;
            set => flipFinalOutput = value;
        }

        protected internal override void CheckForWarnings(List<string> warnings)
        {
            base.CheckForWarnings(warnings);
            if (warnings == null)
                return;

            if (m_RenderWidth < m_OutputWidth || m_RenderHeight < m_OutputHeight)
                warnings.Add("Render resolution is smaller than output resolution; output will be upscaled.");
        }
    }
}
