// Clean-room Unbound Input System implementation.
namespace UnityEngine.InputSystem.Interactions
{
    public unsafe partial class PressInteraction : IInputInteraction
    {
        public float pressPoint;
        public PressBehavior behavior;

        private bool m_WaitingForRelease;

        private float pressPointOrDefault => pressPoint > 0f ? pressPoint : InputSystem.settings.defaultButtonPressPoint;
        private float releasePointOrDefault => pressPointOrDefault * InputSystem.settings.buttonReleaseThreshold;

        public PressInteraction() { }

        public void Process(ref InputInteractionContext context)
        {
            float actuation = context.ComputeMagnitude();
            switch (behavior)
            {
                case PressBehavior.PressOnly:
                    if (m_WaitingForRelease)
                    {
                        if (actuation <= releasePointOrDefault)
                        {
                            m_WaitingForRelease = false;
                            context.Canceled();
                        }
                    }
                    else if (actuation >= pressPointOrDefault)
                    {
                        m_WaitingForRelease = true;
                        context.PerformedAndStayPerformed();
                    }
                    break;

                case PressBehavior.ReleaseOnly:
                    if (m_WaitingForRelease)
                    {
                        if (actuation <= releasePointOrDefault)
                        {
                            m_WaitingForRelease = false;
                            context.Performed();
                        }
                    }
                    else if (actuation >= pressPointOrDefault)
                    {
                        m_WaitingForRelease = true;
                        context.Started();
                    }
                    break;

                case PressBehavior.PressAndRelease:
                    if (m_WaitingForRelease)
                    {
                        if (actuation <= releasePointOrDefault)
                        {
                            m_WaitingForRelease = false;
                            context.Performed();
                        }
                    }
                    else if (actuation >= pressPointOrDefault)
                    {
                        m_WaitingForRelease = true;
                        context.PerformedAndStayPerformed();
                    }
                    break;
            }
        }

        public void Reset()
        {
            m_WaitingForRelease = false;
        }
    }
}
