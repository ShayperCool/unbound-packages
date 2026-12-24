using UnityEngine;
using UnityEngine.Serialization;

namespace Unity.Cinemachine
{
    [DisallowMultipleComponent]
    [ExecuteAlways]
    public partial class CinemachineExternalCamera : CinemachineVirtualCameraBase
    {
        [FormerlySerializedAs("m_LookAt")]
        public Transform LookAtTarget;

        [FormerlySerializedAs("m_PositionBlending")]
        [FormerlySerializedAs("m_BlendHint")]
        public CinemachineCore.BlendHints BlendHint;

        private Camera m_Camera;
        private CameraState m_State = CameraState.Default;

        public CinemachineExternalCamera() { }

        public override CameraState State => m_State;
        public override Transform Follow { get; set; }
        public override Transform LookAt
        {
            get => LookAtTarget;
            set => LookAtTarget = value;
        }

        protected override void OnEnable()
        {
            base.OnEnable();
            m_Camera = GetComponent<Camera>();
        }

        public override void InternalUpdateCameraState(Vector3 worldUp, float deltaTime)
        {
            if (m_Camera == null)
                m_Camera = GetComponent<Camera>();
            m_State = CameraState.Default;
            m_State.RawPosition = transform.position;
            m_State.RawOrientation = transform.rotation;
            m_State.ReferenceUp = worldUp.AlmostZero() ? Vector3.up : worldUp.normalized;
            if (m_Camera != null)
                m_State.Lens = LensSettings.FromCamera(m_Camera);
            if (LookAtTarget != null)
                m_State.ReferenceLookAt = LookAtTarget.position;
            m_State.BlendHint = (CameraState.BlendHints)((int)BlendHint);
            PreviousStateIsValid = true;
        }
    }
}
