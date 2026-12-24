#if HAS_VFX_GRAPH
using System;
using System.Collections.Generic;
using UnityEditor.VFX;
using UnityEngine;

namespace UnityEditor.VFX.URP
{
    [VFXInfo(category = "Output", experimental = false)]
    internal class VFXURPLitQuadStripOutput : VFXAbstractParticleURPLitOutput
    {
        public enum StripUVMapping
        {
            RepeatPerSegment = 0,
            StretchAlongStrip = 1,
            StretchFromClippedToClipped = 2,
        }

        [VFXSetting(VFXSettingAttribute.VisibleFlags.InInspector), SerializeField]
        protected bool useNormalBending = false;

        [VFXSetting(VFXSettingAttribute.VisibleFlags.InInspector), SerializeField]
        protected StripUVMapping stripUVMapping = StripUVMapping.RepeatPerSegment;

        [VFXSetting(VFXSettingAttribute.VisibleFlags.InInspector), SerializeField]
        protected bool swapUV = false;

        public VFXURPLitQuadStripOutput() : base(strip: true) { }

        public override string name => "Output ParticleStrip|URP Lit|Quad";
        public override string codeGeneratorTemplate => RenderPipeTemplate("VFXParticleLitPlanarPrimitive");
        public override VFXTaskType taskType => VFXTaskType.ParticleQuadOutput;
        public override bool supportsUV => true;

        public override IEnumerable<string> additionalDefines
        {
            get
            {
                foreach (var d in base.additionalDefines)
                    yield return d;

                yield return "HAS_STRIPS";
                if (useNormalBending)
                    yield return "USE_NORMAL_BENDING";
                if (swapUV)
                    yield return "VFX_STRIPS_SWAP_UV";
            }
        }
    }
}
#endif
