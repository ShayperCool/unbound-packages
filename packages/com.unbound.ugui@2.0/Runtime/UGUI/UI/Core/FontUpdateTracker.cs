// Clean-room Unbound UGUI FontUpdateTracker (MIT License)
using System.Collections.Generic;
using UnityEngine;

namespace UnityEngine.UI
{
    public static partial class FontUpdateTracker
    {
        private static readonly Dictionary<Font, HashSet<Text>> m_Tracked = new Dictionary<Font, HashSet<Text>>();

        public static void TrackText(Text t)
        {
            if (t == null || t.font == null)
                return;

            if (!m_Tracked.TryGetValue(t.font, out var exists))
            {
                if (m_Tracked.Count == 0)
                    Font.textureRebuilt += RebuildForFont;
                exists = new HashSet<Text>();
                m_Tracked.Add(t.font, exists);
            }
            exists.Add(t);
        }

        private static void RebuildForFont(Font f)
        {
            if (f == null || !m_Tracked.TryGetValue(f, out var texts))
                return;

            foreach (var text in texts)
            {
                if (text != null)
                    text.FontTextureChanged();
            }
        }

        public static void UntrackText(Text t)
        {
            if (t == null || t.font == null)
                return;

            if (!m_Tracked.TryGetValue(t.font, out var texts))
                return;

            texts.Remove(t);
            if (texts.Count == 0)
            {
                m_Tracked.Remove(t.font);
                if (m_Tracked.Count == 0)
                    Font.textureRebuilt -= RebuildForFont;
            }
        }

        internal static void ResetStaticsForDomainReload()
        {
            if (m_Tracked.Count > 0)
                Font.textureRebuilt -= RebuildForFont;
            m_Tracked.Clear();
        }
    }
}
