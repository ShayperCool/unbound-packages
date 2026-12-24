// Clean-room Unbound Input System implementation.
#pragma warning disable CS0108, CS0114, CS0169, CS0414, CS0618, CS0649, CS0660, CS0661, CS1591
#if UNITY_INPUT_SYSTEM_ENABLE_UI
using UnityEngine.EventSystems;

namespace UnityEngine.InputSystem.UI
{
    public unsafe partial class MultiplayerEventSystem : EventSystem
    {
        [SerializeField] internal GameObject m_PlayerRoot;

        public GameObject playerRoot
        {
            get => m_PlayerRoot;
            set => m_PlayerRoot = value;
        }

        public MultiplayerEventSystem() { }

        protected override void OnEnable()
        {
            base.OnEnable();
        }

        protected override void OnDisable()
        {
            base.OnDisable();
        }

        protected override void Update()
        {
            var prev = EventSystem.current;
            EventSystem.current = this;
            try
            {
                base.Update();
            }
            finally
            {
                EventSystem.current = prev;
            }
        }
    }
}
#endif
