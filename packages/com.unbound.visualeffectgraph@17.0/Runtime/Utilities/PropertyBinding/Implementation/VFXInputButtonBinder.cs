using UnityEngine.Serialization;

namespace UnityEngine.VFX.Utility
{
    [VFXBinder("Input/Button")]
    internal class VFXInputButtonBinder : VFXBinderBase
    {
        [VFXPropertyBinding("System.Boolean"), SerializeField, FormerlySerializedAs("m_ButtonParameter")]
        protected ExposedProperty m_ButtonProperty = "ButtonDown";

        [VFXPropertyBinding("System.Single"), SerializeField, FormerlySerializedAs("m_ButtonSmoothParameter")]
        protected ExposedProperty m_ButtonSmoothProperty = "ButtonSmooth";

        public string ButtonName = "Action";
        public float SmoothSpeed = 2.0f;
        public bool UseButtonSmooth = true;

        private float m_CachedSmoothValue;

        public override bool IsValid(VisualEffect component)
        {
            return m_ButtonProperty != null
                && component.HasBool((int)m_ButtonProperty)
                && (!UseButtonSmooth || (m_ButtonSmoothProperty != null && component.HasFloat((int)m_ButtonSmoothProperty)));
        }

        public override void UpdateBinding(VisualEffect component)
        {
#if ENABLE_LEGACY_INPUT_MANAGER
            bool pressed = Input.GetButton(ButtonName);
            component.SetBool((int)m_ButtonProperty, pressed);
            if (UseButtonSmooth)
            {
                m_CachedSmoothValue += SmoothSpeed * Time.deltaTime * (pressed ? 1.0f : -1.0f);
                m_CachedSmoothValue = Mathf.Clamp01(m_CachedSmoothValue);
                component.SetFloat((int)m_ButtonSmoothProperty, m_CachedSmoothValue);
            }
#endif
        }
    }
}
