using System;
using UnityEngine;

namespace UnityEditor.TerrainTools
{
    internal class DefaultBrushModifierKeys : IBrushModifierKeyController
    {
        public event Action<BrushModifierKey> OnModifierPressed;
        public event Action<BrushModifierKey> OnModifierReleased;

        public bool ModifierActive(BrushModifierKey k)
        {
            Event current = Event.current;
            if (current == null)
                return false;

            return k switch
            {
                BrushModifierKey.BRUSH_MOD_INVERT => current.shift,
                BrushModifierKey.BRUSH_MOD_1 => current.control,
                BrushModifierKey.BRUSH_MOD_2 => current.alt,
                BrushModifierKey.BRUSH_MOD_3 => current.command,
                _ => false,
            };
        }

        public void OnEnterToolMode() { }
        public void OnExitToolMode() { }

        internal void NotifyPressed(BrushModifierKey k) => OnModifierPressed?.Invoke(k);
        internal void NotifyReleased(BrushModifierKey k) => OnModifierReleased?.Invoke(k);
    }
}
