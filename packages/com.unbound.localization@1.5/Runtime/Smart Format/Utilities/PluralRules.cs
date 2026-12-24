// Copyright (c) Unbound Contributors. Licensed under the MIT License.
using System;
using System.Collections.Generic;

namespace UnityEngine.Localization.SmartFormat.Utilities
{
    public static partial class PluralRules
    {
        public delegate int PluralRuleDelegate(decimal value, int pluralCount);

        public static readonly Dictionary<string, PluralRuleDelegate> IsoLangToDelegate = BuildRules();

        private static Dictionary<string, PluralRuleDelegate> BuildRules()
        {
            PluralRuleDelegate singularOne = (n, c) =>
            {
                if (c <= 1) return 0;
                if (c >= 3)
                {
                    if (n == 0m) return 0;
                    if (n == 1m) return 1;
                    return 2;
                }
                return n == 1m ? 0 : 1;
            };
            PluralRuleDelegate frenchLike = (n, c) =>
            {
                if (c <= 1) return 0;
                if (c >= 3)
                {
                    if (n == 0m) return 0;
                    if (n == 1m) return 1;
                    return 2;
                }
                return (n == 0m || n == 1m) ? 0 : 1;
            };
            PluralRuleDelegate eastAsian = (n, c) =>
            {
                if (c >= 2 && n == 0m) return 0;
                return c >= 2 ? 1 : 0;
            };
            PluralRuleDelegate slavic = (n, c) =>
            {
                if (c <= 1) return 0;
                if (c == 2) return n == 1m ? 0 : 1;
                long i = Math.Abs((long)n);
                long mod10 = i % 10;
                long mod100 = i % 100;
                if (n == i && mod10 == 1 && mod100 != 11) return 0;
                if (n == i && mod10 >= 2 && mod10 <= 4 && (mod100 < 12 || mod100 > 14)) return 1;
                return Math.Min(2, c - 1);
            };
            PluralRuleDelegate polish = (n, c) =>
            {
                if (c <= 1) return 0;
                if (n == 1m) return 0;
                long i = Math.Abs((long)n);
                long mod10 = i % 10;
                long mod100 = i % 100;
                if (n == i && mod10 >= 2 && mod10 <= 4 && (mod100 < 12 || mod100 > 14)) return 1;
                return Math.Min(2, c - 1);
            };
            PluralRuleDelegate czechSlovak = (n, c) =>
            {
                if (c <= 1) return 0;
                if (n == 1m) return 0;
                if (n >= 2m && n <= 4m && n == Math.Truncate(n)) return 1;
                return Math.Min(2, c - 1);
            };
            PluralRuleDelegate arabic = (n, c) =>
            {
                if (c <= 1) return 0;
                if (n == 0m) return 0;
                if (n == 1m) return Math.Min(1, c - 1);
                if (n == 2m) return Math.Min(2, c - 1);
                long mod100 = Math.Abs((long)n) % 100;
                if (mod100 >= 3 && mod100 <= 10) return Math.Min(3, c - 1);
                if (mod100 >= 11) return Math.Min(4, c - 1);
                return Math.Min(5, c - 1);
            };

            var dict = new Dictionary<string, PluralRuleDelegate>(StringComparer.OrdinalIgnoreCase);
            foreach (var lang in new[] { "en", "de", "nl", "sv", "da", "no", "nb", "nn", "fo", "es", "pt", "it", "bg", "el", "fi", "et", "he", "eo", "hu", "tr", "ca", "eu", "af", "sq", "sw" })
                dict[lang] = singularOne;
            foreach (var lang in new[] { "fr", "hi", "hy", "am", "bn", "fa", "gu", "kn", "mr", "zu" })
                dict[lang] = frenchLike;
            foreach (var lang in new[] { "ja", "zh", "ko", "vi", "th", "id", "ms", "lo", "my", "km" })
                dict[lang] = eastAsian;
            foreach (var lang in new[] { "ru", "uk", "be", "sr", "hr", "bs" })
                dict[lang] = slavic;
            dict["pl"] = polish;
            dict["cs"] = czechSlovak;
            dict["sk"] = czechSlovak;
            dict["ar"] = arabic;
            return dict;
        }

        public static PluralRuleDelegate GetPluralRule(string twoLetterIsoLanguageName)
        {
            if (!string.IsNullOrEmpty(twoLetterIsoLanguageName) &&
                IsoLangToDelegate.TryGetValue(twoLetterIsoLanguageName, out var rule))
            {
                return rule;
            }
            return IsoLangToDelegate["en"];
        }
    }
}
