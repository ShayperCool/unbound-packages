// Copyright (c) Unbound Contributors. Licensed under the MIT License.
using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine.Localization.Settings;
using UnityEngine.Localization.SmartFormat.Core.Parsing;

namespace UnityEngine.Localization.Tables
{
    [Serializable]
    public partial class StringTable : DetailedLocalizationTable<StringTableEntry>
    {
        public StringTable() { }

        public override StringTableEntry CreateTableEntry() => new StringTableEntry();

        public string GenerateCharacterSet()
        {
            var settings = LocalizationSettings.Instance;
            var formatter = settings?.GetStringDatabase()?.SmartFormatter;
            var chars = new HashSet<char>();

            foreach (var entry in Values)
            {
                if (entry == null)
                    continue;
                string val = entry.Value;
                if (string.IsNullOrEmpty(val))
                    continue;

                if (entry.IsSmart && formatter != null)
                {
                    var format = formatter.Parser.ParseFormat(val, null);
                    CollectFormatLiterals(format, chars);
                }
                else
                {
                    for (int i = 0; i < val.Length; i++)
                        chars.Add(val[i]);
                }
            }

            if (chars.Count == 0)
                return string.Empty;

            var sorted = new char[chars.Count];
            chars.CopyTo(sorted);
            Array.Sort(sorted);
            return new string(sorted);
        }

        private static void CollectFormatLiterals(Format format, HashSet<char> chars)
        {
            if (format == null || format.Items == null)
                return;
            for (int i = 0; i < format.Items.Count; i++)
            {
                var item = format.Items[i];
                if (item is LiteralText lit)
                {
                    string s = lit.RawText;
                    if (s != null)
                    {
                        for (int c = 0; c < s.Length; c++)
                            chars.Add(s[c]);
                    }
                }
                else if (item is Placeholder ph && ph.Format != null)
                {
                    CollectFormatLiterals(ph.Format, chars);
                }
            }
        }
    }
}
