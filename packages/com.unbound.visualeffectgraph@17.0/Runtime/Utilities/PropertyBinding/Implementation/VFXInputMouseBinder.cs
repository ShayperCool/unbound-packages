using UnityEngine.Serialization;

namespace UnityEngine.VFX.Utility
{
    [VFXBinder("Input/Mouse")]
    internal class VFXInputMouseBinder : VFXBinderBase
    {
        [VFXPropertyBinding("System.Boolean"), SerializeField, FormerlySerializedAs("m_MouseLeftClickParameter")]
        protected ExposedProperty m_MouseLeftClickProperty = "LeftClick";

        [VFXPropertyBinding("System.Boolean"), SerializeField, FormerlySerializedAs("m_MouseRightClickParameter")]
        protected ExposedProperty m_MouseRightClickProperty = "RightClick";

        [VFXPropertyBinding("UnityEditor.VFX.Position", "UnityEngine.Vector3"), SerializeField, FormerlySerializedAs("m_PositionParameter")]
        protected ExposedProperty m_PositionProperty = "Position";

        [VFXPropertyBinding("UnityEngine.Vector3"), SerializeField, FormerlySerializedAs("m_VelocityParameter")]
        protected ExposedProperty m_VelocityProperty = "Velocity";

        public Camera Target = null;
        public float Distance = 10.0f;
        public bool SetVelocity = false;
        public bool CheckLeftClick = true;
        public bool CheckRightClick = false;

        private Vector3 m_PreviousPosition;

        public override bool IsValid(VisualEffect component)
        {
            return m_PositionProperty != null
                && component.HasVector3((int)m_PositionProperty)
                && (!CheckLeftClick || (m_MouseLeftClickProperty != null && component.HasBool((int)m_MouseLeftClickProperty)))
                && (!CheckRightClick || (m_MouseRightClickProperty != null && component.HasBool((int)m_MouseRightClickProperty)))
                && (!SetVelocity || (m_VelocityProperty != null && component.HasVector3((int)m_VelocityProperty)));
        }

        public override void UpdateBinding(VisualEffect component)
        {
            Vector3 screenPos = Vector3.zero;
            bool leftDown = false;
            bool rightDown = false;

#if ENABLE_INPUT_SYSTEM && VFX_HAS_INPUT_SYSTEM_PACKAGE
            var mouse = UnityEngine.InputSystem.Mouse.current;
            if (mouse != null)
            {
                Vector2 p = mouse.position.ReadValue();
                screenPos = new Vector3(p.x, p.y, Distance);
                leftDown = mouse.leftButton.isPressed;
                rightDown = mouse.rightButton.isPressed;
            }
#elif ENABLE_LEGACY_INPUT_MANAGER
            screenPos = Input.mousePosition;
            screenPos.z = Distance;
            leftDown = Input.GetMouseButton(0);
            rightDown = Input.GetMouseButton(1);
#endif
            Vector3 pos = Target != null ? Target.ScreenToWorldPoint(screenPos) : screenPos;
            component.SetVector3((int)m_PositionProperty, pos);
            if (CheckLeftClick) component.SetBool((int)m_MouseLeftClickProperty, leftDown);
            if (CheckRightClick) component.SetBool((int)m_MouseRightClickProperty, rightDown);
            if (SetVelocity)
            {
                Vector3 vel = Time.deltaTime > Mathf.Epsilon ? (pos - m_PreviousPosition) / Time.deltaTime : Vector3.zero;
                component.SetVector3((int)m_VelocityProperty, vel);
            }
            m_PreviousPosition = pos;
        }
    }
}
