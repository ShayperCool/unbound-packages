using System;
using UnityEngine;

namespace Unity.Cinemachine.TargetTracking
{
    [Serializable]
    public partial struct TrackerSettings
    {
        public BindingMode BindingMode;
        public Vector3 PositionDamping;
        public AngularDampingMode AngularDampingMode;
        public Vector3 RotationDamping;
        public float QuaternionDamping;

        public static TrackerSettings Default => new TrackerSettings
        {
            BindingMode = BindingMode.WorldSpace,
            PositionDamping = Vector3.one,
            AngularDampingMode = AngularDampingMode.Euler,
            RotationDamping = Vector3.one,
            QuaternionDamping = 1f,
        };

        public void Validate()
        {
            PositionDamping.x = Mathf.Max(0f, PositionDamping.x);
            PositionDamping.y = Mathf.Max(0f, PositionDamping.y);
            PositionDamping.z = Mathf.Max(0f, PositionDamping.z);
            RotationDamping.x = Mathf.Max(0f, RotationDamping.x);
            RotationDamping.y = Mathf.Max(0f, RotationDamping.y);
            RotationDamping.z = Mathf.Max(0f, RotationDamping.z);
            QuaternionDamping = Mathf.Max(0f, QuaternionDamping);
        }
    }
}
