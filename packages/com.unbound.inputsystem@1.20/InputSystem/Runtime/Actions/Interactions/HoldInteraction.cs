// Clean-room Unbound Input System implementation.
namespace UnityEngine.InputSystem.Interactions
{
    public unsafe partial class HoldInteraction : IInputInteraction
    {
        public float duration;
        public float pressPoint;

        private double m_TimePressed;

        private float durationOrDefault => duration > 0f ? duration : InputSystem.settings.defaultHoldTime;
        private float pressPointOrDefault => pressPoint > 0f ? pressPoint : InputSystem.settings.defaultButtonPressPoint;

        public HoldInteraction() { }

        public void Process(ref InputInteractionContext context)
        {
            if (context.timerHasExpired)
            {
                context.PerformedAndStayPerformed();
                return;
            }

            switch (context.phase)
            {
                case InputActionPhase.Waiting:
                    if (context.ControlIsActuated(pressPointOrDefault))
                    {
                        m_TimePressed = context.time;
                        context.Started();
                        context.SetTimeout(durationOrDefault);
                    }
                    break;

                case InputActionPhase.Started:
                    if (context.time - m_TimePressed >= durationOrDefault)
                    {
                        context.PerformedAndStayPerformed();
                    }
                    else if (!context.ControlIsActuated(pressPointOrDefault * InputSystem.settings.buttonReleaseThreshold))
                    {
                        context.Canceled();
                    }
                    break;

                case InputActionPhase.Performed:
                    if (!context.ControlIsActuated(pressPointOrDefault * InputSystem.settings.buttonReleaseThreshold))
                    {
                        context.Canceled();
                    }
                    break;
            }
        }

        public void Reset()
        {
            m_TimePressed = 0.0;
        }
    }
}
