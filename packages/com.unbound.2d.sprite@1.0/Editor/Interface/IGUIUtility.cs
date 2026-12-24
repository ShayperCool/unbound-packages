#if UNITY_EDITOR
using UnityEngine;

namespace UnityEditor.U2D.Sprites
{
    internal interface IGUIUtility
    {
        int hotControl { get; set; }
        int keyboardControl { get; set; }
        int GetControlID(int hint, FocusType focus);
        void RotateAroundPivot(float angle, Vector2 pivotPoint);
    }

    internal class GUIUtilitySystem : IGUIUtility
    {
        public int hotControl
        {
            get => GUIUtility.hotControl;
            set => GUIUtility.hotControl = value;
        }

        public int keyboardControl
        {
            get => GUIUtility.keyboardControl;
            set => GUIUtility.keyboardControl = value;
        }

        public int GetControlID(int hint, FocusType focus) => GUIUtility.GetControlID(hint, focus);
        public void RotateAroundPivot(float angle, Vector2 pivotPoint) => GUIUtility.RotateAroundPivot(angle, pivotPoint);
    }
}
#endif
