using UnityEngine.Serialization;

namespace UnityEngine.VFX.Utility
{
    [VFXBinder("Utility/Light")]
    internal class VFXLightBinder : VFXBinderBase
    {
        [VFXPropertyBinding("UnityEngine.Color"), SerializeField, FormerlySerializedAs("m_ColorParameter")]
        protected ExposedProperty m_ColorProperty = "Color";

        [VFXPropertyBinding("System.Single"), SerializeField, FormerlySerializedAs("m_BrightnessParameter")]
        protected ExposedProperty m_BrightnessProperty = "Brightness";

        [VFXPropertyBinding("System.Single"), SerializeField, FormerlySerializedAs("m_RadiusParameter")]
        protected ExposedProperty m_RadiusProperty = "Radius";

        public Light Target = null;
        public bool BindColor = true;
        public bool BindBrightness = false;
        public bool BindRadius = false;

        public override bool IsValid(VisualEffect component)
        {
            return Target != null
                && (!BindColor || (m_ColorProperty != null && component.HasVector4((int)m_ColorProperty)))
                && (!BindBrightness || (m_BrightnessProperty != null && component.HasFloat((int)m_BrightnessProperty)))
                && (!BindRadius || (m_RadiusProperty != null && component.HasFloat((int)m_RadiusProperty)));
        }

        public override void UpdateBinding(VisualEffect component)
        {
            if (BindColor)
                component.SetVector4((int)m_ColorProperty, Target.color);
            if (BindBrightness)
                component.SetFloat((int)m_BrightnessProperty, Target.intensity);
            if (BindRadius)
                component.SetFloat((int)m_RadiusProperty, Target.range);
        }
    }
}
