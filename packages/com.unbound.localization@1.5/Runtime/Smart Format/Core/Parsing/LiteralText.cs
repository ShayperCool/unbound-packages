// Copyright (c) Unbound Contributors. Licensed under the MIT License.
using System;

namespace UnityEngine.Localization.SmartFormat.Core.Parsing
{
    public partial class LiteralText : FormatItem
    {
        internal string UnescapedText;

        public LiteralText() { }

        public override void Clear()
        {
            base.Clear();
            UnescapedText = null;
        }

        public override string ToString() => UnescapedText ?? RawText;
    }
}
