// Copyright (c) 2026 Unbound Contributors
// SPDX-License-Identifier: MIT

using System;
using System.Collections.Generic;
using System.Threading;

namespace Unity.Android.Logcat
{
    internal class AndroidLogcat
    {
        internal const string kYearTime = "year";
        internal const string kThreadTime = "threadtime";

        private readonly AndroidLogcatRuntimeBase m_Runtime;
        private readonly AndroidBridge.ADB m_ADB;
        private readonly IAndroidLogcatDevice m_Device;
        private readonly int m_PackagePid;
        private readonly Priority m_Priority;
        private readonly string[] m_Tags;
        private readonly HashSet<string> m_TagSet;
        private readonly LogcatFilterOptions m_FilterOptions;
        private readonly FilterOptions m_PreviousFilterOptions;
        private readonly string m_LogPrintFormat;
        private readonly bool m_HasYearFormat;

        private readonly object m_PendingLock = new object();
        private readonly List<string> m_PendingRawLines = new List<string>(256);
        private readonly List<string> m_ProcessRawBuffer = new List<string>(256);
        private int m_PendingRawCount;

        private readonly List<LogcatEntry> m_RawEntries = new List<LogcatEntry>(1024);
        private readonly List<LogcatEntry> m_FilteredEntries = new List<LogcatEntry>(1024);
        private readonly List<LogcatEntry> m_BatchFilteredBuffer = new List<LogcatEntry>(256);

        private AndroidLogcatMessageProviderBase m_MessageProvider;
        private bool m_UpdateSubscribed;

        internal event Action<IAndroidLogcatDevice> Connected;
        internal event Action<IAndroidLogcatDevice> Disconnected;
        internal event Action<IReadOnlyList<LogcatEntry>> FilteredLogEntriesAdded;

        internal IAndroidLogcatDevice Device => m_Device;
        internal int PackagePid => m_PackagePid;
        internal Priority MessagePriority => m_Priority;
        internal string[] Tags => m_Tags;
        internal LogcatFilterOptions FilterOptions => m_FilterOptions;
        internal string LogPrintFormat => m_LogPrintFormat;
        internal IReadOnlyList<LogcatEntry> RawEntries => m_RawEntries;
        internal IReadOnlyList<LogcatEntry> FilteredEntries => m_FilteredEntries;
        internal bool IsConnected => m_MessageProvider != null && !m_MessageProvider.HasExited;

        internal AndroidLogcat(
            AndroidLogcatRuntimeBase runtime,
            AndroidBridge.ADB adb,
            IAndroidLogcatDevice device,
            int packagePid,
            Priority priority,
            FilterOptions filterOptions,
            string[] tags)
        {
            m_Runtime = runtime ?? throw new ArgumentNullException(nameof(runtime));
            m_ADB = adb;
            m_Device = device;
            m_PackagePid = packagePid;
            m_Priority = priority;
            m_Tags = tags;
            if (tags != null && tags.Length > 0)
            {
                m_TagSet = new HashSet<string>(tags, StringComparer.Ordinal);
            }

            m_HasYearFormat = device == null || device.SupportYearFormat;
            m_LogPrintFormat = m_HasYearFormat ? kYearTime : kThreadTime;

            m_FilterOptions = new LogcatFilterOptions(filterOptions ?? new FilterOptions());
            m_PreviousFilterOptions = new FilterOptions(m_FilterOptions);
            m_FilterOptions.OnFilterChanged += OnFilterChanged;
        }

        internal void Start()
        {
            if (m_MessageProvider != null)
                Stop();

            LogcatEntry.SetTimeFormat(m_HasYearFormat ? LogcatEntry.kTimeFormatWithYear : LogcatEntry.kTimeFormatWithoutYear);

            int providerPid = (m_Device != null && m_Device.SupportsFilteringByPid) ? m_PackagePid : 0;
            m_MessageProvider = m_Runtime.CreateMessageProvider(
                m_ADB,
                m_Priority,
                providerPid,
                m_LogPrintFormat,
                m_Device,
                OnDataReceived);

            if (!m_UpdateSubscribed)
            {
                m_Runtime.Update += OnUpdate;
                m_UpdateSubscribed = true;
            }

            m_MessageProvider.Start();
            Connected?.Invoke(m_Device);
        }

