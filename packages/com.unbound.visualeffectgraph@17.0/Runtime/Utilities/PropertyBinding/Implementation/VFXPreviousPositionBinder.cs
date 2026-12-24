namespace UnityEngine.VFX.Utility
{
    [VFXBinder("Transform/Position (Previous)")]
    internal class VFXPreviousPositionBinder : VFXSpaceableBinder
    {
        [VFXPropertyBinding("UnityEditor.VFX.Position", "UnityEngine.Vector3"), SerializeField]
        protected ExposedProperty m_Property = "OldPosition";

        public Transform Target = null;

        private Vector3 m_OldPosition;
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
            Vector3 current = Space == BinderSpace.World ? Target.position : Target.localPosition;
            if (!m_HasPrevious)
            {
                m_OldPosition = current;
                m_HasPrevious = true;
            }
            component.SetVector3((int)m_Property, m_OldPosition);
            m_OldPosition = current;
        }

        public override string ToString()
        {
            return $"Previous Position : '{m_Property}' -> {(Target == null ? "(null)" : Target.name)}";
        }
    }
}
