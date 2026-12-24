// Clean-room Unbound Input System implementation.
namespace UnityEngine.InputSystem.Interactions
{
    public unsafe partial class TapInteraction : IInputInteraction
    {
        public float duration;
        public float pressPoint;

        private double m_TapStartTime;

        private float durationOrDefault => duration > 0f ? duration : InputSystem.settings.defaultTapTime;
        private float pressPointOrDefault => pressPoint > 0f ? pressPoint : InputSystem.settings.defaultButtonPressPoint;
        private float releasePointOrDefault => pressPointOrDefault * InputSystem.settings.buttonReleaseThreshold;

        public TapInteraction() { }

        public void Process(ref InputInteractionContext context)
        {
            if (context.timerHasExpired)
            {
                context.Canceled();
                return;
            }

            switch (context.phase)
            {
                case InputActionPhase.Waiting:
                    if (context.ControlIsActuated(pressPointOrDefault))
                    {
                        m_TapStartTime = context.time;
                        context.Started();
                        context.SetTimeout(durationOrDefault + 0.00001f);
                    }
                    break;

                case InputActionPhase.Started:
                    if (!context.ControlIsActuated(releasePointOrDefault))
                    {
                        if (context.time - m_TapStartTime <= durationOrDefault)
                            context.Performed();
                        else
                            context.Canceled();
                    }
                    break;
            }
        }

        public void Reset()
        {
            m_TapStartTime = 0.0;
        }
    }
}