        internal void Stop()
        {
            if (m_UpdateSubscribed)
            {
                m_Runtime.Update -= OnUpdate;
                m_UpdateSubscribed = false;
            }

            if (m_MessageProvider != null)
            {
                m_MessageProvider.Kill();
                m_MessageProvider = null;
            }
        }

        internal void Clear()
        {
            if (m_MessageProvider != null)
                throw new InvalidOperationException("Cannot clear logcat while message provider is active. Call Stop() first.");

            if (m_Device != null && m_Device.State == IAndroidLogcatDevice.DeviceState.Connected && m_ADB != null)
            {
                m_ADB.Run(new[] { "-s", m_Device.Id, "logcat", "-c" }, "Failed to clear logcat buffer.");
            }

            lock (m_PendingLock)
            {
                m_PendingRawLines.Clear();
                Volatile.Write(ref m_PendingRawCount, 0);
            }

            m_RawEntries.Clear();
            m_FilteredEntries.Clear();
            m_BatchFilteredBuffer.Clear();
        }

        internal void OnDataReceived(string line)
        {
            if (string.IsNullOrEmpty(line))
                return;

            lock (m_PendingLock)
            {
                m_PendingRawLines.Add(line);
                Interlocked.Increment(ref m_PendingRawCount);
            }
        }

        internal void OnUpdate()
        {
            if (Volatile.Read(ref m_PendingRawCount) > 0)
            {
                ProcessPendingLines();
            }

            if (m_MessageProvider != null && m_MessageProvider.HasExited)
            {
                Stop();
                Disconnected?.Invoke(m_Device);
            }
        }

        private void ProcessPendingLines()
        {
            m_ProcessRawBuffer.Clear();
            lock (m_PendingLock)
            {
                if (m_PendingRawLines.Count == 0)
                {
                    Volatile.Write(ref m_PendingRawCount, 0);
                    return;
                }

                for (int i = 0; i < m_PendingRawLines.Count; i++)
                    m_ProcessRawBuffer.Add(m_PendingRawLines[i]);
                m_PendingRawLines.Clear();
                Volatile.Write(ref m_PendingRawCount, 0);
            }

            bool filterByPidClientSide = m_Device != null && !m_Device.SupportsFilteringByPid && m_PackagePid > 0;
            bool hasTagFilter = m_TagSet != null && m_TagSet.Count > 0;
            int count = m_ProcessRawBuffer.Count;

            m_BatchFilteredBuffer.Clear();
            int maxCached = m_Runtime.Settings.MaxCachedMessageCount;
            int maxDisplayed = m_Runtime.Settings.MaxDisplayedMessageCount;

            for (int i = 0; i < count; i++)
            {
                var line = m_ProcessRawBuffer[i];
                if (string.IsNullOrEmpty(line))
                    continue;

                var entry = ParseLine(line, hasTagFilter);
                if (entry == null)
                    continue;

                if (filterByPidClientSide && entry.processId != m_PackagePid)
                    continue;

                if (hasTagFilter && !m_TagSet.Contains(entry.tag))
                    continue;

                m_RawEntries.Add(entry);
                if (m_FilterOptions.Matches(entry.message))
                {
                    m_FilteredEntries.Add(entry);
                    m_BatchFilteredBuffer.Add(entry);
                }
            }

            m_ProcessRawBuffer.Clear();

            if (maxCached > 0 && m_RawEntries.Count > maxCached)
            {
                m_RawEntries.RemoveRange(0, m_RawEntries.Count - maxCached);
            }

            if (maxDisplayed > 0 && m_FilteredEntries.Count > maxDisplayed)
            {
                m_FilteredEntries.RemoveRange(0, m_FilteredEntries.Count - maxDisplayed);
            }

            if (m_BatchFilteredBuffer.Count > 0)
            {
                var handler = FilteredLogEntriesAdded;
                if (handler != null)
                {
                    handler(m_BatchFilteredBuffer.ToArray());
                }
                m_BatchFilteredBuffer.Clear();
            }
        }

