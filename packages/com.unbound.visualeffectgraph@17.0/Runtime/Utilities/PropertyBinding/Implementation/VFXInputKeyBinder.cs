using UnityEngine.Serialization;

namespace UnityEngine.VFX.Utility
{
    [VFXBinder("Input/Key")]
    internal class VFXInputKeyBinder : VFXBinderBase
    {
        [VFXPropertyBinding("System.Boolean"), SerializeField, FormerlySerializedAs("m_KeyParameter")]
        protected ExposedProperty m_KeyProperty = "KeyDown";

        [VFXPropertyBinding("System.Single"), SerializeField, FormerlySerializedAs("m_KeySmoothParameter")]
        protected ExposedProperty m_KeySmoothProperty = "KeySmooth";

        public KeyCode Key = KeyCode.Space;
        public float SmoothSpeed = 2.0f;
        public bool UseKeySmooth = true;

        private float m_CachedSmoothValue;

        public override bool IsValid(VisualEffect component)
        {
            return m_KeyProperty != null
                && component.HasBool((int)m_KeyProperty)
                && (!UseKeySmooth || (m_KeySmoothProperty != null && component.HasFloat((int)m_KeySmoothProperty)));
        }

        public override void UpdateBinding(VisualEffect component)
        {
#if ENABLE_LEGACY_INPUT_MANAGER
            bool pressed = Input.GetKey(Key);
            component.SetBool((int)m_KeyProperty, pressed);
            if (UseKeySmooth)
            {
                m_CachedSmoothValue += SmoothSpeed * Time.deltaTime * (pressed ? 1.0f : -1.0f);
                m_CachedSmoothValue = Mathf.Clamp01(m_CachedSmoothValue);
                component.SetFloat((int)m_KeySmoothProperty, m_CachedSmoothValue);
            }
#endif
        }
    }
}
