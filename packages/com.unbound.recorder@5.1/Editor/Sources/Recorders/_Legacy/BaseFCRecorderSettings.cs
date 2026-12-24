// Copyright (c) 2026 Unbound Engine Contributors
// Licensed under the MIT License. See LICENSE.md in the package root.

using System;
using System.Collections.Generic;
using UnityEditor.Recorder.Input;
using UnityEngine;

namespace UnityEditor.Recorder.FrameCapturer
{
    [Obsolete("The legacy recorders are deprecated")]
    public abstract class BaseFCRecorderSettings : RecorderSettings
    {
        [SerializeField]
        internal UTJImageInputSelector m_ImageInputSelector = new UTJImageInputSelector();

        public ImageInputSettings imageInputSettings
        {
            get => EnsureSelector().ImageInputSettings;
            set => EnsureSelector().ImageInputSettings = value;
        }

        public override IEnumerable<RecorderInputSettings> InputsSettings
        {
            get
            {
                var input = imageInputSettings;
                if (input != null)
                    yield return input;
            }
        }

        private UTJImageInputSelector EnsureSelector()
        {
            if (m_ImageInputSelector == null)
                m_ImageInputSelector = new UTJImageInputSelector();
            return m_ImageInputSelector;
        }
    }
}
