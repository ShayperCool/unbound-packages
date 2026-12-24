// Copyright (c) 2026 Unbound Engine Contributors
// Licensed under the MIT License. See LICENSE.md in the package root.

using System;
using UnityEditor.Recorder.Input;
using UnityEngine;

namespace UnityEditor.Recorder
{
    [Serializable]
    internal class AOVImageInputSelector : InputSettingsSelector
    {
        [SerializeField]
        public CameraInputSettings cameraInputSettings = new AOVCameraInputSettings();

        public AOVImageInputSelector()
        {
            SelectedFieldName = nameof(cameraInputSettings);
        }

        public ImageInputSettings ImageInputSettings
        {
            get => Selected as ImageInputSettings;
            set => Selected = value;
        }
    }
}
