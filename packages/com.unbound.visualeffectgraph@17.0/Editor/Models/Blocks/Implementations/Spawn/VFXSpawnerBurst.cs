namespace UnityEditor.VFX
{
    internal partial class VFXSpawnerBurst : global::UnityEditor.VFX.VFXAbstractSpawner
    {
        public enum RandomMode { Off = 0, Uniform = 1 }
        public enum RepeatMode { Single = 0, Periodic = 1 }
        [global::UnityEngine.SerializeField] private global::UnityEditor.VFX.VFXSpawnerBurst.RepeatMode repeat = (global::UnityEditor.VFX.VFXSpawnerBurst.RepeatMode)0;
        [global::UnityEngine.SerializeField] private global::UnityEditor.VFX.VFXSpawnerBurst.RandomMode spawnMode = (global::UnityEditor.VFX.VFXSpawnerBurst.RandomMode)0;
        [global::UnityEngine.SerializeField] private global::UnityEditor.VFX.VFXSpawnerBurst.RandomMode delayMode = (global::UnityEditor.VFX.VFXSpawnerBurst.RandomMode)0;
    }
}