        internal bool CanReuseFilteredResults()
        {
            if (m_PreviousFilterOptions.UseRegularExpressions || m_FilterOptions.UseRegularExpressions)
                return false;

            if (m_PreviousFilterOptions.MatchCase && !m_FilterOptions.MatchCase)
                return false;

            var prev = m_PreviousFilterOptions.Filter;
            var curr = m_FilterOptions.Filter;
            if (string.IsNullOrEmpty(prev))
                return true;

            return curr.IndexOf(prev, StringComparison.InvariantCultureIgnoreCase) >= 0;
        }

        private void OnFilterChanged()
        {
            int maxDisplayed = m_Runtime.Settings.MaxDisplayedMessageCount;
            bool reuse = CanReuseFilteredResults();

            if (reuse)
            {
                int writeIdx = 0;
                int total = m_FilteredEntries.Count;
                for (int i = 0; i < total; i++)
                {
                    var entry = m_FilteredEntries[i];
                    if (m_FilterOptions.Matches(entry.message))
                        m_FilteredEntries[writeIdx++] = entry;
                }

                if (writeIdx < total)
                    m_FilteredEntries.RemoveRange(writeIdx, total - writeIdx);
            }
            else
            {
                m_FilteredEntries.Clear();
                int total = m_RawEntries.Count;
                if (!m_FilterOptions.UseRegularExpressions && string.IsNullOrEmpty(m_FilterOptions.Filter))
                {
                    int start = (maxDisplayed > 0 && total > maxDisplayed) ? total - maxDisplayed : 0;
                    for (int i = start; i < total; i++)
                        m_FilteredEntries.Add(m_RawEntries[i]);
                }
                else
                {
                    for (int i = 0; i < total; i++)
                    {
                        var entry = m_RawEntries[i];
                        if (m_FilterOptions.Matches(entry.message))
                            m_FilteredEntries.Add(entry);
                    }
                }
            }

            if (maxDisplayed > 0 && m_FilteredEntries.Count > maxDisplayed)
            {
                m_FilteredEntries.RemoveRange(0, m_FilteredEntries.Count - maxDisplayed);
            }

            // Record applied filter options so subsequent changes compare against this state.
            m_PreviousFilterOptions.Filter = m_FilterOptions.Filter;
            m_PreviousFilterOptions.UseRegularExpressions = m_FilterOptions.UseRegularExpressions;
            m_PreviousFilterOptions.MatchCase = m_FilterOptions.MatchCase;

            if (m_FilteredEntries.Count > 0)
            {
                var handler = FilteredLogEntriesAdded;
                if (handler != null)
                    handler(m_FilteredEntries);
            }
        }

        internal void ClearSelectedEntries()
        {
            for (int i = 0; i < m_RawEntries.Count; i++)
                m_RawEntries[i].Selected = false;
        }

        internal void SelectAllFilteredEntries()
        {
            ClearSelectedEntries();
            for (int i = 0; i < m_FilteredEntries.Count; i++)
                m_FilteredEntries[i].Selected = true;
        }

        internal List<LogcatEntry> GetSelectedFilteredEntries(out int minIndex, out int maxIndex)
        {
            minIndex = int.MaxValue;
            maxIndex = int.MinValue;
            var result = new List<LogcatEntry>();
            for (int i = 0; i < m_FilteredEntries.Count; i++)
            {
                var entry = m_FilteredEntries[i];
                if (entry.Selected)
                {
                    result.Add(entry);
                    if (i < minIndex)
                        minIndex = i;
                    if (i > maxIndex)
                        maxIndex = i;
                }
            }

            return result;
        }

