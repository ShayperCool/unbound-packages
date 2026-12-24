using UnityEngine;

namespace UnityEditor.U2D.Common.Path
{
    internal class PointRectSelector : RectSelector<Vector3>
    {
        public override bool Select(Vector3 element)
        {
            Vector2 guiPoint = HandleUtility.WorldToGUIPoint(element);
            return guiRect.Contains(guiPoint);
        }
    }
}
