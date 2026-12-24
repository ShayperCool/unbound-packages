namespace UnityEditor.VFX
{
    internal partial class VFXBasicUpdate : global::UnityEditor.VFX.VFXContext
    {
        public enum VFXIntegrationMode { Euler = 0, None = 1 }
        [global::UnityEngine.SerializeField] private global::UnityEditor.VFX.VFXBasicUpdate.VFXIntegrationMode integration = (global::UnityEditor.VFX.VFXBasicUpdate.VFXIntegrationMode)0;
        [global::UnityEngine.SerializeField] private global::UnityEditor.VFX.VFXBasicUpdate.VFXIntegrationMode angularIntegration = (global::UnityEditor.VFX.VFXBasicUpdate.VFXIntegrationMode)0;
        [global::UnityEngine.SerializeField] private bool ageParticles = true;
        [global::UnityEngine.SerializeField] private bool reapParticles = true;
        [global::UnityEngine.SerializeField] private bool skipZeroDeltaUpdate = false;
        [global::System.NonSerialized] public global::System.Collections.Generic.IEnumerable<string> rayTracingDefines;
    }
}
