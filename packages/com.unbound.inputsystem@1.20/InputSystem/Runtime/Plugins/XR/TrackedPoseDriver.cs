// Clean-room Unbound Input System implementation.
#pragma warning disable CS0108, CS0114, CS0169, CS0414, CS0618, CS0649, CS0660, CS0661, CS1591
using System;

namespace UnityEngine.InputSystem.XR
{
    [Serializable]
    public unsafe partial class TrackedPoseDriver : MonoBehaviour, ISerializationCallbackReceiver
    {
        [SerializeField] internal TrackingType m_TrackingType;
        [SerializeField] internal UpdateType m_UpdateType;
        [SerializeField] internal bool m_IgnoreTrackingState;
        [SerializeField] internal InputActionProperty m_PositionInput;
        [SerializeField] internal InputActionProperty m_RotationInput;
        [SerializeField] internal InputActionProperty m_TrackingStateInput;
        [SerializeField] internal InputAction m_PositionAction;
        [SerializeField] internal InputAction m_RotationAction;

        private Vector3 m_CurrentPosition = Vector3.zero;
        private Quaternion m_CurrentRotation = Quaternion.identity;
        private int m_CurrentTrackingState = 3; // Position | Rotation

        public TrackingType trackingType
        {
            get => m_TrackingType;
            set => m_TrackingType = value;
        }

        public UpdateType updateType
        {
            get => m_UpdateType;
            set => m_UpdateType = value;
        }

        public bool ignoreTrackingState
        {
            get => m_IgnoreTrackingState;
            set => m_IgnoreTrackingState = value;
        }

        public InputActionProperty positionInput
        {
            get => m_PositionInput;
            set => m_PositionInput = value;
        }

        public InputActionProperty rotationInput
        {
            get => m_RotationInput;
            set => m_RotationInput = value;
        }

        public InputActionProperty trackingStateInput
        {
            get => m_TrackingStateInput;
            set => m_TrackingStateInput = value;
        }

        public InputAction positionAction
        {
            get => m_PositionInput.action ?? m_PositionAction;
            set => m_PositionInput = new InputActionProperty(value);
        }

        public InputAction rotationAction
        {
            get => m_RotationInput.action ?? m_RotationAction;
            set => m_RotationInput = new InputActionProperty(value);
        }

        public TrackedPoseDriver() { }

        protected virtual void Awake() { }

        protected void Reset()
        {
            m_TrackingType = TrackingType.RotationAndPosition;
            m_UpdateType = UpdateType.UpdateAndBeforeRender;
            m_IgnoreTrackingState = false;
        }

        protected void OnEnable()
        {
            m_PositionInput.action?.Enable();
            m_RotationInput.action?.Enable();
            m_TrackingStateInput.action?.Enable();
            if (m_UpdateType == UpdateType.BeforeRender || m_UpdateType == UpdateType.UpdateAndBeforeRender)
                Application.onBeforeRender += OnBeforeRender;
        }

        protected void OnDisable()
        {
            Application.onBeforeRender -= OnBeforeRender;
            m_PositionInput.action?.Disable();
            m_RotationInput.action?.Disable();
            m_TrackingStateInput.action?.Disable();
        }

        protected virtual void OnDestroy()
        {
            Application.onBeforeRender -= OnBeforeRender;
        }

        protected void UpdateCallback()
        {
            if (m_UpdateType == UpdateType.Update || m_UpdateType == UpdateType.UpdateAndBeforeRender)
                OnUpdate();
        }

        private void Update()
        {
            UpdateCallback();
        }

        protected virtual void OnUpdate()
        {
            PerformUpdate();
        }

        protected virtual void OnBeforeRender()
        {
            if (m_UpdateType == UpdateType.BeforeRender || m_UpdateType == UpdateType.UpdateAndBeforeRender)
                PerformUpdate();
        }

        protected virtual void PerformUpdate()
        {
            var posAct = m_PositionInput.action;
            if (posAct != null && posAct.enabled)
                m_CurrentPosition = posAct.ReadValue<Vector3>();

            var rotAct = m_RotationInput.action;
            if (rotAct != null && rotAct.enabled)
                m_CurrentRotation = rotAct.ReadValue<Quaternion>();

            var stateAct = m_TrackingStateInput.action;
            if (stateAct != null && stateAct.enabled)
                m_CurrentTrackingState = stateAct.ReadValue<int>();

            SetLocalTransform(m_CurrentPosition, m_CurrentRotation);
        }

        protected virtual void SetLocalTransform(Vector3 newPosition, Quaternion newRotation)
        {
            bool posValid = m_IgnoreTrackingState || (m_CurrentTrackingState & 1) != 0;
            bool rotValid = m_IgnoreTrackingState || (m_CurrentTrackingState & 2) != 0;

            if (posValid && (m_TrackingType == TrackingType.RotationAndPosition || m_TrackingType == TrackingType.PositionOnly))
                transform.localPosition = newPosition;

            if (rotValid && (m_TrackingType == TrackingType.RotationAndPosition || m_TrackingType == TrackingType.RotationOnly))
                transform.localRotation = newRotation;
        }

        void ISerializationCallbackReceiver.OnBeforeSerialize() { }
        void ISerializationCallbackReceiver.OnAfterDeserialize() { }

        public enum TrackingType
        {
            RotationAndPosition = 0,
            RotationOnly = 1,
            PositionOnly = 2,
        }

        public enum UpdateType
        {
            UpdateAndBeforeRender = 0,
            Update = 1,
            BeforeRender = 2,
        }
    }
}