        /// <summary>
        /// High-throughput zero-regex parser for Android logcat <c>-v year</c> and <c>-v threadtime</c> lines.
        /// Format (year):       YYYY-MM-DD HH:MM:SS.fff  pid  tid P tag : message
        /// Format (threadtime): MM-DD HH:MM:SS.fff  pid  tid P tag : message
        /// </summary>
        private LogcatEntry ParseLine(string line, bool hasTagFilter)
        {
            int len = line.Length;
            int pos = 0;

            // Skip optional leading whitespace.
            while (pos < len && (line[pos] == ' ' || line[pos] == '\t'))
                pos++;

            int year;
            int month;
            int day;
            int hour;
            int minute;
            int second;
            int millisecond;

            if (m_HasYearFormat)
            {
                // Expect YYYY-MM-DD HH:MM:SS.fff (23 chars)
                if (pos + 23 >= len)
                    return hasTagFilter ? null : new LogcatEntry(line);

                if (!TryParseFixedDigits(line, pos, 4, out year) ||
                    line[pos + 4] != '-' ||
                    !TryParseFixedDigits(line, pos + 5, 2, out month) ||
                    line[pos + 7] != '-' ||
                    !TryParseFixedDigits(line, pos + 8, 2, out day) ||
                    line[pos + 10] != ' ' ||
                    !TryParseFixedDigits(line, pos + 11, 2, out hour) ||
                    line[pos + 13] != ':' ||
                    !TryParseFixedDigits(line, pos + 14, 2, out minute) ||
                    line[pos + 16] != ':' ||
                    !TryParseFixedDigits(line, pos + 17, 2, out second) ||
                    line[pos + 19] != '.' ||
                    !TryParseFixedDigits(line, pos + 20, 3, out millisecond))
                {
                    return hasTagFilter ? null : new LogcatEntry(line);
                }

                pos += 23;
            }
            else
            {
                // Expect MM-DD HH:MM:SS.fff (18 chars), fixed year 1999 per contract.
                if (pos + 18 >= len)
                    return hasTagFilter ? null : new LogcatEntry(line);

                year = 1999;
                if (!TryParseFixedDigits(line, pos, 2, out month) ||
                    line[pos + 2] != '-' ||
                    !TryParseFixedDigits(line, pos + 3, 2, out day) ||
                    line[pos + 5] != ' ' ||
                    !TryParseFixedDigits(line, pos + 6, 2, out hour) ||
                    line[pos + 8] != ':' ||
                    !TryParseFixedDigits(line, pos + 9, 2, out minute) ||
                    line[pos + 11] != ':' ||
                    !TryParseFixedDigits(line, pos + 12, 2, out second) ||
                    line[pos + 14] != '.' ||
                    !TryParseFixedDigits(line, pos + 15, 3, out millisecond))
                {
                    return hasTagFilter ? null : new LogcatEntry(line);
                }

                pos += 18;
            }

            // Require at least one space before PID.
            if (!SkipSpaces(line, ref pos, requireAtLeastOne: true))
                return hasTagFilter ? null : new LogcatEntry(line);

            if (!TryParseInt(line, ref pos, out int pid))
                return hasTagFilter ? null : new LogcatEntry(line);

            // Require at least one space before TID.
            if (!SkipSpaces(line, ref pos, requireAtLeastOne: true))
                return hasTagFilter ? null : new LogcatEntry(line);

            if (!TryParseInt(line, ref pos, out int tid))
                return hasTagFilter ? null : new LogcatEntry(line);

            // Require at least one space before priority char.
            if (!SkipSpaces(line, ref pos, requireAtLeastOne: true))
                return hasTagFilter ? null : new LogcatEntry(line);

            if (pos >= len)
                return hasTagFilter ? null : new LogcatEntry(line);

            char priorityChar = line[pos++];
            if (!IsRecognizedPriorityChar(priorityChar))
                return hasTagFilter ? null : new LogcatEntry(line);

            // Require at least one space after priority char.
            if (!SkipSpaces(line, ref pos, requireAtLeastOne: true))
                return hasTagFilter ? null : new LogcatEntry(line);

            // Find ':' separating tag and message.
            int colonIdx = line.IndexOf(':', pos);
            if (colonIdx < 0)
                return hasTagFilter ? null : new LogcatEntry(line);

            // Validate priority mapping (throws InvalidOperationException for 'S' per spec).
            Priority priority = MapPriority(priorityChar);

            // Extract trimmed tag (trailing whitespace before ':' removed).
            int tagEnd = colonIdx;
            while (tagEnd > pos && (line[tagEnd - 1] == ' ' || line[tagEnd - 1] == '\t'))
                tagEnd--;

            string tag = tagEnd > pos ? line.Substring(pos, tagEnd - pos) : string.Empty;

            // Skip ':' and at most one following space separating tag and message.
            int msgStart = colonIdx + 1;
            if (msgStart < len && line[msgStart] == ' ')
                msgStart++;

            // Trim trailing CR/LF inline to avoid an extra allocation in LogcatEntry ctor.
            int msgEnd = len;
            while (msgEnd > msgStart && (line[msgEnd - 1] == '\r' || line[msgEnd - 1] == '\n'))
                msgEnd--;

            string msg = msgEnd > msgStart ? line.Substring(msgStart, msgEnd - msgStart) : string.Empty;

            DateTime dt;
            if (TryBuildDateTime(year, month, day, hour, minute, second, millisecond, out dt))
            {
                // Valid timestamp.
            }
            else
            {
                AndroidLogcatInternalLog.Log($"Invalid logcat timestamp in line: {line}");
                dt = default(DateTime);
            }

            return new LogcatEntry(dt, pid, tid, priority, tag, msg);
        }

