// Copyright (c) Unbound Contributors. Licensed under the MIT License.
#pragma warning disable CS0067, CS0108, CS0109, CS0114, CS0169, CS0414, CS0618, CS0649, CS0659, CS0660, CS0661, CS1591
namespace UnityEngine.Localization.SmartFormat.Utilities
{
    public static partial class CommonLanguagesTimeTextInfo
    {
        public static global::UnityEngine.Localization.SmartFormat.Utilities.TimeTextInfo English { get => default; }
        public static global::UnityEngine.Localization.SmartFormat.Utilities.TimeTextInfo GetTimeTextInfo(string twoLetterIsoLanguageName) { return default; }
    }

    [global::System.Flags]
    public enum TimeSpanFormatOptions
    {
        InheritDefaults = 0,
        Abbreviate = 1,
        AbbreviateOff = 2,
        LessThan = 4,
        LessThanOff = 8,
        TruncateShortest = 16,
        TruncateAuto = 32,
        TruncateFill = 64,
        TruncateFull = 128,
        RangeMilliSeconds = 256,
        RangeSeconds = 512,
        RangeMinutes = 1024,
        RangeHours = 2048,
        RangeDays = 4096,
        RangeWeeks = 8192,
    }

    public partial class TimeTextInfo
    {
        public TimeTextInfo(string week, string day, string hour, string minute, string second, string millisecond, string lessThan) {}
        public TimeTextInfo(global::UnityEngine.Localization.SmartFormat.Utilities.PluralRules.PluralRuleDelegate pluralRule, string[] week, string[] day, string[] hour, string[] minute, string[] second, string[] millisecond, string[] w, string[] d, string[] h, string[] m, string[] s, string[] ms, string lessThan) {}
        public string GetLessThanText(string minimumValue) { return default; }
        public virtual string GetUnitText(global::UnityEngine.Localization.SmartFormat.Utilities.TimeSpanFormatOptions unit, int value, bool abbr) { return default; }
    }

}
