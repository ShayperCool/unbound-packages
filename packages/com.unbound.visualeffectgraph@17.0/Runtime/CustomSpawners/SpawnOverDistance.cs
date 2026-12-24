namespace UnityEngine.VFX
{
    internal class SpawnOverDistance : VFXSpawnerCallbacks
    {
        public class InputProperties
        {
            public Vector3 Position;
            public float RatePerUnit = 10.0f;
            public float VelocityThreshold = 50.0f;
            public bool ClampToOne = false;
        }

        private static readonly int s_PositionId = Shader.PropertyToID("Position");
        private static readonly int s_RatePerUnitId = Shader.PropertyToID("RatePerUnit");
        private static readonly int s_VelocityThresholdId = Shader.PropertyToID("VelocityThreshold");
        private static readonly int s_ClampToOneId = Shader.PropertyToID("ClampToOne");
        private static readonly int s_PositionAttrId = Shader.PropertyToID("position");
        private static readonly int s_OldPositionAttrId = Shader.PropertyToID("oldPosition");

        private Vector3 m_OldPosition;

        public override void OnPlay(VFXSpawnerState state, VFXExpressionValues vfxValues, VisualEffect vfxComponent)
        {
            m_OldPosition = vfxValues.GetVector3(s_PositionId);
        }

        public override void OnUpdate(VFXSpawnerState state, VFXExpressionValues vfxValues, VisualEffect vfxComponent)
        {
            if (state.playing && state.deltaTime > 0.0f)
            {
                float threshold = vfxValues.GetFloat(s_VelocityThresholdId);
                Vector3 pos = vfxValues.GetVector3(s_PositionId);
                float dist = Vector3.Magnitude(m_OldPosition - pos);
                float velocity = dist / state.deltaTime;
                if (threshold <= 0.0f || velocity < threshold)
                {
                    float count = dist * vfxValues.GetFloat(s_RatePerUnitId);
                    if (vfxValues.GetBool(s_ClampToOneId))
                        count = Mathf.Min(count, 1.0f);
                    state.spawnCount += count;
                    state.vfxEventAttribute.SetVector3(s_OldPositionAttrId, m_OldPosition);
                    state.vfxEventAttribute.SetVector3(s_PositionAttrId, pos);
                }
                m_OldPosition = pos;
            }
        }

        public override void OnStop(VFXSpawnerState state, VFXExpressionValues vfxValues, VisualEffect vfxComponent)
        {
        }
    }
}
