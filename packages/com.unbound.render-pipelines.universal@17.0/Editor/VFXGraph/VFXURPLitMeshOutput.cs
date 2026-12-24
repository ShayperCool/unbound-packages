#if HAS_VFX_GRAPH
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor.VFX;
using UnityEngine;

namespace UnityEditor.VFX.URP
{
    [VFXInfo(category = "Output")]
    internal class VFXURPLitMeshOutput : VFXAbstractParticleURPLitOutput, IVFXMultiMeshOutput
    {
        [VFXSetting(VFXSettingAttribute.VisibleFlags.InInspector), Range(1, 4), SerializeField]
        protected uint MeshCount = 1;

        [VFXSetting(VFXSettingAttribute.VisibleFlags.InInspector), SerializeField]
        protected bool lod = false;

        public uint meshCount => MeshCount;
        public bool lodEnabled => lod;

        public override string name => "Output Particle|URP Lit|Mesh";
        public override string codeGeneratorTemplate => RenderPipeTemplate("VFXParticleLitMesh");
        public override VFXTaskType taskType => VFXTaskType.ParticleMeshOutput;
        public override bool supportsUV => true;

        public class MeshInputProperties
        {
            public Mesh mesh = null;
        }

        protected override IEnumerable<VFXPropertyWithValue> inputProperties
        {
            get
            {
                var properties = base.inputProperties;
                properties = properties.Concat(PropertiesFromType(nameof(MeshInputProperties)));
                return properties;
            }
        }
    }
}
#endif
