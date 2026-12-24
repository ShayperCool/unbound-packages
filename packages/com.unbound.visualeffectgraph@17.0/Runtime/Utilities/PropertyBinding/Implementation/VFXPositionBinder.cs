namespace UnityEngine.VFX.Utility
{
    [VFXBinder("Transform/Position")]
    internal class VFXPositionBinder : VFXSpaceableBinder
    {
        [VFXPropertyBinding("UnityEditor.VFX.Position", "UnityEngine.Vector3"), SerializeField]
        protected ExposedProperty m_Property = "Position";

        public Transform Target = null;

        public string Property
        {
            get => (string)m_Property;
            set => m_Property = value;
        }

        public override bool IsValid(VisualEffect component)
        {
            return Target != null && m_Property != null && component.HasVector3((int)m_Property);
        }

        public override void UpdateBinding(VisualEffect component)
        {
            Vector3 pos = Space == BinderSpace.World ? Target.position : Target.localPosition;
            component.SetVector3((int)m_Property, pos);
        }

        public override string ToString()
        {
            return $"Position : '{m_Property}' -> {(Target == null ? "(null)" : Target.name)}";
        }
    }
}
