using UnityEngine;

namespace Unity.Cinemachine
{
    public partial class CinemachineBlend
    {
        public ICinemachineCamera CamA;
        public ICinemachineCamera CamB;
        public AnimationCurve BlendCurve;
        public float TimeInBlend;
        public float Duration;

        private CameraState m_State = CameraState.Default;

        public partial interface IBlender
        {
            CameraState GetIntermediateState(ICinemachineCamera CamA, ICinemachineCamera CamB, float t);
        }

        public IBlender CustomBlender { get; set; }

        public float BlendWeight
        {
            get
            {
                if (BlendCurve == null || BlendCurve.length < 2 || IsComplete)
                    return 1f;
                if (Duration <= 0f)
                    return 1f;
                return Mathf.Clamp01(BlendCurve.Evaluate(Mathf.Clamp01(TimeInBlend / Duration)));
            }
        }

        public bool IsValid => (CamA != null && CamA.IsValid) || (CamB != null && CamB.IsValid);
        public bool IsComplete => TimeInBlend >= Duration || !IsValid;

        public string Description
        {
            get
            {
                if (CamB == null || !CamB.IsValid)
                    return "(none)";
                string nameB = CamB.Name;
                if (CamA == null || !CamA.IsValid)
                    return nameB;
                int pct = Mathf.RoundToInt(BlendWeight * 100f);
                return nameB + " " + pct + "% from " + CamA.Name;
            }
        }

        public CameraState State => m_State;

        public CinemachineBlend() { }

        public void CopyFrom(CinemachineBlend src)
        {
            if (src == null)
            {
                ClearBlend();
                return;
            }
            CamA = src.CamA;
            CamB = src.CamB;
            BlendCurve = src.BlendCurve;
            TimeInBlend = src.TimeInBlend;
            Duration = src.Duration;
            CustomBlender = src.CustomBlender;
            m_State = src.m_State;
        }

        public void ClearBlend()
        {
            CamA = null;
            CamB = null;
            BlendCurve = null;
            TimeInBlend = 0f;
            Duration = 0f;
            CustomBlender = null;
            m_State = CameraState.Default;
        }

        public bool Uses(ICinemachineCamera cam)
        {
            if (cam == null)
                return false;
            if (ReferenceEquals(cam, CamA) || ReferenceEquals(cam, CamB))
                return true;
            if (CamA is NestedBlendSource a && a.Blend != null && a.Blend.Uses(cam))
                return true;
            if (CamB is NestedBlendSource b && b.Blend != null && b.Blend.Uses(cam))
                return true;
            return false;
        }

        public void UpdateCameraState(Vector3 worldUp, float deltaTime)
        {
            bool validA = CamA != null && CamA.IsValid;
            bool validB = CamB != null && CamB.IsValid;

            if (validA)
                CamA.UpdateCameraState(worldUp, deltaTime);
            if (validB)
                CamB.UpdateCameraState(worldUp, deltaTime);

            EvaluateBlendState(validA, validB);
        }

        internal void EvaluateStateWithoutUpdatingCameras(Vector3 worldUp, float deltaTime)
        {
            bool validA = CamA != null && CamA.IsValid;
            bool validB = CamB != null && CamB.IsValid;

            // Ensure newly activated cameras with no prior state still initialize once
            if (validA && CamA is CinemachineVirtualCameraBase va && !va.PreviousStateIsValid)
                va.UpdateCameraState(worldUp, deltaTime);
            else if (validA && CamA is NestedBlendSource na && na.Blend != null)
                na.Blend.EvaluateStateWithoutUpdatingCameras(worldUp, deltaTime);

            if (validB && CamB is CinemachineVirtualCameraBase vb && !vb.PreviousStateIsValid)
                vb.UpdateCameraState(worldUp, deltaTime);
            else if (validB && CamB is NestedBlendSource nb && nb.Blend != null)
                nb.Blend.EvaluateStateWithoutUpdatingCameras(worldUp, deltaTime);

            EvaluateBlendState(validA, validB);
        }

        private void EvaluateBlendState(bool validA, bool validB)
        {
            if (!validA && !validB)
            {
                m_State = CameraState.Default;
                return;
            }
            if (!validA)
            {
                m_State = CamB.State;
                return;
            }
            if (!validB)
            {
                m_State = CamA.State;
                return;
            }

            float w = BlendWeight;
            if (CustomBlender != null)
            {
                m_State = CustomBlender.GetIntermediateState(CamA, CamB, w);
            }
            else
            {
                CameraState stateA = CamA.State;
                CameraState stateB = CamB.State;
                m_State = CameraState.Lerp(in stateA, in stateB, w);
            }
        }
    }
}
