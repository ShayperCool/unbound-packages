// Copyright (c) Unbound Contributors. Licensed under the MIT License.
using System;
using System.Collections.Generic;
using UnityEngine.Localization.SmartFormat.Core.Extensions;
using UnityEngine.Localization.SmartFormat.Core.Parsing;

namespace UnityEngine.Localization.SmartFormat.Core.Formatting
{
    public partial class FormattingInfo : IFormattingInfo, ISelectorInfo
    {
        public FormattingInfo Parent { get; private set; }
        public Selector Selector { get; set; }
        public FormatDetails FormatDetails { get; private set; }
        public object CurrentValue { get; set; }
        public Placeholder Placeholder { get; private set; }
        public Format Format { get; private set; }
        public List<FormattingInfo> Children { get; } = new List<FormattingInfo>();
        public object Result { get; set; }

        public int Alignment
        {
            get => Placeholder != null ? Placeholder.Alignment : 0;
            set
            {
                if (Placeholder != null)
                    Placeholder.Alignment = value;
            }
        }

        public string FormatterOptions => Placeholder != null ? Placeholder.FormatterOptions : string.Empty;
        public string SelectorText => Selector != null ? Selector.RawText : string.Empty;
        public int SelectorIndex => Selector != null ? Selector.SelectorIndex : 0;
        public string SelectorOperator => Selector != null ? Selector.Operator : string.Empty;

        public FormattingInfo() { }

        public void Init(FormatDetails formatDetails, Format format, object currentValue)
        {
            Init((FormattingInfo)null, formatDetails, format, currentValue);
        }

        public void Init(FormattingInfo parent, FormatDetails formatDetails, Format format, object currentValue)
        {
            Parent = parent;
            FormatDetails = formatDetails;
            Format = format;
            Placeholder = null;
            CurrentValue = currentValue;
            Selector = null;
            Result = null;
            Children.Clear();
        }

        public void Init(FormattingInfo parent, FormatDetails formatDetails, Placeholder placeholder, object currentValue)
        {
            Parent = parent;
            FormatDetails = formatDetails;
            Placeholder = placeholder;
            Format = placeholder?.Format;
            CurrentValue = currentValue;
            Selector = null;
            Result = null;
            Children.Clear();
        }

        public FormattingInfo CreateChild(Format format, object currentValue)
        {
            var child = SmartFormatter.RentFormattingInfo();
            child.Init(this, FormatDetails, format, currentValue);
            Children.Add(child);
            return child;
        }

        public FormattingInfo CreateChild(Placeholder placeholder)
        {
            var child = SmartFormatter.RentFormattingInfo();
            child.Init(this, FormatDetails, placeholder, CurrentValue);
            Children.Add(child);
            return child;
        }

        public void Write(string text)
        {
            FormatDetails?.Output?.Write(text, this);
        }

        public void Write(string text, int startIndex, int length)
        {
            FormatDetails?.Output?.Write(text, startIndex, length, this);
        }

        public void Write(Format format, object value)
        {
            if (format == null || FormatDetails?.Formatter == null)
                return;
            var child = CreateChild(format, value);
            FormatDetails.Formatter.Format(child);
        }

        public FormattingException FormattingException(string issue, FormatItem problemItem = null, int startIndex = -1)
        {
            if (problemItem == null)
                problemItem = (FormatItem)Format ?? Placeholder;
            if (startIndex < 0 && problemItem != null)
                startIndex = problemItem.startIndex;
            return new FormattingException(problemItem, issue, startIndex);
        }

        public void ReleaseToPool()
        {
            for (int i = 0; i < Children.Count; i++)
                Children[i].ReleaseToPool();
            Children.Clear();
            Parent = null;
            Selector = null;
            FormatDetails = null;
            CurrentValue = null;
            Placeholder = null;
            Format = null;
            Result = null;
            SmartFormatter.ReturnFormattingInfo(this);
        }
    }
}
