// Copyright (c) 2026 Unbound Contributors
// SPDX-License-Identifier: MIT

using System;
using System.Globalization;

namespace Unity.Android.Logcat
{
    internal class LogcatEntry
    {
        internal const string kTimeFormatWithYear = "yyyy/MM/dd HH:mm:ss.fff";
        internal const string kTimeFormatWithoutYear = "MM/dd HH:mm:ss.fff";

        private const byte kFlagSelected = 1 << 0;

        private static string s_TimeFormat = kTimeFormatWithYear;

        public DateTime dateTime;
        public int processId;
        public int threadId;
        public Priority priority;
        public string tag;
        public string message;

        private byte m_Flags;

        internal bool Selected
        {
            get => (m_Flags & kFlagSelected) != 0;
            set
            {
                if (value)
                    m_Flags |= kFlagSelected;
                else
                    m_Flags = (byte)(m_Flags & ~kFlagSelected);
            }
        }

        internal static void SetTimeFormat(string timeFormat)
        {
            s_TimeFormat = string.IsNullOrEmpty(timeFormat) ? kTimeFormatWithYear : timeFormat;
        }

        internal static string TimeFormat => s_TimeFormat;

        internal LogcatEntry(string msg)
        {
            dateTime = default(DateTime);
            processId = -1;
            threadId = -1;
            priority = Priority.Info;
            tag = string.Empty;
            message = TrimLineEndings(msg);
        }

        internal LogcatEntry(DateTime dateTime, int processId, int threadId, Priority priority, string tag, string message)
        {
            this.dateTime = dateTime;
            this.processId = processId;
            this.threadId = threadId;
            this.priority = priority;
            this.tag = tag ?? string.Empty;
            this.message = TrimLineEndings(message);
        }

        private static string TrimLineEndings(string value)
        {
            if (string.IsNullOrEmpty(value))
                return string.Empty;

            int end = value.Length;
            while (end > 0)
            {
                char c = value[end - 1];
                if (c == '\r' || c == '\n')
                    end--;
                else
                    break;
            }

            return end == value.Length ? value : (end == 0 ? string.Empty : value.Substring(0, end));
        }

        public override string ToString()
        {
            return $"{dateTime.ToString(s_TimeFormat, CultureInfo.InvariantCulture)} {processId} {threadId} {priority} {tag}: {message}";
        }
    }
}
