using UnityEngine;

namespace Unity.Cinemachine
{
    public static partial class UnityQuaternionExtensions
    {
        public static Quaternion SlerpWithReferenceUp(Quaternion qA, Quaternion qB, float t, Vector3 up)
        {
            Vector3 dirA = (qA * Vector3.forward).ProjectOntoPlane(up);
            Vector3 dirB = (qB * Vector3.forward).ProjectOntoPlane(up);
            if (dirA.AlmostZero() || dirB.AlmostZero())
                return Quaternion.Slerp(qA, qB, t);

            Quaternion qBase = Quaternion.LookRotation(dirA, up);
            Quaternion qA1 = Quaternion.Inverse(qBase) * qA;
            Quaternion qB1 = Quaternion.Inverse(qBase) * qB;
            Vector3 eA = qA1.eulerAngles;
            Vector3 eB = qB1.eulerAngles;
            float x = Mathf.LerpAngle(eA.x, eB.x, t);
            float y = Mathf.LerpAngle(eA.y, eB.y, t);
            float z = Mathf.LerpAngle(eA.z, eB.z, t);
            return qBase * Quaternion.Euler(x, y, z);
        }

        public static Vector2 GetCameraRotationToTarget(this Quaternion orient, Vector3 lookAtDir, Vector3 worldUp)
        {
            if (lookAtDir.AlmostZero())
                return Vector2.zero;

            Quaternion worldToLocal = Quaternion.Inverse(orient);
            Vector3 up = worldToLocal * worldUp;
            lookAtDir = worldToLocal * lookAtDir;

            float angleH = 0f;
            Vector3 targetH = lookAtDir.ProjectOntoPlane(up);
            if (!targetH.AlmostZero())
            {
                Vector3 currentH = Vector3.forward.ProjectOntoPlane(up);
                if (currentH.AlmostZero())
                    currentH = Vector3.Dot(Vector3.forward, up) > 0f ? Vector3.down : Vector3.up;
                angleH = UnityVectorExtensions.SignedAngle(currentH, targetH, up);
            }

            Quaternion qH = Quaternion.AngleAxis(angleH, up);
            float angleV = UnityVectorExtensions.SignedAngle(
                qH * Vector3.forward, lookAtDir, qH * Vector3.right);
            return new Vector2(angleV, angleH);
        }

        public static Quaternion ApplyCameraRotation(this Quaternion orient, Vector2 rot, Vector3 worldUp)
        {
            Quaternion qv = Quaternion.AngleAxis(rot.x, Vector3.right);
            Quaternion qh = Quaternion.AngleAxis(rot.y, worldUp);
            return (qh * orient) * qv;
        }
    }
}
