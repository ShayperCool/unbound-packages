using UnityEngine;

namespace UnityEditor.U2D.Common.Path
{
    internal static class EditablePathUtility
    {
        public static int Mod(int value, int period)
        {
            if (period <= 0) return 0;
            int r = value % period;
            return r < 0 ? r + period : r;
        }

        public static Vector3 ProjectPointOnPlane(Vector3 planeOrigin, Vector3 planeNormal, Vector3 point)
        {
            float d = Vector3.Dot(point - planeOrigin, planeNormal);
            return point - planeNormal * d;
        }
    }
}
