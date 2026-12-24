namespace UnityEngine.VFX
{
    internal class IncrementStripIndexOnStart : VFXSpawnerCallbacks
    {
        public class InputProperties
        {
            [Tooltip("Maximum Strip Count (Used to cycle indices)")]
            public uint StripMaxCount = 8;
        }

        private static readonly int s_StripIndexId = Shader.PropertyToID("stripIndex");
        private static readonly int s_StripMaxCountId = Shader.PropertyToID("StripMaxCount");
        private uint m_Index;

        public override void OnPlay(VFXSpawnerState state, VFXExpressionValues vfxValues, VisualEffect vfxComponent)
        {
            uint maxCount = vfxValues.GetUInt(s_StripMaxCountId);
            if (maxCount == 0) maxCount = 1;
            state.vfxEventAttribute.SetUint(s_StripIndexId, m_Index % maxCount);
            m_Index = (m_Index + 1u) % maxCount;
        }

        public override void OnUpdate(VFXSpawnerState state, VFXExpressionValues vfxValues, VisualEffect vfxComponent)
        {
        }

        public override void OnStop(VFXSpawnerState state, VFXExpressionValues vfxValues, VisualEffect vfxComponent)
        {
        }
    }
}
