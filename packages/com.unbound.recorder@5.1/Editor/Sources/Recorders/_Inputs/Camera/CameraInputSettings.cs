// Copyright (c) 2026 Unbound Engine Contributors
// Licensed under the MIT License. See LICENSE.md in the package root.

using System;
using System.Collections.Generic;
using System.ComponentModel;
using UnityEngine;

namespace UnityEditor.Recorder.Input
{
    [DisplayName("Targeted Camera")]
    [Serializable]
    public class CameraInputSettings : StandardImageInputSettings
    {
        [SerializeField]
        private ImageSource source = ImageSource.MainCamera;

        [SerializeField]
        private string cameraTag = string.Empty;

        [SerializeField]
        private bool flipFinalOutput;

        [SerializeField]
        private bool captureUI;

        public CameraInputSettings()
        {
        }

        protected internal override Type InputType => typeof(CameraInput);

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

        public bool CaptureUI
        {
            get => captureUI;
            set => captureUI = value;
        }

        protected internal override void CheckForErrors(List<string> errors)
        {
            base.CheckForErrors(errors);
            if (errors == null)
                return;

            if (source == ImageSource.TaggedCamera && string.IsNullOrEmpty(cameraTag))
                errors.Add("Camera tag cannot be empty when Source is TaggedCamera.");
        }
    }
}
