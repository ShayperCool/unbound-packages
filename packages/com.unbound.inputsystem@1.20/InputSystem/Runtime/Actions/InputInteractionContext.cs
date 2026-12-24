// Clean-room Unbound Input System implementation (zero-alloc interaction context).
using System;

namespace UnityEngine.InputSystem
{
    public unsafe partial struct InputInteractionContext
    {
        internal InputAction m_Action;
        internal InputControl m_Control;
        internal IInputInteraction m_Interaction;
        internal InputActionPhase m_Phase;
        internal double m_Time;
        internal double m_StartTime;
        internal float m_Magnitude;
        internal bool m_TimerHasExpired;

        // Outputs read back by InputAction after Process()
        internal int m_TransitionCommand; // 0=none, 1=Waiting, 2=Started, 3=Performed, 4=PerformedAndStayPerformed, 5=PerformedAndStayStarted, 6=Canceled
        internal float m_TimeoutSeconds;
        internal bool m_HasNewTimeout;
        internal float m_TotalTimeoutCompletionTime;

        public InputAction action => m_Action;
        public InputControl control => m_Control;
        public InputActionPhase phase => m_Phase;
        public double time => m_Time;
        public double startTime => m_StartTime;
        public bool timerHasExpired => m_TimerHasExpired;
        public bool isWaiting => m_Phase == InputActionPhase.Waiting;
        public bool isStarted => m_Phase == InputActionPhase.Started;

        public float ComputeMagnitude() => m_Magnitude;

        public bool ControlIsActuated(float threshold = 0.0f)
        {
            float t = threshold > 0f ? threshold : InputSystem.settings.defaultButtonPressPoint;
            return m_Magnitude >= t;
        }

        public void Waiting() => m_TransitionCommand = 1;
        public void Started() => m_TransitionCommand = 2;
        public void Performed() => m_TransitionCommand = 3;
        public void PerformedAndStayPerformed() => m_TransitionCommand = 4;
        public void PerformedAndStayStarted() => m_TransitionCommand = 5;
        public void Canceled() => m_TransitionCommand = 6;

        public void SetTimeout(float seconds)
        {
            m_TimeoutSeconds = seconds;
            m_HasNewTimeout = true;
        }

        public void SetTotalTimeoutCompletionTime(float seconds)
        {
            m_TotalTimeoutCompletionTime = seconds;
        }

        public TValue ReadValue<TValue>() where TValue : struct
        {
            return m_Action != null ? m_Action.ReadValue<TValue>() : default;
        }
    }
}
