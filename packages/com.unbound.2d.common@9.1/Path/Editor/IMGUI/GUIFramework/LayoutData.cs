using UnityEngine;

namespace UnityEditor.U2D.Common.Path.GUIFramework
{
    internal struct LayoutData
    {
        public static readonly LayoutData zero = new LayoutData { index = -1, distance = float.MaxValue };
        public int index;
        public float distance;
        public Vector3 position;
        public Vector3 forward;
        public Vector3 up;
        public Vector3 right;
        public object userData;

        public static LayoutData Nearest(LayoutData currentData, LayoutData newData)
        {
            return newData.distance <= currentData.distance ? newData : currentData;
        }
    }
}
