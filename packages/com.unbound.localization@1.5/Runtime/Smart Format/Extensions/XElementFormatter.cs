// Copyright (c) Unbound Contributors. Licensed under the MIT License.
#pragma warning disable CS0067, CS0108, CS0109, CS0114, CS0169, CS0414, CS0618, CS0649, CS0659, CS0660, CS0661, CS1591
namespace UnityEngine.Localization.SmartFormat.Extensions
{
    [global::System.Serializable]
    public partial class XElementFormatter : global::UnityEngine.Localization.SmartFormat.Core.Extensions.FormatterBase
    {
        private static readonly string[] k_DefaultNames = { "xml", "x" };

        public override string[] DefaultNames => k_DefaultNames;
        public XElementFormatter() {}
        public override bool TryEvaluateFormat(global::UnityEngine.Localization.SmartFormat.Core.Extensions.IFormattingInfo formattingInfo) { return false; }
    }
}
