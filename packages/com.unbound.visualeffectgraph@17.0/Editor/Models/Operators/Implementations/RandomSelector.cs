namespace UnityEditor.VFX.Operator
{
    internal partial class RandomSelector : global::UnityEditor.VFX.Operator.VFXOperatorDynamicBranch
    {
        public enum Mode { Uniform = 0, Weighted = 1 }
        [global::UnityEngine.SerializeField, global::UnityEngine.Serialization.FormerlySerializedAs("m_IntegratedRandom")] private bool m_IntegratedRandomDeprecated = true;
        [global::UnityEngine.SerializeField] private global::UnityEditor.VFX.Operator.RandomSelector.Mode m_Mode = (global::UnityEditor.VFX.Operator.RandomSelector.Mode)0;
        [global::UnityEngine.SerializeField] private global::UnityEditor.VFX.VFXSeedMode m_Seed = (global::UnityEditor.VFX.VFXSeedMode)0;
        [global::UnityEngine.SerializeField] private bool m_Constant = true;
        [global::UnityEngine.SerializeField] private bool m_Weighted = true;
        [global::UnityEngine.SerializeField] private bool m_ClampWeight = false;
        [global::UnityEngine.SerializeField] private uint m_EntryCount = 3u;
    }
}
