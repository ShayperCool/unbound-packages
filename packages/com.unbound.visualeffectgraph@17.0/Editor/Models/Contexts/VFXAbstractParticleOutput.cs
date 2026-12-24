namespace UnityEditor.VFX
{
    internal abstract partial class VFXAbstractParticleOutput : global::UnityEditor.VFX.VFXAbstractRenderedOutput
    {
        public enum ColorMappingMode { Default = 0, GradientMapped = 1 }
        public enum FlipbookLayout { Texture2D = 0, Texture2DArray = 1 }
        public enum RayTracedScaleMode { Default = 0, Custom = 1 }
        public enum SortActivationMode { Auto = 0, On = 1, Off = 2 }
        public enum StripTilingMode { Stretch = 0, RepeatPerSegment = 1, Custom = 2 }
        public enum UVMode { Default = 0, Flipbook = 1, FlipbookBlend = 2, ScaleAndBias = 3, FlipbookMotionBlend = 4 }
        [global::UnityEngine.SerializeField, global::UnityEngine.Serialization.FormerlySerializedAs("colorMappingMode")] protected global::UnityEditor.VFX.VFXAbstractParticleOutput.ColorMappingMode colorMapping;
        [global::UnityEngine.SerializeField, global::UnityEngine.Serialization.FormerlySerializedAs("flipbookMode")] protected global::UnityEditor.VFX.VFXAbstractParticleOutput.UVMode uvMode;
        [global::UnityEngine.SerializeField] protected global::UnityEditor.VFX.VFXAbstractParticleOutput.FlipbookLayout flipbookLayout = (global::UnityEditor.VFX.VFXAbstractParticleOutput.FlipbookLayout)0;
        [global::UnityEngine.SerializeField] protected bool flipbookBlendFrames = false;
        [global::UnityEngine.SerializeField] protected bool flipbookMotionVectors = false;
        [global::UnityEngine.SerializeField] protected bool useSoftParticle = false;
        [global::UnityEngine.SerializeField, global::UnityEngine.Serialization.FormerlySerializedAs("sortPriority")] protected int vfxSystemSortPriority = 0;
        [global::UnityEngine.SerializeField] protected global::UnityEditor.VFX.VFXAbstractParticleOutput.SortActivationMode sort = (global::UnityEditor.VFX.VFXAbstractParticleOutput.SortActivationMode)0;
        [global::UnityEngine.SerializeField] protected global::UnityEditor.VFX.VFXSortingUtility.SortCriteria sortMode = (global::UnityEditor.VFX.VFXSortingUtility.SortCriteria)0;
        [global::UnityEngine.SerializeField] internal bool revertSorting = false;
        [global::UnityEngine.SerializeField] protected bool indirectDraw = false;
        [global::UnityEngine.SerializeField] protected bool computeCulling = false;
        [global::UnityEngine.SerializeField] protected bool frustumCulling = false;
        [global::UnityEngine.SerializeField] protected bool castShadows = false;
        [global::UnityEngine.SerializeField] protected bool useExposureWeight = false;
        [global::UnityEngine.SerializeField] protected bool enableRayTracing = false;
        [global::UnityEngine.SerializeField] protected uint decimationFactor = 1u;
        [global::UnityEngine.SerializeField] protected global::UnityEditor.VFX.VFXAbstractParticleOutput.RayTracedScaleMode raytracedScaleMode = (global::UnityEditor.VFX.VFXAbstractParticleOutput.RayTracedScaleMode)0;
        public bool needsOwnSort = false;
        public bool needsOwnAabbBuffer = false;
    }
}
