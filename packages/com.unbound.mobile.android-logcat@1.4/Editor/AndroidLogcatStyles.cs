// Copyright (c) 2026 Unbound Contributors
// SPDX-License-Identifier: MIT

using UnityEditor;
using UnityEngine;

namespace Unity.Android.Logcat
{
    internal static class AndroidLogcatStyles
    {
        private const string kDownArrowGuid = "3e35e56330f3dba42af9244a2a5e75ff";
        private const string kUpArrowGuid = "1ea7e0462d1f67845af3090ae85b91cb";
        private const string kPlayOnGuid = "1de78c08a38778745a17417b31e026a5";
        private const string kPlayOffGuid = "e6de30868ce382b458a8f83852862929";
        private const string kResetGuid = "fa4254dccaa1bfd48b7a3728a40a57af";

        private static Texture2D s_DownArrowIcon;
        private static Texture2D s_UpArrowIcon;
        private static Texture2D s_PlayOnIcon;
        private static Texture2D s_PlayOffIcon;
        private static Texture2D s_ResetIcon;

        private static GUIStyle s_MessageStyle;
        private static GUIStyle s_ColumnHeaderStyle;
        private static GUIStyle s_StatusBarStyle;
        private static GUIStyle s_RichTextAreaStyle;

        internal static Texture2D DownArrowIcon => s_DownArrowIcon ?? (s_DownArrowIcon = AndroidLogcatUtilities.LoadPackageAsset<Texture2D>("Editor/Textures/DownArrow.png", kDownArrowGuid));
        internal static Texture2D UpArrowIcon => s_UpArrowIcon ?? (s_UpArrowIcon = AndroidLogcatUtilities.LoadPackageAsset<Texture2D>("Editor/Textures/UpArrow.png", kUpArrowGuid));
        internal static Texture2D PlayOnIcon => s_PlayOnIcon ?? (s_PlayOnIcon = AndroidLogcatUtilities.LoadPackageAsset<Texture2D>("Editor/Textures/PlayOn.png", kPlayOnGuid));
        internal static Texture2D PlayOffIcon => s_PlayOffIcon ?? (s_PlayOffIcon = AndroidLogcatUtilities.LoadPackageAsset<Texture2D>("Editor/Textures/PlayOff.png", kPlayOffGuid));
        internal static Texture2D ResetIcon => s_ResetIcon ?? (s_ResetIcon = AndroidLogcatUtilities.LoadPackageAsset<Texture2D>("Editor/Textures/Reset.png", kResetGuid));

        internal static GUIStyle GetMessageStyle(AndroidLogcatSettings settings)
        {
            if (s_MessageStyle == null)
            {
                s_MessageStyle = new GUIStyle(EditorStyles.label)
                {
                    alignment = TextAnchor.MiddleLeft,
                    clipping = TextClipping.Clip,
                    wordWrap = false,
                    richText = false,
                    padding = new RectOffset(4, 4, 1, 1),
                    margin = new RectOffset(0, 0, 0, 0)
                };
            }

            if (settings != null)
            {
                if (settings.MessageFont != null)
                    s_MessageStyle.font = settings.MessageFont;
                s_MessageStyle.fontSize = settings.MessageFontSize;
            }

            return s_MessageStyle;
        }

        internal static GUIStyle ColumnHeaderStyle
        {
            get
            {
                if (s_ColumnHeaderStyle == null)
                {
                    s_ColumnHeaderStyle = new GUIStyle(EditorStyles.toolbarButton)
                    {
                        alignment = TextAnchor.MiddleLeft,
                        padding = new RectOffset(4, 4, 0, 0)
                    };
                }
                return s_ColumnHeaderStyle;
            }
        }

        internal static GUIStyle StatusBarStyle
        {
            get
            {
                if (s_StatusBarStyle == null)
                {
                    s_StatusBarStyle = new GUIStyle(EditorStyles.toolbar)
                    {
                        alignment = TextAnchor.MiddleLeft
                    };
                }
                return s_StatusBarStyle;
            }
        }

        internal static GUIStyle RichTextAreaStyle
        {
            get
            {
                if (s_RichTextAreaStyle == null)
                {
                    s_RichTextAreaStyle = new GUIStyle(EditorStyles.textArea)
                    {
                        richText = true,
                        wordWrap = true
                    };
                }
                return s_RichTextAreaStyle;
            }
        }

        internal static Color GetAlternatingRowColor(int rowIndex, bool selected)
        {
            if (selected)
                return EditorGUIUtility.isProSkin
                    ? new Color(0.17f, 0.36f, 0.53f, 1f)
                    : new Color(0.24f, 0.49f, 0.90f, 1f);

            if ((rowIndex & 1) == 1)
                return EditorGUIUtility.isProSkin
                    ? new Color(0.22f, 0.22f, 0.22f, 1f)
                    : new Color(0.80f, 0.80f, 0.80f, 1f);

            return EditorGUIUtility.isProSkin
                ? new Color(0.20f, 0.20f, 0.20f, 1f)
                : new Color(0.84f, 0.84f, 0.84f, 1f);
        }
    }
}
