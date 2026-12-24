// Copyright (c) 2026 Unbound Engine Contributors
// Licensed under the MIT License. See LICENSE.md in the package root.

using System;

namespace UnityEditor.Recorder.Encoder
{
    [AttributeUsage(AttributeTargets.Class, Inherited = false)]
    public class EncoderSettingsAttribute : Attribute
    {
        internal Type encoderType { get; }

        public EncoderSettingsAttribute(Type encoderType)
        {
            this.encoderType = encoderType;
        }
    }
}
