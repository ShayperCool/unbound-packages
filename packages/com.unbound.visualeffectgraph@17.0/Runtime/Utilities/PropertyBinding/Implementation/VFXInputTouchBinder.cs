using UnityEngine.Serialization;

namespace UnityEngine.VFX.Utility
{
    [VFXBinder("Input/Touch")]
    internal class VFXInputTouchBinder : VFXBinderBase
    {
        [VFXPropertyBinding("System.Boolean"), SerializeField, FormerlySerializedAs("m_TouchEnabledParameter")]
        protected ExposedProperty m_TouchEnabledProperty = "TouchEnabled";

        [VFXPropertyBinding("UnityEditor.VFX.Position", "UnityEngine.Vector3"), SerializeField]
        protected ExposedProperty m_Parameter = "Position";

        [VFXPropertyBinding("UnityEngine.Vector3"), SerializeField]
        protected ExposedProperty m_VelocityParameter = "Velocity";

        public int TouchIndex = 0;
        public Camera Target = null;
        public float Distance = 10.0f;
        public bool SetVelocity = false;

        private Vector3 m_PreviousPosition;
        private bool m_PreviousTouch;

        public override bool IsValid(VisualEffect component)
        {
            return m_TouchEnabledProperty != null && m_Parameter != null
                && component.HasBool((int)m_TouchEnabledProperty)
                && component.HasVector3((int)m_Parameter)
                && (!SetVelocity || (m_VelocityParameter != null && component.HasVector3((int)m_VelocityParameter)));
        }

        public override void UpdateBinding(VisualEffect component)
        {
            bool active = false;
            Vector3 screenPos = Vector3.zero;
#if ENABLE_INPUT_SYSTEM && VFX_HAS_INPUT_SYSTEM_PACKAGE
            var ts = UnityEngine.InputSystem.Touchscreen.current;
            if (ts != null && TouchIndex >= 0 && TouchIndex < ts.touches.Count)
            {
                var touch = ts.touches[TouchIndex];
                active = touch.press.isPressed;
                if (active)
                {
                    Vector2 p = touch.position.ReadValue();
                    screenPos = new Vector3(p.x, p.y, Distance);
                }
            }
#elif ENABLE_LEGACY_INPUT_MANAGER
            if (Input.touchCount > TouchIndex && TouchIndex >= 0)
            {
                var touch = Input.GetTouch(TouchIndex);
                active = true;
                screenPos = new Vector3(touch.position.x, touch.position.y, Distance);
            }
#endif
            component.SetBool((int)m_TouchEnabledProperty, active);
            if (active)
            {
                Vector3 pos = Target != null ? Target.ScreenToWorldPoint(screenPos) : screenPos;
                component.SetVector3((int)m_Parameter, pos);
                if (SetVelocity)
                {
                    Vector3 vel = (m_PreviousTouch && Time.deltaTime > Mathf.Epsilon) ? (pos - m_PreviousPosition) / Time.deltaTime : Vector3.zero;
                    component.SetVector3((int)m_VelocityParameter, vel);
                }
                m_PreviousPosition = pos;
            }
            m_PreviousTouch = active;
        }
    }
}
