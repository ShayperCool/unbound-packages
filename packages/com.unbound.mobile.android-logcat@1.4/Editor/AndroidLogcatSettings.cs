// Copyright (c) 2026 Unbound Contributors
// SPDX-License-Identifier: MIT

using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Unity.Android.Logcat
{
    [Serializable]
    internal class AndroidLogcatSettings
    {
        internal const string kSettingsName = "AndroidLogcatSettings1";
        internal const int kMinMemoryRequestIntervalMS = 500;
        internal const string kFontGuid = "b8af58820f69b474e8f63dc40a702fbc";
        internal const string kFontRelativePath = "Editor/Fonts/consola.ttf";

        internal static readonly string[] kAddressResolveRegex =
        {
            @"\s*#\d{2}\s*pc\s(?<address>[a-fA-F0-9xX]+).*\/(?<abi>\S+)\/(?<libName>lib.*)\.so(?:.*\(BuildId:\s*(?<buildId>\S+)\))?",
            @".*at (?<libName>lib.*)\.0x(?<address>[a-fA-F0-9]+)\(Native Method\)"
        };

        internal static readonly string[] kDefaultSymbolExtensions =
        {
            ".so",
            ".so.sym",
            ".sym.so",
            ".so.dbg",
            ".dbg.so"
        };

        private static readonly float[] kDefaultColumnWidths = { 30f, 160f, 50f, 50f, 50f, 50f, -1f };

        [SerializeField]
        private int m_MemoryRequestInterval;

        [SerializeField]
        private int m_MaxCachedMessageCount;

        [SerializeField]
        private int m_MaxDisplayedMessageCount;

        [SerializeField]
        private Font m_MessageFont;

        [SerializeField]
        private int m_MessageFontSize;

        [SerializeField]
        private List<Color> m_MessageColorsProSkin;

        [SerializeField]
        private List<Color> m_MessageColorsFreeSkin;

        [SerializeField]
        private ColumnData[] m_ColumnData;

        [SerializeField]
        private List<ReordableListItem> m_StacktraceResolveRegex;

        [SerializeField]
        private List<ReordableListItem> m_SymbolExtensions;

        [SerializeField]
        private int m_MaxExitedPackagesToShow;

        internal event Action<AndroidLogcatSettings> OnSettingsChanged;

        internal AndroidLogcatSettings()
        {
            Reset();
        }

        internal int MemoryRequestIntervalMS
        {
            get => m_MemoryRequestInterval;
            set
            {
                int clamped = Math.Max(kMinMemoryRequestIntervalMS, value);
                if (m_MemoryRequestInterval == clamped)
                    return;
                m_MemoryRequestInterval = clamped;
                NotifyChanged();
            }
        }

        internal int MaxCachedMessageCount
        {
            get => m_MaxCachedMessageCount;
            set
            {
                int clamped = Math.Max(0, value);
                if (m_MaxCachedMessageCount == clamped)
                    return;
                m_MaxCachedMessageCount = clamped;
                if (m_MaxCachedMessageCount > 0 && m_MaxDisplayedMessageCount > m_MaxCachedMessageCount)
                    m_MaxDisplayedMessageCount = m_MaxCachedMessageCount;
                NotifyChanged();
            }
        }

        internal int MaxDisplayedMessageCount
        {
            get => m_MaxDisplayedMessageCount;
            set
            {
                int clamped = Math.Max(0, value);
                if (m_MaxCachedMessageCount > 0 && clamped > m_MaxCachedMessageCount)
                    clamped = m_MaxCachedMessageCount;
                if (m_MaxDisplayedMessageCount == clamped)
                    return;
                m_MaxDisplayedMessageCount = clamped;
                NotifyChanged();
            }
        }

        internal Font MessageFont
        {
            get => m_MessageFont;
            set
            {
                if (m_MessageFont == value)
                    return;
                m_MessageFont = value;
                NotifyChanged();
            }
        }

        internal int MessageFontSize
        {
            get => m_MessageFontSize;
            set
            {
                int clamped = Math.Max(6, value);
                if (m_MessageFontSize == clamped)
                    return;
                m_MessageFontSize = clamped;
                NotifyChanged();
            }
        }

        internal int MaxExitedPackagesToShow
        {
            get => m_MaxExitedPackagesToShow;
            set
            {
                int clamped = Math.Max(0, value);
                if (m_MaxExitedPackagesToShow == clamped)
                    return;
                m_MaxExitedPackagesToShow = clamped;
                NotifyChanged();
            }
        }

        internal ColumnData[] ColumnData => m_ColumnData;
        internal List<ReordableListItem> StacktraceResolveRegex => m_StacktraceResolveRegex;
        internal List<ReordableListItem> SymbolExtensions => m_SymbolExtensions;

        internal Color GetMessageColor(Priority priority)
        {
            var list = EditorGUIUtility.isProSkin ? m_MessageColorsProSkin : m_MessageColorsFreeSkin;
            int idx = (int)priority;
            if (list == null || idx < 0 || idx >= list.Count)
                return EditorGUIUtility.isProSkin ? Color.white : Color.black;
            return list[idx];
        }

        internal void SetMessageColor(Priority priority, Color color)
        {
            var list = EditorGUIUtility.isProSkin ? m_MessageColorsProSkin : m_MessageColorsFreeSkin;
            int idx = (int)priority;
            if (list == null || idx < 0 || idx >= list.Count)
                return;
            if (list[idx] == color)
                return;
            list[idx] = color;
            NotifyChanged();
        }

        internal void Reset()
        {
            m_MemoryRequestInterval = kMinMemoryRequestIntervalMS;
            m_MaxCachedMessageCount = 60000;
            m_MaxDisplayedMessageCount = 60000;
            m_MessageFont = LoadDefaultFont();
            m_MessageFontSize = 11;
            m_MaxExitedPackagesToShow = 4;

            m_MessageColorsProSkin = CreateDefaultProSkinColors();
            m_MessageColorsFreeSkin = CreateDefaultFreeSkinColors();
            m_ColumnData = CreateDefaultColumnData();
            m_StacktraceResolveRegex = CreateDefaultRegexList();
            m_SymbolExtensions = CreateDefaultSymbolExtensions();
            NotifyChanged();
        }

        internal void ResetStacktraceResolveRegex()
        {
            m_StacktraceResolveRegex = CreateDefaultRegexList();
            NotifyChanged();
        }

        internal void ResetSymbolExtensions()
        {
            m_SymbolExtensions = CreateDefaultSymbolExtensions();
            NotifyChanged();
        }

        internal static List<ReordableListItem> CreateDefaultRegexList()
        {
            var list = new List<ReordableListItem>(kAddressResolveRegex.Length);
            for (int i = 0; i < kAddressResolveRegex.Length; i++)
                list.Add(new ReordableListItem { Name = kAddressResolveRegex[i], Enabled = true });
            return list;
        }

        internal static List<ReordableListItem> CreateDefaultSymbolExtensions()
        {
            var list = new List<ReordableListItem>(kDefaultSymbolExtensions.Length);
            for (int i = 0; i < kDefaultSymbolExtensions.Length; i++)
                list.Add(new ReordableListItem { Name = kDefaultSymbolExtensions[i], Enabled = true });
            return list;
        }

        private static List<Color> CreateDefaultProSkinColors()
        {
            return new List<Color>
            {
                Color.white,
                Color.white,
                Color.white,
                Color.yellow,
                Color.red,
                Color.red
            };
        }

        private static List<Color> CreateDefaultFreeSkinColors()
        {
            return new List<Color>
            {
                Color.black,
                Color.black,
                Color.black,
                new Color(0.3f, 0.3f, 0.0f, 1.0f),
                Color.red,
                Color.red
            };
        }

        private static ColumnData[] CreateDefaultColumnData()
        {
            var expectedCount = Enum.GetValues(typeof(AndroidLogcatConsoleWindow.Column)).Length;
            var columns = new ColumnData[expectedCount];
            for (int i = 0; i < expectedCount; i++)
            {
                columns[i] = new ColumnData
                {
                    width = i < kDefaultColumnWidths.Length ? kDefaultColumnWidths[i] : 60f,
                    enabled = true
                };
            }
            return columns;
        }

        internal static Font LoadDefaultFont()
        {
            var font = AndroidLogcatUtilities.LoadPackageAsset<Font>(kFontRelativePath, kFontGuid);
            if (font != null)
                return font;

            return EditorStyles.standardFont;
        }

        internal static AndroidLogcatSettings Load()
        {
            var settings = new AndroidLogcatSettings();
            var json = EditorPrefs.GetString(kSettingsName, string.Empty);
            if (!string.IsNullOrEmpty(json))
            {
                try
                {
                    EditorJsonUtility.FromJsonOverwrite(json, settings);
                }
                catch (Exception ex)
                {
                    AndroidLogcatInternalLog.Log($"Failed to deserialize AndroidLogcatSettings: {ex.Message}");
                    settings.Reset();
                }
            }

            settings.ValidateAfterLoad();
            return settings;
        }

        internal static void Save(AndroidLogcatSettings settings)
        {
            if (settings == null)
                throw new NullReferenceException("settings");

            var json = EditorJsonUtility.ToJson(settings, true);
            EditorPrefs.SetString(kSettingsName, json);
        }

        private void ValidateAfterLoad()
        {
            int expectedColumns = Enum.GetValues(typeof(AndroidLogcatConsoleWindow.Column)).Length;
            if (m_ColumnData == null || m_ColumnData.Length != expectedColumns)
                m_ColumnData = CreateDefaultColumnData();

            int priorityCount = Enum.GetValues(typeof(Priority)).Length;
            if (m_MessageColorsProSkin == null || m_MessageColorsProSkin.Count != priorityCount)
                m_MessageColorsProSkin = CreateDefaultProSkinColors();
            if (m_MessageColorsFreeSkin == null || m_MessageColorsFreeSkin.Count != priorityCount)
                m_MessageColorsFreeSkin = CreateDefaultFreeSkinColors();

            if (m_StacktraceResolveRegex == null)
                m_StacktraceResolveRegex = CreateDefaultRegexList();
            if (m_SymbolExtensions == null)
                m_SymbolExtensions = CreateDefaultSymbolExtensions();
            if (m_MessageFont == null)
                m_MessageFont = LoadDefaultFont();

            if (m_MemoryRequestInterval < kMinMemoryRequestIntervalMS)
                m_MemoryRequestInterval = kMinMemoryRequestIntervalMS;
            if (m_MaxCachedMessageCount < 0)
                m_MaxCachedMessageCount = 0;
            if (m_MaxDisplayedMessageCount < 0)
                m_MaxDisplayedMessageCount = 0;
            if (m_MaxCachedMessageCount > 0 && m_MaxDisplayedMessageCount > m_MaxCachedMessageCount)
                m_MaxDisplayedMessageCount = m_MaxCachedMessageCount;
            if (m_MessageFontSize < 6)
                m_MessageFontSize = 11;
            if (m_MaxExitedPackagesToShow < 0)
                m_MaxExitedPackagesToShow = 4;
        }

        internal void NotifyChanged()
        {
            OnSettingsChanged?.Invoke(this);
        }
    }
}
