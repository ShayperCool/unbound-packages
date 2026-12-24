namespace UnityEngine.Rendering.PostProcessing
{
    sealed class TargetPool
    {
        readonly int[] m_Pool;
        int m_Current;

        internal TargetPool()
        {
            m_Pool = new int[16];
            for (int i = 0; i < m_Pool.Length; i++)
                m_Pool[i] = Shader.PropertyToID("_PostProcessTargetPool_" + i);
            m_Current = 0;
        }

        internal int Get()
        {
            int id = m_Pool[m_Current];
            m_Current = (m_Current + 1) % m_Pool.Length;
            return id;
        }

        internal void Reset()
        {
            m_Current = 0;
        }
    }
}
