// Copyright (c) 2026 Unbound Engine Contributors
// Licensed under the MIT License. See LICENSE.md in the package root.

using System;
using System.Collections.Generic;
using System.ComponentModel;
using UnityEngine;

namespace UnityEditor.Recorder.Input
{
    [DisplayName("360 View")]
    [Serializable]
    public class Camera360InputSettings : ImageInputSettings
    {
        [SerializeField]
        private ImageSource source = ImageSource.MainCamera;

        [SerializeField]
        private string cameraTag = string.Empty;

        [SerializeField]
        private bool flipFinalOutput;

        [SerializeField]
        private bool renderStereo = true;

        [SerializeField]
        private float stereoSeparation = 0.065f;

        [SerializeField]
        private int mapSize = 1024;

        [SerializeField]
        private int m_OutputWidth = 1024;

        [SerializeField]
        private int m_OutputHeight = 2048;

        public Camera360InputSettings()
        {
        }

        protected internal override Type InputType => typeof(Camera360Input);

        public ImageSource Source
        {
            get => source;
            set => source = value;
        }

        public string CameraTag
        {
            get => cameraTag;
            set => cameraTag = value ?? string.Empty;
        }

        public bool FlipFinalOutput
        {
            get => flipFinalOutput;
            set => flipFinalOutput = value;
        }

        public bool RenderStereo
        {
            get => renderStereo;
            set => renderStereo = value;
        }

        public float StereoSeparation
        {
            get => stereoSeparation;
            set => stereoSeparation = value;
        }

        public int MapSize
        {
            get => mapSize;
            set => mapSize = value;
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

        protected internal override void CheckForErrors(List<string> errors)
        {
            base.CheckForErrors(errors);
            if (errors == null)
                return;

            if (m_OutputWidth <= 0 || m_OutputHeight <= 0)
                errors.Add("360 View output width and height must be positive.");

            if (mapSize <= 0 || (mapSize & (mapSize - 1)) != 0)
                errors.Add("360 View cubemap MapSize must be a positive power of two.");

            if (source == ImageSource.TaggedCamera && string.IsNullOrEmpty(cameraTag))
                errors.Add("Camera tag cannot be empty when Source is TaggedCamera.");
        }
    }
}
