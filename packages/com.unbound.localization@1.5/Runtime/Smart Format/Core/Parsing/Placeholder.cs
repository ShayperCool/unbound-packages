// Copyright (c) Unbound Contributors. Licensed under the MIT License.
using System;
using System.Collections.Generic;

namespace UnityEngine.Localization.SmartFormat.Core.Parsing
{
    public partial class Placeholder : FormatItem
    {
        public int NestedDepth { get; set; }
        public List<Selector> Selectors { get; } = new List<Selector>();
        public int Alignment { get; set; }
        public string FormatterName { get; set; } = string.Empty;
        public string FormatterOptions { get; set; } = string.Empty;
        public Format Format { get; set; }

        public Placeholder() { }

        public override void Clear()
        {
            base.Clear();
            NestedDepth = 0;
            Selectors.Clear();
            Alignment = 0;
            FormatterName = string.Empty;
            FormatterOptions = string.Empty;
            Format = null;
        }

        public void ReleaseToPool() { }

        public override string ToString() => RawText;
    }
}
