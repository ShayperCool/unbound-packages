// Copyright (c) 2026 Unbound Engine Contributors
// Licensed under the MIT License. See LICENSE.md in the package root.

using System;
using System.Collections.Generic;
using UnityEngine;

namespace UnityEditor.Recorder.Input
{
    public enum SuperSamplingCount
    {
        X1 = 1,
        X2 = 2,
        X4 = 4,
        X8 = 8,
        X16 = 16
    }

    [Serializable]
    public abstract class ImageInputSettings : RecorderInputSettings
    {
        private bool m_RecordTransparency;

        public abstract int OutputWidth { get; set; }
        public abstract int OutputHeight { get; set; }

        public virtual bool SupportsTransparent => true;

        public bool RecordTransparency
        {
            get => m_RecordTransparency;
            set => m_RecordTransparency = value;
        }

        internal virtual bool AllowTransparency => SupportsTransparent;
    }

    [Serializable]
    public abstract class StandardImageInputSettings : ImageInputSettings
    {
        [SerializeField]
        private OutputResolution m_OutputResolution = new OutputResolution();

        internal OutputResolution OutputResolution => m_OutputResolution ?? (m_OutputResolution = new OutputResolution());

        public override int OutputWidth
        {
            get => OutputResolution.GetWidth();
            set => OutputResolution.SetWidth(value);
        }

        public override int OutputHeight
        {
            get => OutputResolution.GetHeight();
            set => OutputResolution.SetHeight(value);
        }

        protected internal override void CheckForErrors(List<string> errors)
        {
            base.CheckForErrors(errors);
            if (errors == null)
                return;

            if (OutputWidth <= 0 || OutputHeight <= 0)
                errors.Add("Output resolution width and height must be positive.");
        }

        protected internal override void CheckForWarnings(List<string> warnings)
        {
            base.CheckForWarnings(warnings);
            if (warnings == null)
                return;

            if (OutputHeight > (int)OutputResolution.maxSupportedHeight)
                warnings.Add($"Output height ({OutputHeight}) exceeds recommended maximum ({(int)OutputResolution.maxSupportedHeight}).");
        }
    }
}
