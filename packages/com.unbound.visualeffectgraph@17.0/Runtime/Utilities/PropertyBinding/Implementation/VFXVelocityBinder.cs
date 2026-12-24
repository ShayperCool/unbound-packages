namespace UnityEngine.VFX.Utility
{
    [VFXBinder("Transform/Velocity")]
    internal class VFXVelocityBinder : VFXBinderBase
    {
        [VFXPropertyBinding("UnityEngine.Vector3"), SerializeField]
        protected ExposedProperty m_Property = "Velocity";

        public Transform Target = null;

        private Vector3 m_PreviousPosition;
        private float m_PreviousTime;
        private bool m_HasPrevious;

        public string Property
        {
            get => (string)m_Property;
            set => m_Property = value;
        }

        protected override void OnEnable()
        {
            base.OnEnable();
            m_HasPrevious = false;
        }

        public override bool IsValid(VisualEffect component)
        {
            return Target != null && m_Property != null && component.HasVector3((int)m_Property);
        }

        public override void UpdateBinding(VisualEffect component)
        {
            Vector3 velocity = Vector3.zero;
            float now = Time.time;
            Vector3 current = Target.position;
            if (m_HasPrevious)
            {
                float dt = now - m_PreviousTime;
                if (dt > Mathf.Epsilon)
                    velocity = (current - m_PreviousPosition) / dt;
            }
            component.SetVector3((int)m_Property, velocity);
            m_PreviousPosition = current;
            m_PreviousTime = now;
            m_HasPrevious = true;
        }

        public override string ToString()
        {
            return $"Velocity : '{m_Property}' -> {(Target == null ? "(null)" : Target.name)}";
        }
    }
}
