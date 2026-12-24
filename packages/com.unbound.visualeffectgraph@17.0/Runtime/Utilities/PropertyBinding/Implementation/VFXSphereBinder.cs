#if VFX_HAS_PHYSICS
using UnityEngine.Serialization;

namespace UnityEngine.VFX.Utility
{
    [VFXBinder("Collider/Sphere")]
    internal class VFXSphereBinder : VFXSpaceableBinder
    {
        [VFXPropertyBinding("UnityEditor.VFX.TSphere", "UnityEditor.VFX.Sphere"), SerializeField, FormerlySerializedAs("m_Parameter")]
        protected ExposedProperty m_Property = "Sphere";

        public SphereCollider Target = null;

        private ExposedProperty m_Center;
        private ExposedProperty m_Radius;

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
            m_Center = m_Property + "_center";
            m_Radius = m_Property + "_radius";
        }

        public override bool IsValid(VisualEffect component)
        {
            if (m_Center == null)
                UpdateSubProperties();
            return Target != null && m_Center != null
                && component.HasVector3((int)m_Center)
                && component.HasFloat((int)m_Radius);
        }

        public override void UpdateBinding(VisualEffect component)
        {
            Vector3 center = Target.transform.TransformPoint(Target.center);
            Vector3 s = Target.transform.lossyScale;
            float maxScale = Mathf.Max(Mathf.Abs(s.x), Mathf.Max(Mathf.Abs(s.y), Mathf.Abs(s.z)));
            if (Space == BinderSpace.Local)
                center = component.transform.InverseTransformPoint(center);
            component.SetVector3((int)m_Center, center);
            component.SetFloat((int)m_Radius, Target.radius * maxScale);
        }
    }
}
#endif
