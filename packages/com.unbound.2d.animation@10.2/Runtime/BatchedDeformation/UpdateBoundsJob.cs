namespace UnityEngine.U2D.Animation
{
    internal struct UpdateBoundJob
    {
        private Vector3 m_Min;
        private Vector3 m_Max;

        public UpdateBoundJob(Vector3 first)
        {
            m_Min = first;
            m_Max = first;
        }

        public void Include(Vector3 point)
        {
            m_Min = Vector3.Min(m_Min, point);
            m_Max = Vector3.Max(m_Max, point);
        }

        public Bounds Result => new Bounds(m_Min + (m_Max - m_Min) * 0.5f, m_Max - m_Min);
    }
}
