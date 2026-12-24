#if HAS_VFX_GRAPH
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor.VFX;
using UnityEngine;

namespace UnityEditor.VFX.URP
{
    [VFXInfo(category = "Output")]
    internal class VFXURPLitPlanarPrimitiveOutput : VFXAbstractParticleURPLitOutput
    {
        [VFXSetting(VFXSettingAttribute.VisibleFlags.InInspector), SerializeField]
        protected VFXPrimitiveType primitiveType = VFXPrimitiveType.Quad;

        [VFXSetting(VFXSettingAttribute.VisibleFlags.InInspector), SerializeField]
        protected bool useNormalBending = false;

        public override string name => "Output Particle|URP Lit|" + primitiveType.ToString();
        public override string codeGeneratorTemplate => RenderPipeTemplate("VFXParticleLitPlanarPrimitive");
        public override VFXTaskType taskType => VFXPlanarPrimitiveHelper.GetTaskType(primitiveType);
        public override bool supportsUV => true;

        public class OctagonInputProperties
        {
            [Range(0.0f, 1.0f)]
            public float cropFactor = 0.0f;
        }

        public class NormalBendingProperties
        {
            [Range(0.0f, 1.0f)]
            public float normalBendingFactor = 0.1f;
        }

        protected override IEnumerable<VFXPropertyWithValue> inputProperties
        {
            get
            {
                var properties = base.inputProperties;
                if (primitiveType == VFXPrimitiveType.Octagon)
                    properties = properties.Concat(PropertiesFromType(nameof(OctagonInputProperties)));
                if (useNormalBending)
                    properties = properties.Concat(PropertiesFromType(nameof(NormalBendingProperties)));
                return properties;
            }
        }

        public override IEnumerable<string> additionalDefines
        {
            get
            {
                foreach (var d in base.additionalDefines)
                    yield return d;

                yield return VFXPlanarPrimitiveHelper.GetShaderDefine(primitiveType);
                if (useNormalBending)
                    yield return "USE_NORMAL_BENDING";
            }
        }
    }
}
#endif
