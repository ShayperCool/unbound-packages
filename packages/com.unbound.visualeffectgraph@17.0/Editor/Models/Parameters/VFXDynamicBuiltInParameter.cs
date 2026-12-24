namespace UnityEditor.VFX
{
    internal partial class VFXDynamicBuiltInParameter : global::UnityEditor.VFX.VFXOperator
    {
        public enum BuiltInFlag { None = 0, DeltaTime = 1, TotalTime = 2, SystemSeed = 4, FrameIndex = 8 }
        [global::UnityEngine.SerializeField] protected global::UnityEditor.VFX.VFXDynamicBuiltInParameter.BuiltInFlag m_BuiltInParameters = (global::UnityEditor.VFX.VFXDynamicBuiltInParameter.BuiltInFlag)1;
    }
}
