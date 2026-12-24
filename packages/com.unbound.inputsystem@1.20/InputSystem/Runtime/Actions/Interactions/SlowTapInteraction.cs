// Clean-room Unbound Input System implementation.
namespace UnityEngine.InputSystem.Interactions
{
    public unsafe partial class SlowTapInteraction : IInputInteraction
    {
        public float duration;
        public float pressPoint;

        private double m_SlowTapStartTime;

        private float durationOrDefault => duration > 0f ? duration : InputSystem.settings.defaultSlowTapTime;
        private float pressPointOrDefault => pressPoint > 0f ? pressPoint : InputSystem.settings.defaultButtonPressPoint;
        private float releasePointOrDefault => pressPointOrDefault * InputSystem.settings.buttonReleaseThreshold;

        public SlowTapInteraction() { }

        public void Process(ref InputInteractionContext context)
        {
            if (context.isWaiting && context.ControlIsActuated(pressPointOrDefault))
            {
                m_SlowTapStartTime = context.time;
                context.Started();
                return;
            }

            if (context.isStarted && !context.ControlIsActuated(releasePointOrDefault))
            {
                if (context.time - m_SlowTapStartTime >= durationOrDefault)
                    context.Performed();
                else
                    context.Canceled();
            }
        }

        public void Reset()
        {
            m_SlowTapStartTime = 0.0;
        }
    }
}
