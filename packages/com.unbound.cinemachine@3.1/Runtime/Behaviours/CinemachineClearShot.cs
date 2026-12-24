using UnityEngine;
using UnityEngine.Serialization;

namespace Unity.Cinemachine
{
    [DisallowMultipleComponent]
    [ExecuteAlways]
    public partial class CinemachineClearShot : CinemachineCameraManagerBase
    {
        [FormerlySerializedAs("m_ActivateAfter")]
        public float ActivateAfter = 0f;

        [FormerlySerializedAs("m_MinDuration")]
        public float MinDuration = 0f;

        [FormerlySerializedAs("m_RandomizeChoice")]
        public bool RandomizeChoice = false;

        [SerializeField]
        [HideInInspector]
        [FormerlySerializedAs("m_LookAt")]
        private Transform m_LegacyLookAt;

        [SerializeField]
        [HideInInspector]
        [FormerlySerializedAs("m_Follow")]
        private Transform m_LegacyFollow;

        private float m_ActivationTime;
        private float m_PendingActivationTime;
        private CinemachineVirtualCameraBase m_PendingCamera;

        public CinemachineClearShot() { }

        protected override void Reset()
        {
            base.Reset();
            ActivateAfter = 0f;
            MinDuration = 0f;
            RandomizeChoice = false;
        }

        public void ResetRandomization() { }

        protected internal override void PerformLegacyUpgrade(int streamedVersion) { }

        public override void OnTransitionFromCamera(ICinemachineCamera fromCam, Vector3 worldUp, float deltaTime)
        {
            base.OnTransitionFromCamera(fromCam, worldUp, deltaTime);
            m_ActivationTime = CinemachineCore.CurrentTime;
            m_PendingCamera = null;
        }

        protected override CinemachineVirtualCameraBase ChooseCurrentCamera(Vector3 worldUp, float deltaTime)
        {
            var children = ChildCameras;
            CinemachineVirtualCameraBase best = null;
            float bestQuality = float.MinValue;
            int bestPriority = int.MinValue;

            for (int i = 0; i < children.Count; i++)
            {
                var c = children[i];
                if (c == null || !c.isActiveAndEnabled) continue;
                c.UpdateCameraState(worldUp, deltaTime);
                float q = c.State.ShotQuality;
                int p = c.Priority.Value;
                if (best == null || q > bestQuality + 0.0001f || (Mathf.Abs(q - bestQuality) <= 0.0001f && p > bestPriority))
                {
                    best = c;
                    bestQuality = q;
                    bestPriority = p;
                }
            }

            float now = CinemachineCore.CurrentTime;
            if (LiveChild is CinemachineVirtualCameraBase current && current.isActiveAndEnabled)
            {
                if (now - m_ActivationTime < MinDuration)
                    return current;
                if (!ReferenceEquals(best, current) && ActivateAfter > 0.0001f)
                {
                    if (!ReferenceEquals(best, m_PendingCamera))
                    {
                        m_PendingCamera = best;
                        m_PendingActivationTime = now;
                        return current;
                    }
                    if (now - m_PendingActivationTime < ActivateAfter)
                        return current;
                }
            }

            if (!ReferenceEquals(best, LiveChild))
            {
                m_ActivationTime = now;
                m_PendingCamera = null;
            }
            return best;
        }
    }
}
