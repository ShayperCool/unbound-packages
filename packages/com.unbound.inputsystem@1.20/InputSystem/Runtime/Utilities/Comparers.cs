// Clean-room Unbound Input System implementation.
#pragma warning disable CS0108, CS0114, CS0169, CS0414, CS0618, CS0649, CS0660, CS0661, CS1591

namespace UnityEngine.InputSystem.Utilities
{
    public unsafe partial struct Vector2MagnitudeComparer : global::System.Collections.Generic.IComparer<global::UnityEngine.Vector2>
    {
        public int Compare(global::UnityEngine.Vector2 x, global::UnityEngine.Vector2 y)
        {
            float lx = x.sqrMagnitude;
            float ly = y.sqrMagnitude;
            if (lx < ly) return -1;
            if (lx > ly) return 1;
            return 0;
        }
    }
}
