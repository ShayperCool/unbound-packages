// Copyright (c) 2026 Unbound Engine Contributors
// Licensed under the MIT License. See LICENSE.md in the package root.

using System;
using UnityEditor.Recorder.Input;
using UnityEngine;

namespace UnityEditor.Recorder
{
    [Serializable]
    public class ImageInputSelector : InputSettingsSelector
    {
        [SerializeField]
        public GameViewInputSettings gameViewInputSettings = new GameViewInputSettings();

        [SerializeField]
        public CameraInputSettings cameraInputSettings = new CameraInputSettings();

        [SerializeField]
        public Camera360InputSettings camera360InputSettings = new Camera360InputSettings();

        [SerializeField]
        public RenderTextureInputSettings renderTextureInputSettings = new RenderTextureInputSettings();

        [SerializeField]
        public RenderTextureSamplerSettings renderTextureSamplerSettings = new RenderTextureSamplerSettings();

        public ImageInputSelector()
        {
            SelectedFieldName = nameof(gameViewInputSettings);
        }

        public ImageInputSettings ImageInputSettings
        {
            get => Selected as ImageInputSettings;
            set => Selected = value;
        }
    }

    [Serializable]
    internal class UTJImageInputSelector : InputSettingsSelector
    {
        [SerializeField]
        public CameraInputSettings cameraInputSettings = new CameraInputSettings();

        [SerializeField]
        public RenderTextureInputSettings renderTextureInputSettings = new RenderTextureInputSettings();

        [SerializeField]
        public RenderTextureSamplerSettings renderTextureSamplerSettings = new RenderTextureSamplerSettings();

        public UTJImageInputSelector()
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
