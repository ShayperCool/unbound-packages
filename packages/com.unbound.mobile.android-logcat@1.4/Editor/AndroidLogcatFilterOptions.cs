// Copyright (c) 2026 Unbound Contributors
// SPDX-License-Identifier: MIT

using System;
using System.Text.RegularExpressions;
using UnityEngine;

namespace Unity.Android.Logcat
{
    [Serializable]
    internal class FilterOptions
    {
        [SerializeField]
        protected string m_Filter = string.Empty;

        [SerializeField]
        protected bool m_UseRegularExpressions;

        [SerializeField]
        protected bool m_MatchCase;

        internal Action OnFilterChanged;

        internal FilterOptions()
        {
        }

        internal FilterOptions(FilterOptions other)
        {
            if (other != null)
            {
                m_Filter = other.m_Filter ?? string.Empty;
                m_UseRegularExpressions = other.m_UseRegularExpressions;
                m_MatchCase = other.m_MatchCase;
            }
        }

        internal string Filter
        {
            get => m_Filter ?? string.Empty;
            set
            {
                if (value == null)
                    throw new NullReferenceException("Filter");

                if (string.Equals(m_Filter, value, StringComparison.Ordinal))
                    return;

                m_Filter = value;
                OnUpdate();
            }
        }

        internal bool UseRegularExpressions
        {
            get => m_UseRegularExpressions;
            set
            {
                if (m_UseRegularExpressions == value)
                    return;

                m_UseRegularExpressions = value;
                OnUpdate();
            }
        }

        internal bool MatchCase
        {
            get => m_MatchCase;
            set
            {
                if (m_MatchCase == value)
                    return;

                m_MatchCase = value;
                OnUpdate();
            }
        }

        internal virtual bool IsValid => true;

        protected virtual void OnUpdate()
        {
            OnFilterChanged?.Invoke();
        }

        internal void CopyFromSilent(FilterOptions other)
        {
            if (other == null)
                return;
            m_Filter = other.m_Filter;
            m_UseRegularExpressions = other.m_UseRegularExpressions;
            m_MatchCase = other.m_MatchCase;
        }
    }

    internal class LogcatFilterOptions : FilterOptions
    {
        private readonly FilterOptions m_SourceOptions;
        private Regex m_CachedRegex;
        private bool m_IsAsciiFilter;
        private char m_FirstCharLower;
        private char m_FirstCharUpper;

        internal LogcatFilterOptions(FilterOptions filterOptions)
            : base(filterOptions)
        {
            m_SourceOptions = filterOptions;
            RebuildFilterCache();
        }

        internal override bool IsValid => !m_UseRegularExpressions || m_CachedRegex != null;

        protected override void OnUpdate()
        {
            m_SourceOptions?.CopyFromSilent(this);
            RebuildFilterCache();
            base.OnUpdate();
        }

        private void RebuildFilterCache()
        {
            var filter = m_Filter ?? string.Empty;
            m_IsAsciiFilter = true;
            for (int i = 0; i < filter.Length; i++)
            {
                if (filter[i] >= 128)
                {
                    m_IsAsciiFilter = false;
                    break;
                }
            }

            if (m_IsAsciiFilter && filter.Length > 0)
            {
                char c0 = filter[0];
                m_FirstCharLower = (c0 >= 'A' && c0 <= 'Z') ? (char)(c0 + 32) : c0;
                m_FirstCharUpper = (c0 >= 'a' && c0 <= 'z') ? (char)(c0 - 32) : c0;
            }
            else
            {
                m_FirstCharLower = '\0';
                m_FirstCharUpper = '\0';
            }

            if (!m_UseRegularExpressions)
            {
                m_CachedRegex = null;
                return;
            }

            try
            {
                var options = RegexOptions.Compiled;
                if (!m_MatchCase)
                    options |= RegexOptions.IgnoreCase;

                m_CachedRegex = new Regex(filter, options);
            }
            catch (Exception ex)
            {
                m_CachedRegex = null;
                AndroidLogcatInternalLog.Log($"Invalid regular expression '{m_Filter}': {ex.Message}");
            }
        }

