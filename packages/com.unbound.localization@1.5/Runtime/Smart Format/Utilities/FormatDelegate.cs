// Copyright (c) Unbound Contributors. Licensed under the MIT License.
#pragma warning disable CS0067, CS0108, CS0109, CS0114, CS0169, CS0414, CS0618, CS0649, CS0659, CS0660, CS0661, CS1591
namespace UnityEngine.Localization.SmartFormat.Utilities
{
    public partial class FormatDelegate : global::System.IFormattable
    {
        public FormatDelegate(global::System.Func<string, global::System.IFormatProvider, string> getFormat) {}
        public FormatDelegate(global::System.Func<string, string> getFormat) {}
        public string ToString(string format, global::System.IFormatProvider formatProvider) { return default; }
    }

}
