// Copyright (c) 2026 Unbound Engine Contributors
// Licensed under the MIT License. See LICENSE.md in the package root.

using System;
using System.ComponentModel;
using UnityEngine;

namespace UnityEditor.Recorder.Input
{
    [DisplayName("Game View")]
    [Serializable]
    public class GameViewInputSettings : StandardImageInputSettings
    {
        [SerializeField]
        private bool flipFinalOutput;

        public GameViewInputSettings()
        {
            OutputResolution.imageHeight = ImageHeight.Window;
        }

        protected internal override Type InputType => typeof(GameViewInput);

        public override bool SupportsTransparent => false;

        public bool FlipFinalOutput
        {
            get => flipFinalOutput;
            set => flipFinalOutput = value;
        }
    }
}
