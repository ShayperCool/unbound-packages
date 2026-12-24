// Copyright (c) Unbound Contributors. Licensed under the MIT License.
#pragma warning disable CS0067, CS0108, CS0109, CS0114, CS0169, CS0414, CS0618, CS0649, CS0659, CS0660, CS0661, CS1591
namespace UnityEngine.Localization.SmartFormat.Core.Output
{
    public partial interface IOutput
    {
        void Write(string text, int startIndex, int length, global::UnityEngine.Localization.SmartFormat.Core.Extensions.IFormattingInfo formattingInfo);
        void Write(string text, global::UnityEngine.Localization.SmartFormat.Core.Extensions.IFormattingInfo formattingInfo);
    }

}
