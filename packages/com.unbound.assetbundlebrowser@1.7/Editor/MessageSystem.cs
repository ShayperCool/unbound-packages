// Copyright (c) 2026 Unbound Contributors
// Licensed under the MIT License. See LICENSE.md in the package root.

using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace AssetBundleBrowser
{
    /// <summary>
    /// Diagnostic flag, severity rollup, and icon registry for bundles, folders, and assets.
    /// </summary>
    internal static class MessageSystem
    {
        [Flags]
        internal enum MessageFlag
        {
            None = 0,

            // Severity category masks
            Info = 1 << 0,
            Warning = 1 << 1,
            Error = 1 << 2,

            // Info diagnostics
            EmptyBundle = (1 << 3) | Info,
            EmptyFolder = (1 << 4) | Info,

            // Warning diagnostics
            AssetsDuplicatedInMultBundles = (1 << 5) | Warning,
            VariantBundleMismatch = (1 << 6) | Warning,
            WarningInChildren = (1 << 7) | Warning,

            // Error diagnostics
            SceneBundleConflict = (1 << 8) | Error,
            DependencySceneConflict = (1 << 9) | Error,
            ErrorInChildren = (1 << 10) | Error,
        }

        private const int CategoryMask = (int)(MessageFlag.Info | MessageFlag.Warning | MessageFlag.Error);

        internal struct Message
        {
            internal string message;
            internal MessageType severity;

            internal Message(string text, MessageType type)
            {
                message = text;
                severity = type;
            }

            internal Texture2D icon => GetIcon(severity);
        }

        internal struct MessageState
        {
            private MessageFlag m_Flags;

            internal void Clear()
            {
                m_Flags = MessageFlag.None;
            }

            internal void SetFlag(MessageFlag flag, bool on)
            {
                int specificBit = (int)flag & ~CategoryMask;
                if (on)
                {
                    m_Flags |= (MessageFlag)specificBit;
                }
                else
                {
                    m_Flags &= (MessageFlag)~specificBit;
                }
            }

            internal bool IsSet(MessageFlag flag)
            {
                int specificBit = (int)flag & ~CategoryMask;
                if (specificBit == 0)
                {
                    return HighestMessageLevel() == SeverityOf(flag);
                }
                return ((int)m_Flags & specificBit) == specificBit;
            }

            internal bool HasMessages()
            {
                return m_Flags != MessageFlag.None;
            }

            internal MessageType HighestMessageLevel()
            {
                int bits = (int)m_Flags;
                if (bits == 0)
                {
                    return MessageType.None;
                }

                if ((bits & (
                        ((int)MessageFlag.SceneBundleConflict & ~CategoryMask) |
                        ((int)MessageFlag.DependencySceneConflict & ~CategoryMask) |
                        ((int)MessageFlag.ErrorInChildren & ~CategoryMask))) != 0)
                {
                    return MessageType.Error;
                }

                if ((bits & (
                        ((int)MessageFlag.AssetsDuplicatedInMultBundles & ~CategoryMask) |
                        ((int)MessageFlag.VariantBundleMismatch & ~CategoryMask) |
                        ((int)MessageFlag.WarningInChildren & ~CategoryMask))) != 0)
                {
                    return MessageType.Warning;
                }

                if ((bits & (
                        ((int)MessageFlag.EmptyBundle & ~CategoryMask) |
                        ((int)MessageFlag.EmptyFolder & ~CategoryMask))) != 0)
                {
                    return MessageType.Info;
                }

                return MessageType.None;
            }

            internal void AppendMessages(List<Message> output)
            {
                if (output == null || m_Flags == MessageFlag.None)
                {
                    return;
                }

                if (IsSet(MessageFlag.SceneBundleConflict))
                {
                    output.Add(GetMessage(MessageFlag.SceneBundleConflict));
                }
                if (IsSet(MessageFlag.DependencySceneConflict))
                {
                    output.Add(GetMessage(MessageFlag.DependencySceneConflict));
                }
                if (IsSet(MessageFlag.ErrorInChildren))
                {
                    output.Add(GetMessage(MessageFlag.ErrorInChildren));
                }
                if (IsSet(MessageFlag.AssetsDuplicatedInMultBundles))
                {
                    output.Add(GetMessage(MessageFlag.AssetsDuplicatedInMultBundles));
                }
                if (IsSet(MessageFlag.VariantBundleMismatch))
                {
                    output.Add(GetMessage(MessageFlag.VariantBundleMismatch));
                }
                if (IsSet(MessageFlag.WarningInChildren))
                {
                    output.Add(GetMessage(MessageFlag.WarningInChildren));
                }
                if (IsSet(MessageFlag.EmptyBundle))
                {
                    output.Add(GetMessage(MessageFlag.EmptyBundle));
                }
                if (IsSet(MessageFlag.EmptyFolder))
                {
                    output.Add(GetMessage(MessageFlag.EmptyFolder));
                }
            }
        }

        private static Texture2D s_ErrorIcon;
        private static Texture2D s_WarningIcon;
        private static Texture2D s_InfoIcon;
        private static bool s_IconsLoaded;

        internal static Texture2D GetIcon(MessageType severity)
        {
            if (severity == MessageType.None)
            {
                return null;
            }

            if (!s_IconsLoaded)
            {
                s_IconsLoaded = true;
                s_ErrorIcon = EditorGUIUtility.FindTexture("console.erroricon.sml");
                s_WarningIcon = EditorGUIUtility.FindTexture("console.warnicon.sml");
                s_InfoIcon = EditorGUIUtility.FindTexture("console.infoicon.sml");
            }

            switch (severity)
            {
                case MessageType.Error:
                    return s_ErrorIcon;
                case MessageType.Warning:
                    return s_WarningIcon;
                case MessageType.Info:
                    return s_InfoIcon;
                default:
                    return null;
            }
        }

        internal static MessageType SeverityOf(MessageFlag flag)
        {
            if ((flag & MessageFlag.Error) != 0) return MessageType.Error;
            if ((flag & MessageFlag.Warning) != 0) return MessageType.Warning;
            if ((flag & MessageFlag.Info) != 0) return MessageType.Info;
            return MessageType.None;
        }

        internal static Message GetMessage(MessageFlag flag)
        {
            switch (flag)
            {
                case MessageFlag.EmptyBundle:
                    return new Message(
                        "This bundle is empty. Empty bundles cannot be saved with the scene and will disappear from this list if Unity restarts or if various other refresh actions occur.",
                        MessageType.Info);
                case MessageFlag.EmptyFolder:
                    return new Message(
                        "This folder is either empty or contains only empty children. Empty items cannot be saved with the scene and will disappear from this list if Unity restarts or if various other refresh actions occur.",
                        MessageType.Info);
                case MessageFlag.AssetsDuplicatedInMultBundles:
                    return new Message(
                        "Assets being pulled into this bundle due to dependencies are also being pulled into other bundles. This will cause duplication in memory.",
                        MessageType.Warning);
                case MessageFlag.VariantBundleMismatch:
                    return new Message(
                        "Variants of this bundle do not have the same asset list. Variants should contain matching asset names.",
                        MessageType.Warning);
                case MessageFlag.WarningInChildren:
                    return new Message(
                        "Warning in child(ren).",
                        MessageType.Warning);
                case MessageFlag.SceneBundleConflict:
                    return new Message(
                        "A bundle with one or more scene assets must only contain scene assets. This bundle has scene assets and non-scene assets.",
                        MessageType.Error);
                case MessageFlag.DependencySceneConflict:
                    return new Message(
                        "This folder contains both scene assets and non-scene assets, which cannot be combined in the same AssetBundle.",
                        MessageType.Error);
                case MessageFlag.ErrorInChildren:
                    return new Message(
                        "Error in child(ren).",
                        MessageType.Error);
                default:
                    return new Message(string.Empty, MessageType.None);
            }
        }
    }
}
