using UnityEngine;

namespace Unity.Cinemachine
{
    public static partial class CameraStateExtensions
    {
        public static bool HasLookAt(this CameraState s)
        {
            return !float.IsNaN(s.ReferenceLookAt.x);
        }

        public static Vector3 GetCorrectedPosition(this CameraState s)
        {
            return s.RawPosition + s.PositionCorrection;
        }

        public static Quaternion GetCorrectedOrientation(this CameraState s)
        {
            return s.RawOrientation * s.OrientationCorrection;
        }

        public static Vector3 GetFinalPosition(this CameraState s)
        {
            return s.RawPosition + s.PositionCorrection;
        }

        public static Quaternion GetFinalOrientation(this CameraState s)
        {
            Quaternion rot = s.RawOrientation * s.OrientationCorrection;
            if (Mathf.Abs(s.Lens.Dutch) > UnityVectorExtensions.Epsilon)
                rot = rot * Quaternion.AngleAxis(s.Lens.Dutch, Vector3.forward);
            return rot;
        }

        public static int GetNumCustomBlendables(this CameraState s)
        {
            return s.m_CustomBlendables.NumItems;
        }

        public static CameraState.CustomBlendableItems.Item GetCustomBlendable(this CameraState s, int index)
        {
            return s.m_CustomBlendables.GetItem(index);
        }

        public static int FindCustomBlendable(this CameraState s, Object custom)
        {
            return s.m_CustomBlendables.FindIndex(custom);
        }

        public static bool IsTargetOffscreen(this CameraState state)
        {
            if (!state.HasLookAt())
                return false;
            Vector3 dir = state.ReferenceLookAt - state.GetFinalPosition();
            Quaternion inv = Quaternion.Inverse(state.GetFinalOrientation());
            Vector3 local = inv * dir;
            if (local.z <= 0f)
                return true;
            if (state.Lens.Orthographic)
            {
                float hh = state.Lens.OrthographicSize;
                float hw = hh * state.Lens.Aspect;
                return Mathf.Abs(local.x) > hw || Mathf.Abs(local.y) > hh;
            }
            float tanHalfFov = Mathf.Tan(state.Lens.FieldOfView * 0.5f * Mathf.Deg2Rad);
            float h = local.z * tanHalfFov;
            float w = h * state.Lens.Aspect;
            return Mathf.Abs(local.x) > w || Mathf.Abs(local.y) > h;
        }
    }
}
