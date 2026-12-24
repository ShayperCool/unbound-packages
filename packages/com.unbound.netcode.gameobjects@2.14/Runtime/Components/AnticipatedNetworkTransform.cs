using UnityEngine;

namespace Unity.Netcode.Components
{
    [AddComponentMenu("Netcode/Anticipated Network Transform")]
    [DisallowMultipleComponent]
    [HelpURL("https://docs.unity3d.com/Packages/com.unity.netcode.gameobjects@latest/?subfolder=/manual/advanced-topics/client-anticipation.html")]
    public class AnticipatedNetworkTransform : NetworkTransform
    {
        public struct TransformState
        {
            public Vector3 Position;
            public Quaternion Rotation;
            public Vector3 Scale;
        }

        [SerializeField]
        public StaleDataHandling StaleDataHandling = StaleDataHandling.Reanticipate;

        private TransformState m_AnticipatedState;
        private TransformState m_AuthoritativeState;
        private TransformState m_PreviousAnticipatedState;
        private bool m_ShouldReanticipate;

        private bool m_IsSmoothing;
        private TransformState m_SmoothFrom;
        private TransformState m_SmoothTo;
        private float m_SmoothDuration;
        private float m_SmoothElapsed;

        public TransformState AnticipatedState => m_AnticipatedState;
        public TransformState AuthoritativeState => m_AuthoritativeState;
        public TransformState PreviousAnticipatedState => m_PreviousAnticipatedState;
        public bool ShouldReanticipate => m_ShouldReanticipate;

        public AnticipatedNetworkTransform() { }

        public void AnticipateMove(Vector3 newPosition)
        {
            var next = m_AnticipatedState;
            next.Position = newPosition;
            AnticipateState(next);
        }

        public void AnticipateRotate(Quaternion newRotation)
        {
            var next = m_AnticipatedState;
            next.Rotation = newRotation;
            AnticipateState(next);
        }

        public void AnticipateScale(Vector3 newScale)
        {
            var next = m_AnticipatedState;
            next.Scale = newScale;
            AnticipateState(next);
        }

        public void AnticipateState(TransformState newState)
        {
            m_PreviousAnticipatedState = m_AnticipatedState;
            m_AnticipatedState = newState;
            m_IsSmoothing = false;
            if (PositionInLocalSpace) transform.localPosition = newState.Position;
            else transform.position = newState.Position;
            if (RotationInLocalSpace) transform.localRotation = newState.Rotation;
            else transform.rotation = newState.Rotation;
            transform.localScale = newState.Scale;
        }

        public void Smooth(TransformState from, TransformState to, float durationSeconds)
        {
            if (durationSeconds <= 0f)
            {
                AnticipateState(to);
                return;
            }
            m_SmoothFrom = from;
            m_SmoothTo = to;
            m_SmoothDuration = durationSeconds;
            m_SmoothElapsed = 0f;
            m_IsSmoothing = true;
        }

        public override void OnNetworkSpawn()
        {
            base.OnNetworkSpawn();
            var cur = new TransformState
            {
                Position = GetSpaceRelativePosition(false),
                Rotation = GetSpaceRelativeRotation(false),
                Scale = GetScale(false),
            };
            m_AuthoritativeState = cur;
            m_AnticipatedState = cur;
            m_PreviousAnticipatedState = cur;
        }

        protected internal override void InternalOnNetworkPostSpawn() => base.InternalOnNetworkPostSpawn();
        protected internal override void InternalOnNetworkSessionSynchronized() => base.InternalOnNetworkSessionSynchronized();
        protected override void OnBeforeUpdateTransformState() => base.OnBeforeUpdateTransformState();
        public override void OnNetworkDespawn() => base.OnNetworkDespawn();
        public override void OnDestroy() => base.OnDestroy();
        protected override void OnTransformUpdated() => base.OnTransformUpdated();

        protected override void OnNetworkTransformStateUpdated(ref NetworkTransformState oldState, ref NetworkTransformState newState)
        {
            base.OnNetworkTransformStateUpdated(ref oldState, ref newState);
            m_AuthoritativeState = new TransformState
            {
                Position = newState.GetPosition(),
                Rotation = newState.GetRotation(),
                Scale = newState.GetScale(),
            };
            m_ShouldReanticipate = StaleDataHandling == StaleDataHandling.Reanticipate;
        }

        public override void OnUpdate()
        {
            base.OnUpdate();
            if (m_IsSmoothing)
            {
                m_SmoothElapsed += Time.deltaTime;
                float t = Mathf.Clamp01(m_SmoothElapsed / m_SmoothDuration);
                var blended = new TransformState
                {
                    Position = Vector3.Lerp(m_SmoothFrom.Position, m_SmoothTo.Position, t),
                    Rotation = Quaternion.Slerp(m_SmoothFrom.Rotation, m_SmoothTo.Rotation, t),
                    Scale = Vector3.Lerp(m_SmoothFrom.Scale, m_SmoothTo.Scale, t),
                };
                AnticipateState(blended);
                if (t >= 1f) m_IsSmoothing = false;
            }
        }
    }
}
