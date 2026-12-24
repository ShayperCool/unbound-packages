// Copyright (c) Unbound Contributors. Licensed under the MIT License.
using System;
using System.IO;
using UnityEngine.Localization.SmartFormat.Core.Extensions;

namespace UnityEngine.Localization.SmartFormat.Core.Output
{
    public partial class TextWriterOutput : IOutput
    {
        public TextWriter Output { get; }

        public TextWriterOutput(TextWriter output)
        {
            Output = output ?? throw new ArgumentNullException(nameof(output));
        }

        public void Write(string text, IFormattingInfo formattingInfo)
        {
            if (text != null)
                Output.Write(text);
        }

        public void Write(string text, int startIndex, int length, IFormattingInfo formattingInfo)
        {
            if (text != null && length > 0)
                Output.Write(text.AsSpan(startIndex, length));
        }
    }
}
