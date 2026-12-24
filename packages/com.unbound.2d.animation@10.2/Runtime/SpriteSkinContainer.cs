using System;
using System.Collections.Generic;
using UnityEngine;

namespace UnityEngine.U2D.Animation
{
    internal class SpriteSkinContainer : ScriptableObject
    {
        private static SpriteSkinContainer s_Instance;

        private readonly List<SpriteSkin> m_SpriteSkins = new List<SpriteSkin>();

        public static SpriteSkinContainer instance
        {
            get
            {
                if (s_Instance == null)
                {
                    s_Instance = CreateInstance<SpriteSkinContainer>();
                    s_Instance.hideFlags = HideFlags.HideAndDontSave;
                }
                return s_Instance;
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticState()
        {
            if (s_Instance != null)
            {
                s_Instance.m_SpriteSkins.Clear();
                DestroyImmediate(s_Instance);
                s_Instance = null;
            }
        }

        public IReadOnlyList<SpriteSkin> spriteSkins => m_SpriteSkins;

        public static event Action<SpriteSkin> onAddedSpriteSkin;
        public static event Action<SpriteSkin> onRemovedSpriteSkin;

        public void AddSpriteSkin(SpriteSkin spriteSkin)
        {
            if (spriteSkin == null || spriteSkin.containerIndex >= 0)
                return;

            spriteSkin.containerIndex = m_SpriteSkins.Count;
            m_SpriteSkins.Add(spriteSkin);
            onAddedSpriteSkin?.Invoke(spriteSkin);
        }

        public void RemoveSpriteSkin(SpriteSkin spriteSkin)
        {
            if (ReferenceEquals(spriteSkin, null))
                return;

            int idx = spriteSkin.containerIndex;
            if (idx < 0 || idx >= m_SpriteSkins.Count || !ReferenceEquals(m_SpriteSkins[idx], spriteSkin))
                return;

            int last = m_SpriteSkins.Count - 1;
            if (idx != last)
            {
                SpriteSkin moved = m_SpriteSkins[last];
                m_SpriteSkins[idx] = moved;
                moved.containerIndex = idx;
            }
            m_SpriteSkins.RemoveAt(last);
            spriteSkin.containerIndex = -1;
            onRemovedSpriteSkin?.Invoke(spriteSkin);
        }
    }
}
