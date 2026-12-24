// Copyright (c) 2026 Unbound Engine Contributors
// Licensed under the MIT License. See LICENSE.md in the package root.

using System;
using System.Collections.Generic;
using System.ComponentModel;
using UnityEngine;

namespace UnityEditor.Recorder.Input
{
    [DisplayName("Render Texture Asset")]
    [Serializable]
    public class RenderTextureInputSettings : ImageInputSettings
    {
        [SerializeField]
        internal RenderTexture renderTexture;

        [SerializeField]
        private bool flipFinalOutput;

        [NonSerialized]
        private int m_FallbackWidth;

        [NonSerialized]
        private int m_FallbackHeight;

        public RenderTextureInputSettings()
        {
        }

        protected internal override Type InputType => typeof(RenderTextureInput);

        public RenderTexture RenderTexture
        {
            get => renderTexture;
            set => renderTexture = value;
        }

        public bool FlipFinalOutput
        {
            get => flipFinalOutput;
            set => flipFinalOutput = value;
        }

        public override int OutputWidth
        {
            get => renderTexture != null ? renderTexture.width : m_FallbackWidth;
            set => m_FallbackWidth = value;
        }

        public override int OutputHeight
        {
            get => renderTexture != null ? renderTexture.height : m_FallbackHeight;
            set => m_FallbackHeight = value;
        }

        protected internal override void CheckForErrors(List<string> errors)
        {
            base.CheckForErrors(errors);
            if (errors == null)
                return;

            if (renderTexture == null)
                errors.Add("RenderTextureInputSettings requires a non-null RenderTexture.");
        }
    }
}
