// Copyright (c) Unbound Contributors. Licensed under the MIT License.
using System;

namespace UnityEngine.Localization.SmartFormat
{
    public partial class FormattingErrorEventArgs : EventArgs
    {
        public string Placeholder { get; }
        public int ErrorIndex { get; }
        public bool IgnoreError { get; }

        internal FormattingErrorEventArgs(string placeholder, int errorIndex, bool ignoreError)
        {
            Placeholder = placeholder;
            ErrorIndex = errorIndex;
            IgnoreError = ignoreError;
        }
    }
}
