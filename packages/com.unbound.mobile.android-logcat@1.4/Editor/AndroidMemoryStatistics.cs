// Copyright (c) 2026 Unbound Contributors
// SPDX-License-Identifier: MIT

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text.RegularExpressions;

namespace Unity.Android.Logcat
{
    internal enum MemoryGroup
    {
        ResidentSetSize = 0,
        ProportionalSetSize = 1,
        HeapAlloc = 2,
        HeapSize = 3
    }

    internal enum MemoryType
    {
        Unknown = -1,
        NativeHeap = 0,
        JavaHeap = 1,
        Code = 2,
        Stack = 3,
        Graphics = 4,
        PrivateOther = 5,
        System = 6,
        Total = 7,
        TotalSwapPss = 8
    }

    internal class AndroidMemoryStatistics
    {
        internal const ulong kOneKiloByte = 1000UL;

        private static readonly Regex kTotalPssRssRegex = new Regex(
            @"TOTAL PSS:\s*(?<pss>\d+)\s+TOTAL RSS:\s*(?<rss>\d+)(?:\s+TOTAL SWAP PSS:\s*(?<swap>\d+))?",
            RegexOptions.Compiled);

        private static readonly Regex kTotalPssOnlyRegex = new Regex(
            @"TOTAL:\s*(?<pss>\d+)(?:\s+TOTAL SWAP PSS:\s*(?<swap>\d+))?",
            RegexOptions.Compiled);

        private readonly Dictionary<MemoryType, ulong>[] m_Groups;

        internal AndroidMemoryStatistics()
        {
            int groupCount = Enum.GetValues(typeof(MemoryGroup)).Length;
            m_Groups = new Dictionary<MemoryType, ulong>[groupCount];
            for (int i = 0; i < groupCount; i++)
                m_Groups[i] = new Dictionary<MemoryType, ulong>(10);
        }

        internal void Clear()
        {
            for (int i = 0; i < m_Groups.Length; i++)
                m_Groups[i].Clear();
        }

        internal ulong GetValue(MemoryGroup group, MemoryType type)
        {
            int idx = (int)group;
            if (idx < 0 || idx >= m_Groups.Length)
                return 0UL;

            return m_Groups[idx].TryGetValue(type, out var value) ? value : 0UL;
        }

        internal void SetValue(MemoryGroup group, MemoryType type, ulong valueBytes)
        {
            int idx = (int)group;
            if (idx >= 0 && idx < m_Groups.Length)
                m_Groups[idx][type] = valueBytes;
        }

