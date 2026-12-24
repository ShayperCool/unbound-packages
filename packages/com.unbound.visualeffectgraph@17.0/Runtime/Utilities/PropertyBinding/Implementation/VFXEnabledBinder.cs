using UnityEngine.Serialization;

namespace UnityEngine.VFX.Utility
{
    [VFXBinder("GameObject/Enabled")]
    internal class VFXEnabledBinder : VFXBinderBase
    {
        public enum Check
        {
            ActiveInHierarchy = 0,
            ActiveSelf = 1
        }

        public Check check = Check.ActiveInHierarchy;

        [VFXPropertyBinding("System.Boolean"), SerializeField, FormerlySerializedAs("m_Parameter")]
        protected ExposedProperty m_Property = "Enabled";

        public GameObject Target = null;

        public override bool IsValid(VisualEffect component)
        {
            return Target != null && m_Property != null && component.HasBool((int)m_Property);
        }

        public override void UpdateBinding(VisualEffect component)
        {
            bool active = check == Check.ActiveInHierarchy ? Target.activeInHierarchy : Target.activeSelf;
            component.SetBool((int)m_Property, active);
        }
    }
}
