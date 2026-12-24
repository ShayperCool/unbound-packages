#if HAS_VFX_GRAPH
using System;
using System.Collections.Generic;
using UnityEditor.VFX;
using UnityEngine;

namespace UnityEditor.VFX.URP
{
    [VFXInfo(category = "Output")]
    internal class VFXDecalURPOutput : VFXAbstractParticleURPLitOutput
    {
        [VFXSetting(VFXSettingAttribute.VisibleFlags.InInspector), SerializeField]
        protected bool affectBaseColor = true;

        [VFXSetting(VFXSettingAttribute.VisibleFlags.InInspector), SerializeField]
        protected bool affectNormal = true;

        [VFXSetting(VFXSettingAttribute.VisibleFlags.InInspector), SerializeField]
        protected bool affectMetal = false;

        [VFXSetting(VFXSettingAttribute.VisibleFlags.InInspector), SerializeField]
        protected bool affectAO = false;

        [VFXSetting(VFXSettingAttribute.VisibleFlags.InInspector), SerializeField]
        protected bool affectSmoothness = false;

        [VFXSetting(VFXSettingAttribute.VisibleFlags.InInspector), SerializeField]
        protected bool affectEmission = false;

        [VFXSetting(VFXSettingAttribute.VisibleFlags.InInspector), SerializeField]
        protected bool useAngleFade = false;

        [VFXSetting(VFXSettingAttribute.VisibleFlags.InInspector), SerializeField]
        protected uint decalLayerMask = 1;

        public override string name => "Output Particle|URP Lit|Decal";
        public override string codeGeneratorTemplate => RenderPipeTemplate("VFXParticleURPDecal");
        public override VFXTaskType taskType => VFXTaskType.ParticleHexahedronOutput;
        public override bool supportsUV => true;

        public override void OnEnable()
        {
            blendMode = BlendMode.Opaque;
            workflowMode = WorkflowMode.Metallic;
            base.OnEnable();
        }
    }
}
#endif
