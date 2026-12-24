namespace UnityEngine.VFX.Utility
{
    [VFXBinder("Transform/Transform")]
    internal class VFXTransformBinder : VFXSpaceableBinder
    {
        [VFXPropertyBinding("UnityEditor.VFX.Transform"), SerializeField]
        protected ExposedProperty m_Property = "Transform";

        public Transform Target = null;

        private ExposedProperty m_Position;
        private ExposedProperty m_Angles;
        private ExposedProperty m_Scale;

        public string Property
        {
            get => (string)m_Property;
            set
            {
                m_Property = value;
                UpdateSubProperties();
            }
        }

        protected override void OnEnable()
        {
            base.OnEnable();
            UpdateSubProperties();
        }

        private void OnValidate()
        {
            UpdateSubProperties();
        }

        private void UpdateSubProperties()
        {
            if (m_Property == null)
                return;
            m_Position = m_Property + "_position";
            m_Angles = m_Property + "_angles";
            m_Scale = m_Property + "_scale";
        }

        public override bool IsValid(VisualEffect component)
        {
            if (m_Position == null)
                UpdateSubProperties();
            return Target != null
                && m_Position != null
                && component.HasVector3((int)m_Position)
                && component.HasVector3((int)m_Angles)
                && component.HasVector3((int)m_Scale);
        }

        public override void UpdateBinding(VisualEffect component)
        {
            if (Space == BinderSpace.World)
            {
                component.SetVector3((int)m_Position, Target.position);
                component.SetVector3((int)m_Angles, Target.eulerAngles);
                component.SetVector3((int)m_Scale, Target.lossyScale);
            }
            else
            {
                component.SetVector3((int)m_Position, Target.localPosition);
                component.SetVector3((int)m_Angles, Target.localEulerAngles);
                component.SetVector3((int)m_Scale, Target.localScale);
            }
        }

        public override string ToString()
        {
            return $"Transform : '{m_Property}' -> {(Target == null ? "(null)" : Target.name)}";
        }
    }
}
