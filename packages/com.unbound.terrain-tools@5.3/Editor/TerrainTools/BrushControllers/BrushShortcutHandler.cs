using System;
using System.Collections.Generic;
using UnityEditor.ShortcutManagement;

namespace UnityEditor.TerrainTools
{
    public class BrushShortcutHandler<TKey>
    {
        private struct ShortcutEntry
        {
            public Action OnPressed;
            public Action OnReleased;
            public bool IsPressed;
        }

        private readonly Dictionary<TKey, ShortcutEntry> m_Entries = new Dictionary<TKey, ShortcutEntry>();

        public virtual void AddActions(TKey key, Action onPressed = null, Action onReleased = null)
        {
            if (m_Entries.TryGetValue(key, out ShortcutEntry entry))
            {
                entry.OnPressed += onPressed;
                entry.OnReleased += onReleased;
                m_Entries[key] = entry;
            }
            else
            {
                m_Entries[key] = new ShortcutEntry
                {
                    OnPressed = onPressed,
                    OnReleased = onReleased,
                    IsPressed = false,
                };
            }
        }

        public void RemoveActions(TKey key)
        {
            m_Entries.Remove(key);
        }

        public void HandleShortcutChanged(ShortcutArguments args, TKey key)
        {
            if (!m_Entries.TryGetValue(key, out ShortcutEntry entry))
                return;

            if (args.stage == ShortcutStage.Begin)
            {
                entry.IsPressed = true;
                m_Entries[key] = entry;
                entry.OnPressed?.Invoke();
            }
            else if (args.stage == ShortcutStage.End)
            {
                entry.IsPressed = false;
                m_Entries[key] = entry;
                entry.OnReleased?.Invoke();
            }
        }

        public bool IsShortcutPressed(TKey key)
        {
            return m_Entries.TryGetValue(key, out ShortcutEntry entry) && entry.IsPressed;
        }
    }
}
