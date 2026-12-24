// Copyright (c) Unbound Contributors. Licensed under the MIT License.
using System;

namespace UnityEngine.Localization.SmartFormat.Core.Parsing
{
    public partial class ParsingErrorEventArgs : EventArgs
    {
        public ParsingErrors Errors { get; }
        public bool ThrowsException { get; }

        internal ParsingErrorEventArgs(ParsingErrors errors, bool throwsException)
        {
            Errors = errors;
            ThrowsException = throwsException;
        }
    }
}
