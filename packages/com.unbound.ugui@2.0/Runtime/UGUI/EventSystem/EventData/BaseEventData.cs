// Clean-room Unbound UGUI BaseEventData (MIT License)
using UnityEngine;

namespace UnityEngine.EventSystems
{
    public partial class BaseEventData : AbstractEventData
    {
        private readonly EventSystem m_EventSystem;

        public BaseEventData(EventSystem eventSystem)
        {
            m_EventSystem = eventSystem;
        }

        public BaseInputModule currentInputModule => m_EventSystem != null ? m_EventSystem.currentInputModule : null;

        public GameObject selectedObject
        {
            get => m_EventSystem != null ? m_EventSystem.currentSelectedGameObject : null;
            set
            {
                if (m_EventSystem != null)
                    m_EventSystem.SetSelectedGameObject(value, this);
            }
        }
    }
}
