using System.Collections.Generic;
using UnityEngine.U2D;

namespace UnityEditor.U2D.SpriteShape
{
    internal class AngleRangeController
    {
        internal List<AngleRange> angleRanges { get; set; }
        internal int selectedIndex { get; set; }

        internal void SelectIndex(int index)
        {
            if (angleRanges == null || angleRanges.Count == 0)
            {
                selectedIndex = -1;
                return;
            }
            selectedIndex = UnityEngine.Mathf.Clamp(index, 0, angleRanges.Count - 1);
        }
    }
}
