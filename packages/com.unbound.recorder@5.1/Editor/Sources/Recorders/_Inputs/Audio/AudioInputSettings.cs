// Copyright (c) 2026 Unbound Engine Contributors
// Licensed under the MIT License. See LICENSE.md in the package root.

using System;
using System.ComponentModel;
using UnityEngine;

namespace UnityEditor.Recorder.Input
{
    [DisplayName("Audio")]
    [Serializable]
    public class AudioInputSettings : RecorderInputSettings
    {
        [SerializeField]
        private bool preserveAudio = true;

        public AudioInputSettings()
        {
        }

        protected internal override Type InputType => typeof(AudioInput);

        public bool PreserveAudio
        {
            get => preserveAudio;
            set => preserveAudio = value;
        }
    }
}
