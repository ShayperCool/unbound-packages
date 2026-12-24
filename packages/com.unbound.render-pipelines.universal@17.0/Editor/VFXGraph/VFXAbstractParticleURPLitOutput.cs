#if HAS_VFX_GRAPH
using System;
using System.Collections.Generic;
using UnityEditor.VFX;
using UnityEngine;
using UnityEngine.Serialization;

namespace UnityEditor.VFX.URP
{
    internal abstract class VFXAbstractParticleURPLitOutput : VFXShaderGraphParticleOutput
    {
        public enum MaterialType
        {
            Standard = 0,
            SixWaySmokeLit = 1,
        }

        public enum WorkflowMode
        {
            Metallic = 0,
            Specular = 1,
        }

        [Flags]
        public enum ColorMode
        {
            None = 0,
            BaseColor = 1 << 0,
            Emissive = 1 << 1,
            BaseColorAndEmissive = BaseColor | Emissive,
        }

        [Flags]
        public enum BaseColorMapMode
        {
            None = 0,
            Color = 1 << 0,
            Alpha = 1 << 1,
            ColorAndAlpha = Color | Alpha,
        }

        public enum SmoothnessSource
        {
            None = 0,
            MetallicAlpha = 1,
            SpecularAlpha = 2,
            AlbedoAlpha = 3,
        }

        public enum EmissiveMode
        {
            None = 0,
            SingleChannel = 1,
            Map = 2,
        }

        public enum LightmapRemapMode
        {
            None = 0,
            ParametricContrast = 1,
            CustomCurve = 2,
        }

        [VFXSetting(VFXSettingAttribute.VisibleFlags.InInspector), SerializeField]
        protected MaterialType materialType = MaterialType.Standard;

        [VFXSetting(VFXSettingAttribute.VisibleFlags.InInspector), SerializeField, FormerlySerializedAs("materialType")]
        protected WorkflowMode workflowMode = WorkflowMode.Metallic;

        [VFXSetting(VFXSettingAttribute.VisibleFlags.InInspector), SerializeField]
        protected SmoothnessSource smoothnessSource = SmoothnessSource.None;

        [VFXSetting(VFXSettingAttribute.VisibleFlags.InInspector), SerializeField]
        protected BaseColorMapMode useBaseColorMap = BaseColorMapMode.ColorAndAlpha;

        [VFXSetting(VFXSettingAttribute.VisibleFlags.InInspector), SerializeField]
        protected bool useOcclusionMap = false;

        [VFXSetting(VFXSettingAttribute.VisibleFlags.InInspector), SerializeField]
        protected bool useMetallicMap = false;

        [VFXSetting(VFXSettingAttribute.VisibleFlags.InInspector), SerializeField]
        protected bool useSpecularMap = false;

        [VFXSetting(VFXSettingAttribute.VisibleFlags.InInspector), SerializeField]
        protected bool useNormalMap = false;

        [VFXSetting(VFXSettingAttribute.VisibleFlags.InInspector), SerializeField]
        protected bool useEmissiveMap = false;

        [VFXSetting(VFXSettingAttribute.VisibleFlags.InInspector), SerializeField]
        protected ColorMode colorMode = ColorMode.BaseColor;

        [VFXSetting(VFXSettingAttribute.VisibleFlags.InInspector), SerializeField]
        protected LightmapRemapMode lightmapRemapMode = LightmapRemapMode.None;

        [VFXSetting(VFXSettingAttribute.VisibleFlags.InInspector), SerializeField]
        protected bool lightmapRemapRanges = false;

        [VFXSetting(VFXSettingAttribute.VisibleFlags.InInspector), SerializeField]
        protected bool useAlphaRemap = false;

        [VFXSetting(VFXSettingAttribute.VisibleFlags.InInspector), SerializeField]
        protected bool useEmissive = false;

        [VFXSetting(VFXSettingAttribute.VisibleFlags.InInspector), SerializeField]
        protected EmissiveMode emissiveMode = EmissiveMode.None;

        [VFXSetting(VFXSettingAttribute.VisibleFlags.InInspector), SerializeField]
        protected bool useEmissiveChannelScale = false;

        [VFXSetting(VFXSettingAttribute.VisibleFlags.InInspector), SerializeField]
        protected bool useColorAbsorption = true;

        [VFXSetting(VFXSettingAttribute.VisibleFlags.InInspector), SerializeField]
        protected bool doubleSided = false;

        [VFXSetting(VFXSettingAttribute.VisibleFlags.InInspector), SerializeField]
        protected bool receiveShadows = true;

        protected VFXAbstractParticleURPLitOutput(bool strip = false) : base(strip) { }

        public override bool isLitShader => true;

        protected override bool bypassExposure => false;

        public override IEnumerable<string> additionalDefines
        {
            get
            {
                foreach (var d in base.additionalDefines)
                    yield return d;

                yield return "VFX_LIT";
                if (workflowMode == WorkflowMode.Specular)
                    yield return "VFX_MATERIAL_TYPE_SPECULAR";
                else
                    yield return "VFX_MATERIAL_TYPE_METALLIC";

                if (materialType == MaterialType.SixWaySmokeLit)
                    yield return "VFX_MATERIAL_TYPE_SIX_WAY_SMOKE";

                if ((useBaseColorMap & BaseColorMapMode.Color) != 0)
                    yield return "USE_BASE_COLOR_MAP_COLOR";
                if ((useBaseColorMap & BaseColorMapMode.Alpha) != 0)
                    yield return "USE_BASE_COLOR_MAP_ALPHA";
                if (useNormalMap)
                    yield return "USE_NORMAL_MAP";
                if (useEmissiveMap)
                    yield return "USE_EMISSIVE_MAP";
                if (useOcclusionMap)
                    yield return "USE_OCCLUSION_MAP";
                if (doubleSided)
                    yield return "USE_DOUBLE_SIDED";
                if (receiveShadows)
                    yield return "VFX_RECEIVE_SHADOWS";
                if (useColorAbsorption && materialType == MaterialType.SixWaySmokeLit)
                    yield return "VFX_SIX_WAY_COLOR_ABSORPTION";
            }
        }
    }
}
#endif
