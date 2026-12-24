namespace UnityEditor.VFX
{
    internal partial class VFXBasicSpawner : global::UnityEditor.VFX.VFXContext
    {
        public enum DelayMode { None = 0, Constant = 1, Random = 2 }
        public enum LoopMode { Infinite = 0, Constant = 1, Random = 2 }
        [global::UnityEngine.SerializeField] private global::UnityEditor.VFX.VFXBasicSpawner.LoopMode loopDuration = (global::UnityEditor.VFX.VFXBasicSpawner.LoopMode)0;
        [global::UnityEngine.SerializeField] private global::UnityEditor.VFX.VFXBasicSpawner.LoopMode loopCount = (global::UnityEditor.VFX.VFXBasicSpawner.LoopMode)0;
        [global::UnityEngine.SerializeField] private global::UnityEditor.VFX.VFXBasicSpawner.DelayMode delayBeforeLoop = (global::UnityEditor.VFX.VFXBasicSpawner.DelayMode)0;
        [global::UnityEngine.SerializeField] private global::UnityEditor.VFX.VFXBasicSpawner.DelayMode delayAfterLoop = (global::UnityEditor.VFX.VFXBasicSpawner.DelayMode)0;
    }
}
