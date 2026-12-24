using UnityEngine;

namespace Unity.Cinemachine
{
    public partial class CinemachineBrainEvents : CinemachineMixerEventsBase
    {
        public CinemachineBrain Brain;
        public CinemachineCore.BrainEvent BrainUpdatedEvent = new CinemachineCore.BrainEvent();

        public CinemachineBrainEvents() { }

        protected override ICinemachineMixer GetMixer()
        {
            if (Brain == null)
                Brain = GetComponent<CinemachineBrain>();
            return Brain;
        }

        protected override void OnEnable()
        {
            base.OnEnable();
            CinemachineCore.CameraUpdatedEvent.AddListener(OnBrainUpdated);
        }

        protected override void OnDisable()
        {
            CinemachineCore.CameraUpdatedEvent.RemoveListener(OnBrainUpdated);
            base.OnDisable();
        }

        private void OnBrainUpdated(CinemachineBrain brain)
        {
            var target = Brain != null ? Brain : GetComponent<CinemachineBrain>();
            if (target != null && ReferenceEquals(brain, target))
                BrainUpdatedEvent?.Invoke(brain);
        }
    }
}
