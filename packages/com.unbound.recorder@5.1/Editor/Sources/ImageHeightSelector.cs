// Copyright (c) 2026 Unbound Engine Contributors
// Licensed under the MIT License. See LICENSE.md in the package root.

using System;
using System.Collections.Generic;
using UnityEngine;

namespace UnityEditor.Recorder
{
    internal class ImageHeightSelector
    {
        private static readonly ImageHeight[] s_Heights =
        {
            ImageHeight.Window,
            ImageHeight.x240p_240,
            ImageHeight.x480p_480,
            ImageHeight.x720p_HD,
            ImageHeight.x1080p_FHD,
            ImageHeight.x1440p_QHD,
            ImageHeight.x2160p_4K,
            ImageHeight.x2880p_5K,
            ImageHeight.x4320p_8K,
            ImageHeight.Custom
        };

        private static readonly string[] s_Labels =
        {
            "Match Window Size",
            "240p",
            "480p",
            "HD - 720p",
            "FHD - 1080p",
            "QHD - 1440p",
            "4K - 2160p",
            "5K - 2880p",
            "8K - 4320p",
            "Custom"
        };

        private readonly List<ImageHeight> m_Options = new List<ImageHeight>();
        private readonly List<GUIContent> m_Labels = new List<GUIContent>();

        public ImageHeightSelector(ImageHeight maxSupportedHeight = ImageHeight.x4320p_8K, bool allowWindow = true)
        {
            int maxH = (int)maxSupportedHeight;
            for (int i = 0; i < s_Heights.Length; i++)
            {
                var h = s_Heights[i];
                if (h == ImageHeight.Window && !allowWindow)
                    continue;
                if (h != ImageHeight.Window && h != ImageHeight.Custom && (int)h > maxH)
                    continue;
                m_Options.Add(h);
                m_Labels.Add(new GUIContent(s_Labels[i]));
            }
        }

        public ImageHeight Popup(Rect rect, GUIContent label, ImageHeight current)
        {
            int idx = m_Options.IndexOf(current);
            if (idx < 0)
                idx = m_Options.IndexOf(ImageHeight.Custom);
            if (idx < 0)
                idx = 0;

            int next = EditorGUI.Popup(rect, label, idx, m_Labels.ToArray());
            return (next >= 0 && next < m_Options.Count) ? m_Options[next] : current;
        }
    }
}
