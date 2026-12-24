#if VFX_HAS_UI
using UnityEngine.Serialization;
using UnityEngine.UI;

namespace UnityEngine.VFX.Utility
{
    [VFXBinder("UI/Dropdown")]
    internal class VFXUIDropdownBinder : VFXBinderBase
    {
        [VFXPropertyBinding("System.Int32"), SerializeField, FormerlySerializedAs("m_Parameter")]
        protected ExposedProperty m_Property = "Dropdown";

        public Dropdown Target = null;

        public override bool IsValid(VisualEffect component)
        {
            return Target != null && m_Property != null && component.HasInt((int)m_Property);
        }

        public override void UpdateBinding(VisualEffect component)
        {
            component.SetInt((int)m_Property, Target.value);
        }
    }
}
#endif
