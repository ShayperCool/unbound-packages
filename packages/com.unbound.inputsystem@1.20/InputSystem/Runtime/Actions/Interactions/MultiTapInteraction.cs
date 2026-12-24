// Clean-room Unbound Input System implementation.
namespace UnityEngine.InputSystem.Interactions
{
    public unsafe partial class MultiTapInteraction : IInputInteraction<float>
    {
        public float tapTime;
        public float tapDelay;
        public int tapCount = 2;
        public float pressPoint;

        private TapPhase m_CurrentTapPhase;
        private int m_CurrentTapCount;
        private double m_CurrentTapStartTime;
        private double m_LastTapReleaseTime;

        private float tapTimeOrDefault => tapTime > 0f ? tapTime : InputSystem.settings.defaultTapTime;
        private float tapDelayOrDefault => tapDelay > 0f ? tapDelay : InputSystem.settings.multiTapDelayTime;
        private float pressPointOrDefault => pressPoint > 0f ? pressPoint : InputSystem.settings.defaultButtonPressPoint;
        private float releasePointOrDefault => pressPointOrDefault * InputSystem.settings.buttonReleaseThreshold;

        public MultiTapInteraction() { }

        public void Process(ref InputInteractionContext context)
        {
            if (context.timerHasExpired)
            {
                context.Canceled();
                return;
            }

            switch (m_CurrentTapPhase)
            {
                case TapPhase.None:
                    if (context.ControlIsActuated(pressPointOrDefault))
                    {
                        m_CurrentTapPhase = TapPhase.WaitingForNextRelease;
                        m_CurrentTapStartTime = context.time;
                        context.Started();
                        float maxTapTime = tapTimeOrDefault;
                        context.SetTimeout(maxTapTime);
                        context.SetTotalTimeoutCompletionTime(maxTapTime * tapCount + (tapCount - 1) * tapDelayOrDefault);
                    }
                    break;

                case TapPhase.WaitingForNextRelease:
                    if (!context.ControlIsActuated(releasePointOrDefault))
                    {
                        if (context.time - m_CurrentTapStartTime <= tapTimeOrDefault)
                        {
                            m_CurrentTapCount++;
                            if (m_CurrentTapCount >= tapCount)
                            {
                                context.Performed();
                            }
                            else
                            {
                                m_CurrentTapPhase = TapPhase.WaitingForNextPress;
                                m_LastTapReleaseTime = context.time;
                                context.SetTimeout(tapDelayOrDefault);
                            }
                        }
                        else
                        {
                            context.Canceled();
                        }
                    }
                    break;

                case TapPhase.WaitingForNextPress:
                    if (context.ControlIsActuated(pressPointOrDefault))
                    {
                        if (context.time - m_LastTapReleaseTime <= tapDelayOrDefault)
                        {
                            m_CurrentTapPhase = TapPhase.WaitingForNextRelease;
                            m_CurrentTapStartTime = context.time;
                            context.SetTimeout(tapTimeOrDefault);
                        }
                        else
                        {
                            context.Canceled();
                        }
                    }
                    break;
            }
        }

        public void Reset()
        {
            m_CurrentTapPhase = TapPhase.None;
            m_CurrentTapCount = 0;
            m_CurrentTapStartTime = 0.0;
            m_LastTapReleaseTime = 0.0;
        }

        private enum TapPhase
        {
            None = 0,
            WaitingForNextRelease = 1,
            WaitingForNextPress = 2,
        }
    }
}
