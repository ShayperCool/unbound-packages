namespace UnityEngine.VFX
{
    internal class LoopAndDelay : VFXSpawnerCallbacks
    {
        public class InputProperties
        {
            [Tooltip("Sets the number of times the spawner loops.")]
            public int LoopCount = 1;
            [Tooltip("Sets the duration of each loop in seconds.")]
            public float LoopDuration = 4.0f;
            [Tooltip("Sets the delay between loops in seconds.")]
            public float Delay = 1.0f;
        }

        private static readonly int s_LoopCountId = Shader.PropertyToID("LoopCount");
        private static readonly int s_LoopDurationId = Shader.PropertyToID("LoopDuration");
        private static readonly int s_DelayId = Shader.PropertyToID("Delay");

        private int m_MaxLoopCount;
        private int m_CurrentLoopCount;
        private float m_CurrentLoopDuration;
        private float m_CurrentDelay;
        private bool m_InDelay;
        private float m_DelayRemaining;

        public override void OnPlay(VFXSpawnerState state, VFXExpressionValues vfxValues, VisualEffect vfxComponent)
        {
            m_CurrentLoopCount = 0;
            m_InDelay = false;
            m_DelayRemaining = 0f;
            m_MaxLoopCount = vfxValues.GetInt(s_LoopCountId);
            m_CurrentLoopDuration = Mathf.Max(0f, vfxValues.GetFloat(s_LoopDurationId));
            m_CurrentDelay = Mathf.Max(0f, vfxValues.GetFloat(s_DelayId));
            state.loopCount = m_MaxLoopCount;
            state.loopIndex = 0;
            state.loopDuration = m_CurrentLoopDuration;
            state.delayAfterLoop = m_CurrentDelay;
        }

        public override void OnUpdate(VFXSpawnerState state, VFXExpressionValues vfxValues, VisualEffect vfxComponent)
        {
            if (m_InDelay)
            {
                state.playing = false;
                state.spawnCount = 0f;
                m_DelayRemaining -= state.deltaTime;
                if (m_DelayRemaining <= 0f)
                {
                    m_InDelay = false;
                    m_CurrentLoopCount++;
                    state.loopIndex = m_CurrentLoopCount;
                    state.totalTime = -m_DelayRemaining;
                    m_DelayRemaining = 0f;
                    m_CurrentLoopDuration = Mathf.Max(0f, vfxValues.GetFloat(s_LoopDurationId));
                    m_CurrentDelay = Mathf.Max(0f, vfxValues.GetFloat(s_DelayId));
                    state.loopDuration = m_CurrentLoopDuration;
                    state.delayAfterLoop = m_CurrentDelay;
                    state.playing = true;
                }
                return;
            }

            if (state.playing && state.totalTime >= m_CurrentLoopDuration)
            {
                if (m_MaxLoopCount <= 0 || m_CurrentLoopCount + 1 < m_MaxLoopCount)
                {
                    float overshoot = state.totalTime - m_CurrentLoopDuration;
                    if (m_CurrentDelay > 0f && overshoot < m_CurrentDelay)
                    {
                        m_InDelay = true;
                        m_DelayRemaining = m_CurrentDelay - overshoot;
                        state.playing = false;
                        state.spawnCount = 0f;
                    }
                    else
                    {
                        m_CurrentLoopCount++;
                        state.loopIndex = m_CurrentLoopCount;
                        state.totalTime = Mathf.Max(0f, overshoot - m_CurrentDelay);
                        m_CurrentLoopDuration = Mathf.Max(0f, vfxValues.GetFloat(s_LoopDurationId));
                        m_CurrentDelay = Mathf.Max(0f, vfxValues.GetFloat(s_DelayId));
                        state.loopDuration = m_CurrentLoopDuration;
                        state.delayAfterLoop = m_CurrentDelay;
                    }
                }
                else
                {
                    state.playing = false;
                }
            }
        }

        public override void OnStop(VFXSpawnerState state, VFXExpressionValues vfxValues, VisualEffect vfxComponent)
        {
            m_InDelay = false;
            m_DelayRemaining = 0f;
        }
    }
}
