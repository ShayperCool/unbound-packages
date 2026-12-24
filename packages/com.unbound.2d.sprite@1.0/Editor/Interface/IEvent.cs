#if UNITY_EDITOR
using UnityEngine;

namespace UnityEditor.U2D.Sprites
{
    internal interface IEvent
    {
        EventType type { get; }
        string commandName { get; }
        bool control { get; }
        bool alt { get; }
        bool shift { get; }
        KeyCode keyCode { get; }
        int button { get; }
        EventModifiers modifiers { get; }
        Vector2 mousePosition { get; }
        EventType GetTypeForControl(int id);
        void Use();
    }

    internal interface IEventSystem
    {
        IEvent current { get; }
    }

    internal class EventWrapper : IEvent
    {
        private Event m_Event;

        internal void SetEvent(Event evt)
        {
            m_Event = evt;
        }

        public EventType type => m_Event != null ? m_Event.type : EventType.Ignore;
        public string commandName => m_Event != null ? m_Event.commandName : string.Empty;
        public bool control => m_Event != null && m_Event.control;
        public bool alt => m_Event != null && m_Event.alt;
        public bool shift => m_Event != null && m_Event.shift;
        public KeyCode keyCode => m_Event != null ? m_Event.keyCode : KeyCode.None;
        public int button => m_Event != null ? m_Event.button : 0;
        public EventModifiers modifiers => m_Event != null ? m_Event.modifiers : EventModifiers.None;
        public Vector2 mousePosition => m_Event != null ? m_Event.mousePosition : Vector2.zero;

        public EventType GetTypeForControl(int id)
        {
            return m_Event != null ? m_Event.GetTypeForControl(id) : EventType.Ignore;
        }

        public void Use()
        {
            m_Event?.Use();
        }
    }

    internal class EventSystem : IEventSystem
    {
        private readonly EventWrapper m_Wrapper = new EventWrapper();

        public IEvent current
        {
            get
            {
                m_Wrapper.SetEvent(Event.current);
                return m_Wrapper;
            }
        }
    }
}
#endif