        internal bool Matches(string message)
        {
            if (m_UseRegularExpressions)
            {
                if (m_CachedRegex == null)
                    return true;

                return message != null && m_CachedRegex.IsMatch(message);
            }

            var filter = m_Filter;
            if (string.IsNullOrEmpty(filter))
                return true;

            if (string.IsNullOrEmpty(message))
                return false;

            if (m_IsAsciiFilter)
                return MatchesAsciiFastOrFallback(message, filter);

            return message.IndexOf(
                filter,
                m_MatchCase ? StringComparison.InvariantCulture : StringComparison.InvariantCultureIgnoreCase) >= 0;
        }

        private bool MatchesAsciiFastOrFallback(string message, string filter)
        {
            int msgLen = message.Length;
            int patLen = filter.Length;
            if (patLen > msgLen)
            {
                // Could still match under Unicode decomposition only if non-ASCII chars exist in message.
                for (int i = 0; i < msgLen; i++)
                {
                    if (message[i] >= 128)
                        return message.IndexOf(filter, m_MatchCase ? StringComparison.InvariantCulture : StringComparison.InvariantCultureIgnoreCase) >= 0;
                }
                return false;
            }

            int lastStart = msgLen - patLen;
            if (m_MatchCase)
            {
                char first = filter[0];
                for (int i = 0; i <= lastStart; i++)
                {
                    char c = message[i];
                    if (c >= 128)
                        return message.IndexOf(filter, StringComparison.InvariantCulture) >= 0;
                    if (c != first)
                        continue;

                    bool matched = true;
                    for (int j = 1; j < patLen; j++)
                    {
                        char mc = message[i + j];
                        if (mc >= 128)
                            return message.IndexOf(filter, StringComparison.InvariantCulture) >= 0;
                        if (mc != filter[j])
                        {
                            matched = false;
                            break;
                        }
                    }

                    if (matched)
                    {
                        if (i + patLen < msgLen && message[i + patLen] >= 128)
                            return message.IndexOf(filter, StringComparison.InvariantCulture) >= 0;
                        return true;
                    }
                }
            }
            else
            {
                char firstLo = m_FirstCharLower;
                char firstHi = m_FirstCharUpper;
                for (int i = 0; i <= lastStart; i++)
                {
                    char c = message[i];
                    if (c >= 128)
                        return message.IndexOf(filter, StringComparison.InvariantCultureIgnoreCase) >= 0;
                    if (c != firstLo && c != firstHi)
                        continue;

                    bool matched = true;
                    for (int j = 1; j < patLen; j++)
                    {
                        char mc = message[i + j];
                        if (mc >= 128)
                            return message.IndexOf(filter, StringComparison.InvariantCultureIgnoreCase) >= 0;
                        char fc = filter[j];
                        if (mc != fc)
                        {
                            char mlo = (mc >= 'A' && mc <= 'Z') ? (char)(mc + 32) : mc;
                            char flo = (fc >= 'A' && fc <= 'Z') ? (char)(fc + 32) : fc;
                            if (mlo != flo)
                            {
                                matched = false;
                                break;
                            }
                        }
                    }

                    if (matched)
                    {
                        if (i + patLen < msgLen && message[i + patLen] >= 128)
                            return message.IndexOf(filter, StringComparison.InvariantCultureIgnoreCase) >= 0;
                        return true;
                    }
                }
            }

            // Check tail characters for non-ASCII before returning false.
            for (int i = lastStart + 1; i < msgLen; i++)
            {
                if (message[i] >= 128)
                    return message.IndexOf(filter, m_MatchCase ? StringComparison.InvariantCulture : StringComparison.InvariantCultureIgnoreCase) >= 0;
            }

            return false;
        }
    }
}
