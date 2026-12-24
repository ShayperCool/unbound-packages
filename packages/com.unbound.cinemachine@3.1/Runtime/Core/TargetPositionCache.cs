using UnityEngine;

namespace Unity.Cinemachine
{
    public partial class TargetPositionCache
    {
        public TargetPositionCache() { }

        public static Vector3 GetTargetPosition(Transform target)
        {
            return target != null ? target.position : Vector3.zero;
        }

        public static Quaternion GetTargetRotation(Transform target)
        {
            return target != null ? target.rotation : Quaternion.identity;
        }
    }
}
