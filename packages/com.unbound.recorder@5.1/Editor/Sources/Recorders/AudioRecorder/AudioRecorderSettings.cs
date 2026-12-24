// Copyright (c) 2026 Unbound Engine Contributors
// Licensed under the MIT License. See LICENSE.md in the package root.

using System.Collections.Generic;
using UnityEditor.Recorder.Input;
using UnityEngine;

namespace UnityEditor.Recorder
{
    [RecorderSettings(typeof(AudioRecorder), "Audio")]
    public class AudioRecorderSettings : RecorderSettings
    {
        [SerializeField]
        private AudioInputSettings m_AudioInputSettings = new AudioInputSettings();

        public AudioRecorderSettings()
        {
            FileNameGenerator.FileName = "audio_" + DefaultWildcard.Take;
        }

        public override IEnumerable<RecorderInputSettings> InputsSettings
        {
            get
            {
                if (m_AudioInputSettings == null)
                    m_AudioInputSettings = new AudioInputSettings();
                yield return m_AudioInputSettings;
            }
        }

        protected internal override string Extension => "wav";

        protected internal override void GetErrors(List<string> errors)
        {
            base.GetErrors(errors);
            if (errors == null)
                return;

            var mode = AudioSettings.speakerMode;
            if (mode != AudioSpeakerMode.Mono && mode != AudioSpeakerMode.Stereo)
                errors.Add($"Audio Recorder only supports Mono or Stereo speaker mode (current: {mode}).");
        }
    }
}
