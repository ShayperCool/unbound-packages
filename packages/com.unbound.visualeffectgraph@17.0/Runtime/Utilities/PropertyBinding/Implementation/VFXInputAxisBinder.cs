using UnityEngine.Serialization;

namespace UnityEngine.VFX.Utility
{
    [VFXBinder("Input/Axis")]
    internal class VFXInputAxisBinder : VFXBinderBase
    {
        [VFXPropertyBinding("System.Single"), SerializeField, FormerlySerializedAs("m_AxisParameter")]
        protected ExposedProperty m_AxisProperty = "Axis";

        public string AxisName = "Horizontal";
        public float AccumulateSpeed = 1.0f;
        public bool Accumulate = true;

        public override bool IsValid(VisualEffect component)
        {
            return m_AxisProperty != null && component.HasFloat((int)m_AxisProperty);
        }

        public override void UpdateBinding(VisualEffect component)
        {
#if ENABLE_LEGACY_INPUT_MANAGER
            float axis = Input.GetAxisRaw(AxisName);
            if (Accumulate)
            {
                float current = component.GetFloat((int)m_AxisProperty);
                component.SetFloat((int)m_AxisProperty, current + AccumulateSpeed * axis * Time.deltaTime);
            }
            else
            {
                component.SetFloat((int)m_AxisProperty, axis);
            }
#endif
        }
    }
}
