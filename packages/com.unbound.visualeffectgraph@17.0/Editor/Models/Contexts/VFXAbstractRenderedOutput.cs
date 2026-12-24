namespace UnityEditor.VFX
{
    internal abstract partial class VFXAbstractRenderedOutput : global::UnityEditor.VFX.VFXContext
    {
        public enum BlendMode { Additive = 0, Alpha = 1, AlphaPremultiplied = 2, Opaque = 3 }
        public enum CullMode { Default = 0, Front = 1, Back = 2, Off = 3 }
        public enum ZTestMode { Default = 0, Less = 1, Greater = 2, LEqual = 3, GEqual = 4, Equal = 5, NotEqual = 6, Always = 7 }
        public enum ZWriteMode { Default = 0, On = 1, Off = 2 }
        public global::UnityEditor.VFX.VFXAbstractRenderedOutput.BlendMode blendMode = (global::UnityEditor.VFX.VFXAbstractRenderedOutput.BlendMode)1;
        [global::UnityEngine.SerializeField] protected global::UnityEditor.VFX.VFXAbstractRenderedOutput.CullMode cullMode = (global::UnityEditor.VFX.VFXAbstractRenderedOutput.CullMode)0;
        [global::UnityEngine.SerializeField] protected global::UnityEditor.VFX.VFXAbstractRenderedOutput.ZWriteMode zWriteMode = (global::UnityEditor.VFX.VFXAbstractRenderedOutput.ZWriteMode)0;
        [global::UnityEngine.SerializeField] protected global::UnityEditor.VFX.VFXAbstractRenderedOutput.ZTestMode zTestMode = (global::UnityEditor.VFX.VFXAbstractRenderedOutput.ZTestMode)0;
        [global::UnityEngine.SerializeField] protected bool useAlphaClipping = false;
        [global::UnityEngine.SerializeField] protected bool generateMotionVector = false;
        [global::UnityEngine.SerializeField, global::UnityEngine.Serialization.FormerlySerializedAs("excludeFromTAA")] protected bool excludeFromTUAndAA = false;
        [global::UnityEngine.SerializeField, global::UnityEngine.Serialization.FormerlySerializedAs("materialOffset")] protected int sortingPriority = 0;
        [global::UnityEngine.SerializeField] private System.Collections.Generic.List<global::UnityEditor.VFX.VFXSRPSubOutput> m_SubOutputs;
    }
}
