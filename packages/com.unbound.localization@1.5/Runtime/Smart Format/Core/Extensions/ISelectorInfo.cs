// Copyright (c) Unbound Contributors. Licensed under the MIT License.
#pragma warning disable CS0067, CS0108, CS0109, CS0114, CS0169, CS0414, CS0618, CS0649, CS0659, CS0660, CS0661, CS1591
namespace UnityEngine.Localization.SmartFormat.Core.Extensions
{
    public partial interface ISelectorInfo
    {
        object CurrentValue { get; }
        global::UnityEngine.Localization.SmartFormat.Core.Formatting.FormatDetails FormatDetails { get; }
        global::UnityEngine.Localization.SmartFormat.Core.Parsing.Placeholder Placeholder { get; }
        object Result { get; set; }
        int SelectorIndex { get; }
        string SelectorOperator { get; }
        string SelectorText { get; }
    }

}
