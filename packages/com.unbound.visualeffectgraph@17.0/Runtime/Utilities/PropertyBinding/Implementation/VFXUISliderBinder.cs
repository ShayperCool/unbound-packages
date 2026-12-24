#if VFX_HAS_UI
using UnityEngine.Serialization;
using UnityEngine.UI;

namespace UnityEngine.VFX.Utility
{
    [VFXBinder("UI/Slider")]
    internal class VFXUISliderBinder : VFXBinderBase
    {
        [VFXPropertyBinding("System.Single"), SerializeField, FormerlySerializedAs("m_Parameter")]
        protected ExposedProperty m_Property = "Slider";

        public Slider Target = null;

        public override bool IsValid(VisualEffect component)
        {
            return Target != null && m_Property != null && component.HasFloat((int)m_Property);
        }

        public override void UpdateBinding(VisualEffect component)
        {
            component.SetFloat((int)m_Property, Target.value);
        }
    }
}
#endif
