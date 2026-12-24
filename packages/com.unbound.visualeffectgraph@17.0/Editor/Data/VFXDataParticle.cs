namespace UnityEditor.VFX
{
    internal partial class VFXDataParticle : global::UnityEditor.VFX.VFXData
    {
        public enum DataType { Particle = 0, ParticleStrip = 1 }
        [global::UnityEngine.SerializeField] protected global::UnityEditor.VFX.VFXDataParticle.DataType dataType = (global::UnityEditor.VFX.VFXDataParticle.DataType)0;
        [global::UnityEngine.SerializeField, global::UnityEngine.Serialization.FormerlySerializedAs("m_Capacity")] protected uint capacity = 128u;
        [global::UnityEngine.SerializeField] protected uint stripCapacity = 1u;
        [global::UnityEngine.SerializeField] protected uint particlePerStripCount = 128u;
        [global::UnityEngine.SerializeField] protected bool needsComputeBounds = false;
        [global::UnityEngine.SerializeField, global::UnityEngine.Serialization.FormerlySerializedAs("boundsSettingMode")] public global::UnityEditor.VFX.BoundsSettingMode boundsMode = (global::UnityEditor.VFX.BoundsSettingMode)0;
        [global::UnityEngine.SerializeField] private global::UnityEngine.VFX.VFXSpace m_Space;
        public global::UnityEngine.VFX.VFXSpace space { get => m_Space; set => m_Space = value; }
    }
}
