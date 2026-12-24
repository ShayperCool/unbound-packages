using UnityEngine.Serialization;

namespace UnityEngine.VFX.Utility
{
    [VFXBinder("Collider/Plane")]
    internal class VFXPlaneBinder : VFXSpaceableBinder
    {
        [VFXPropertyBinding("UnityEditor.VFX.Plane"), SerializeField, FormerlySerializedAs("m_Parameter")]
        protected ExposedProperty m_Property = "Plane";

        public Transform Target = null;

        private ExposedProperty m_Position;
        private ExposedProperty m_Normal;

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

        private void OnValidate() => UpdateSubProperties();

        private void UpdateSubProperties()
        {
            if (m_Property == null)
                return;
            m_Position = m_Property + "_position";
            m_Normal = m_Property + "_normal";
        }

        public override bool IsValid(VisualEffect component)
        {
            if (m_Position == null)
                UpdateSubProperties();
            return Target != null && m_Position != null
                && component.HasVector3((int)m_Position)
                && component.HasVector3((int)m_Normal);
        }

        public override void UpdateBinding(VisualEffect component)
        {
            if (Space == BinderSpace.World)
            {
                component.SetVector3((int)m_Position, Target.position);
                component.SetVector3((int)m_Normal, Target.up);
            }
            else
            {
                component.SetVector3((int)m_Position, Target.localPosition);
                component.SetVector3((int)m_Normal, Target.localRotation * Vector3.up);
            }
        }
    }
}
