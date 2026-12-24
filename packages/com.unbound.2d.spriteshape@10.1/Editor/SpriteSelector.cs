using UnityEngine;

namespace UnityEditor.U2D
{
    internal class SpriteSelector
    {
        internal int selectedIndex { get; set; }

        internal void UpdateSelection(int count)
        {
            selectedIndex = count > 0 ? Mathf.Clamp(selectedIndex, 0, count - 1) : 0;
        }
    }
}
