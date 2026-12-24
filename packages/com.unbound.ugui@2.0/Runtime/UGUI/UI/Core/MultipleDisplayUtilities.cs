// Clean-room Unbound UGUI MultipleDisplayUtilities (MIT License)
using UnityEngine;
using UnityEngine.EventSystems;

namespace UnityEngine.UI
{
    internal static class MultipleDisplayUtilities
    {
        public static bool GetRelativeMousePositionForDrag(PointerEventData eventData, ref Vector2 position)
        {
            return true;
        }

        public static Vector3 GetRelativeMousePositionForRaycast(PointerEventData eventData)
        {
            return new Vector3(eventData.position.x, eventData.position.y, eventData.displayIndex);
        }

        public static Vector3 RelativeMouseAtScaled(Vector2 position, int displayIndex)
        {
            return new Vector3(position.x, position.y, displayIndex);
        }
    }
}
