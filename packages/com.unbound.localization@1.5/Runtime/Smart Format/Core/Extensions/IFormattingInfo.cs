// Copyright (c) Unbound Contributors. Licensed under the MIT License.
#pragma warning disable CS0067, CS0108, CS0109, CS0114, CS0169, CS0414, CS0618, CS0649, CS0659, CS0660, CS0661, CS1591
namespace UnityEngine.Localization.SmartFormat.Core.Extensions
{
    public partial interface IFormattingInfo
    {
        int Alignment { get; }
        object CurrentValue { get; }
        global::UnityEngine.Localization.SmartFormat.Core.Parsing.Format Format { get; }
        global::UnityEngine.Localization.SmartFormat.Core.Formatting.FormatDetails FormatDetails { get; }
        string FormatterOptions { get; }
        global::UnityEngine.Localization.SmartFormat.Core.Parsing.Placeholder Placeholder { get; }
        global::UnityEngine.Localization.SmartFormat.Core.Formatting.FormattingException FormattingException(string issue, global::UnityEngine.Localization.SmartFormat.Core.Parsing.FormatItem problemItem = default, int startIndex = -1);
        void Write(string text);
        void Write(string text, int startIndex, int length);
        void Write(global::UnityEngine.Localization.SmartFormat.Core.Parsing.Format format, object value);
    }

}