        private static bool TryParseFixedDigits(string s, int start, int count, out int value)
        {
            int result = 0;
            for (int i = 0; i < count; i++)
            {
                int d = s[start + i] - '0';
                if ((uint)d > 9u)
                {
                    value = 0;
                    return false;
                }
                result = result * 10 + d;
            }

            value = result;
            return true;
        }

        private static bool SkipSpaces(string s, ref int pos, bool requireAtLeastOne)
        {
            int start = pos;
            int len = s.Length;
            while (pos < len && (s[pos] == ' ' || s[pos] == '\t'))
                pos++;
            return !requireAtLeastOne || pos > start;
        }

        private static bool TryParseInt(string s, ref int pos, out int value)
        {
            int start = pos;
            int len = s.Length;
            int result = 0;
            while (pos < len)
            {
                int d = s[pos] - '0';
                if ((uint)d > 9u)
                    break;
                result = result * 10 + d;
                pos++;
            }

            if (pos == start)
            {
                value = 0;
                return false;
            }

            value = result;
            return true;
        }

        private static bool IsRecognizedPriorityChar(char c)
        {
            return c == 'V' || c == 'D' || c == 'I' || c == 'W' || c == 'E' || c == 'F' || c == 'S';
        }

        private static Priority MapPriority(char c)
        {
            switch (c)
            {
                case 'V': return Priority.Verbose;
                case 'D': return Priority.Debug;
                case 'I': return Priority.Info;
                case 'W': return Priority.Warn;
                case 'E': return Priority.Error;
                case 'F': return Priority.Fatal;
                default:
                    throw new InvalidOperationException($"Unsupported logcat priority character '{c}'.");
            }
        }

        private static bool TryBuildDateTime(int year, int month, int day, int hour, int minute, int second, int ms, out DateTime result)
        {
            if (year >= 1 && year <= 9999 &&
                month >= 1 && month <= 12 &&
                day >= 1 && day <= DateTime.DaysInMonth(year, month) &&
                hour >= 0 && hour <= 23 &&
                minute >= 0 && minute <= 59 &&
                second >= 0 && second <= 59 &&
                ms >= 0 && ms <= 999)
            {
                result = new DateTime(year, month, day, hour, minute, second, ms);
                return true;
            }

            result = default(DateTime);
            return false;
        }
    }
}
