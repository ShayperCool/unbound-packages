using UnityEngine;

namespace Unity.Cinemachine.TargetTracking
{
    public static partial class TrackerSettingsExtensions
    {
        public static float GetMaxDampTime(this TrackerSettings s)
        {
            float d = Mathf.Max(s.PositionDamping.x, Mathf.Max(s.PositionDamping.y, s.PositionDamping.z));
            if (s.BindingMode != BindingMode.WorldSpace && s.BindingMode != BindingMode.LockToTargetOnAssign)
            {
                if (s.AngularDampingMode == AngularDampingMode.Quaternion)
                    d = Mathf.Max(d, s.QuaternionDamping);
                else
                    d = Mathf.Max(d, Mathf.Max(s.RotationDamping.x, Mathf.Max(s.RotationDamping.y, s.RotationDamping.z)));
            }
            return d;
        }
    }
}