        internal void Parse(string contents)
        {
            Clear();

            if (string.IsNullOrEmpty(contents))
                throw new Exception("Memory statistics contents are empty.");

            var lines = contents.Split(new[] { "\r\n", "\n" }, StringSplitOptions.None);
            int appSummaryLine = -1;

            for (int i = 0; i < lines.Length; i++)
            {
                var trimmed = lines[i].Trim();
                if (string.Equals(trimmed, "App Summary", StringComparison.OrdinalIgnoreCase))
                {
                    appSummaryLine = i;
                    break;
                }

                ParseHeapTableLine(trimmed);
            }

            if (appSummaryLine < 0)
                throw new Exception("Failed to find 'App Summary' section in dumpsys meminfo output.");

            // Compute HeapAlloc[Total] and HeapSize[Total] from NativeHeap + JavaHeap.
            ulong totalHeapAlloc = GetValue(MemoryGroup.HeapAlloc, MemoryType.NativeHeap)
                                 + GetValue(MemoryGroup.HeapAlloc, MemoryType.JavaHeap);
            ulong totalHeapSize = GetValue(MemoryGroup.HeapSize, MemoryType.NativeHeap)
                                + GetValue(MemoryGroup.HeapSize, MemoryType.JavaHeap);
            SetValue(MemoryGroup.HeapAlloc, MemoryType.Total, totalHeapAlloc);
            SetValue(MemoryGroup.HeapSize, MemoryType.Total, totalHeapSize);

            bool hasRss = false;
            bool parsedTotals = false;

            for (int i = appSummaryLine + 1; i < lines.Length; i++)
            {
                var line = lines[i];
                if (string.IsNullOrWhiteSpace(line))
                    continue;

                if (line.IndexOf("Rss(KB)", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    hasRss = true;
                    continue;
                }

                if (line.IndexOf("Pss(KB)", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    line.Trim().StartsWith("---", StringComparison.Ordinal))
                {
                    continue;
                }

                var trimmed = line.Trim();

                if (hasRss)
                {
                    var totalMatch = kTotalPssRssRegex.Match(trimmed);
                    if (totalMatch.Success)
                    {
                        SetValue(MemoryGroup.ProportionalSetSize, MemoryType.Total, ParseKilobytes(totalMatch.Groups["pss"].Value));
                        SetValue(MemoryGroup.ResidentSetSize, MemoryType.Total, ParseKilobytes(totalMatch.Groups["rss"].Value));
                        if (totalMatch.Groups["swap"].Success)
                            SetValue(MemoryGroup.ProportionalSetSize, MemoryType.TotalSwapPss, ParseKilobytes(totalMatch.Groups["swap"].Value));
                        parsedTotals = true;
                        break;
                    }
                }
                else
                {
                    var totalMatch = kTotalPssOnlyRegex.Match(trimmed);
                    if (totalMatch.Success)
                    {
                        SetValue(MemoryGroup.ProportionalSetSize, MemoryType.Total, ParseKilobytes(totalMatch.Groups["pss"].Value));
                        if (totalMatch.Groups["swap"].Success)
                            SetValue(MemoryGroup.ProportionalSetSize, MemoryType.TotalSwapPss, ParseKilobytes(totalMatch.Groups["swap"].Value));
                        parsedTotals = true;
                        break;
                    }
                }

                int colon = trimmed.IndexOf(':');
                if (colon <= 0)
                    continue;

                var label = trimmed.Substring(0, colon).Trim();
                var memType = MapSummaryLabel(label);
                if (memType == MemoryType.Unknown)
                    continue;

                var rest = trimmed.Substring(colon + 1);
                var tokens = rest.Split((char[])null, StringSplitOptions.RemoveEmptyEntries);
                if (tokens.Length >= 1 && TryParseKilobytes(tokens[0], out ulong pssBytes))
                    SetValue(MemoryGroup.ProportionalSetSize, memType, pssBytes);

                if (hasRss && tokens.Length >= 2 && TryParseKilobytes(tokens[1], out ulong rssBytes))
                    SetValue(MemoryGroup.ResidentSetSize, memType, rssBytes);
            }

            if (!m_Groups[(int)MemoryGroup.ProportionalSetSize].ContainsKey(MemoryType.NativeHeap))
                throw new Exception("Missing Native Heap PSS entry in dumpsys meminfo App Summary.");

            if (hasRss && !parsedTotals)
                throw new Exception("Missing 'TOTAL PSS ... TOTAL RSS' summary line in dumpsys meminfo output.");
        }

        private void ParseHeapTableLine(string trimmedLine)
        {
            MemoryType heapType;
            string remainder;

            if (trimmedLine.StartsWith("Native Heap", StringComparison.Ordinal))
            {
                heapType = MemoryType.NativeHeap;
                remainder = trimmedLine.Substring("Native Heap".Length);
            }
            else if (trimmedLine.StartsWith("Dalvik Heap", StringComparison.Ordinal))
            {
                heapType = MemoryType.JavaHeap;
                remainder = trimmedLine.Substring("Dalvik Heap".Length);
            }
            else
            {
                return;
            }

            var cols = remainder.Split((char[])null, StringSplitOptions.RemoveEmptyEntries);
            // Standard dumpsys meminfo heap rows have 7 columns (without RSS) or 8 columns (with RSS),
            // ending with [Heap Size, Heap Alloc, Heap Free].
            if (cols.Length < 7)
                return;

            if (TryParseKilobytes(cols[cols.Length - 3], out ulong heapSizeBytes))
                SetValue(MemoryGroup.HeapSize, heapType, heapSizeBytes);
            if (TryParseKilobytes(cols[cols.Length - 2], out ulong heapAllocBytes))
                SetValue(MemoryGroup.HeapAlloc, heapType, heapAllocBytes);
        }

        private static MemoryType MapSummaryLabel(string label)
        {
            if (string.Equals(label, "Java Heap", StringComparison.OrdinalIgnoreCase)) return MemoryType.JavaHeap;
            if (string.Equals(label, "Native Heap", StringComparison.OrdinalIgnoreCase)) return MemoryType.NativeHeap;
            if (string.Equals(label, "Code", StringComparison.OrdinalIgnoreCase)) return MemoryType.Code;
            if (string.Equals(label, "Stack", StringComparison.OrdinalIgnoreCase)) return MemoryType.Stack;
            if (string.Equals(label, "Graphics", StringComparison.OrdinalIgnoreCase)) return MemoryType.Graphics;
            if (string.Equals(label, "Private Other", StringComparison.OrdinalIgnoreCase)) return MemoryType.PrivateOther;
            if (string.Equals(label, "System", StringComparison.OrdinalIgnoreCase)) return MemoryType.System;
            return MemoryType.Unknown;
        }

        private static ulong ParseKilobytes(string token)
        {
            return TryParseKilobytes(token, out var value) ? value : 0UL;
        }

        private static bool TryParseKilobytes(string token, out ulong bytes)
        {
            bytes = 0UL;
            if (string.IsNullOrEmpty(token))
                return false;

            int parenIdx = token.IndexOf('(');
            var clean = parenIdx >= 0 ? token.Substring(0, parenIdx) : token;
            if (ulong.TryParse(clean, NumberStyles.Integer, CultureInfo.InvariantCulture, out ulong kb))
            {
                bytes = kb * kOneKiloByte;
                return true;
            }

            return false;
        }
    }
}
