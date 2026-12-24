#if VFX_HAS_UI
using UnityEngine.Serialization;
using UnityEngine.UI;

namespace UnityEngine.VFX.Utility
{
    [VFXBinder("UI/Toggle")]
    internal class VFXUIToggleBinder : VFXBinderBase
    {
        [VFXPropertyBinding("System.Boolean"), SerializeField, FormerlySerializedAs("m_Parameter")]
        protected ExposedProperty m_Property = "Toggle";

        public Toggle Target = null;

        public override bool IsValid(VisualEffect component)
        {
            return Target != null && m_Property != null && component.HasBool((int)m_Property);
        }

        public override void UpdateBinding(VisualEffect component)
        {
            component.SetBool((int)m_Property, Target.isOn);
        }
    }
}
#endif
