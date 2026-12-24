// Clean-room Unbound Input System implementation.
#pragma warning disable CS0108, CS0114, CS0169, CS0414, CS0618, CS0649, CS0660, CS0661, CS1591

namespace UnityEngine.InputSystem.EnhancedTouch
{
    public static unsafe partial class EnhancedTouchSupport
    {
        internal static int s_Enabled;

        public static bool enabled => s_Enabled > 0;

        public static void Enable()
        {
            s_Enabled++;
            if (s_Enabled == 1)
                Touch.EnableTracking();
        }

        public static void Disable()
        {
            if (s_Enabled <= 0)
                return;
            s_Enabled--;
            if (s_Enabled == 0)
                Touch.DisableTracking();
        }

        internal static void Reset()
        {
            s_Enabled = 0;
            Touch.DisableTracking();
        }
    }
}
