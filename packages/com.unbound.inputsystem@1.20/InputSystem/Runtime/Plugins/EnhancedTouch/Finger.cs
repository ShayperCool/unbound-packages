// Clean-room Unbound Input System implementation.
#pragma warning disable CS0108, CS0114, CS0169, CS0414, CS0618, CS0649, CS0660, CS0661, CS1591

namespace UnityEngine.InputSystem.EnhancedTouch
{
    public unsafe partial class Finger
    {
        internal readonly Touchscreen m_Screen;
        internal readonly int m_Index;
        internal bool m_IsActive;
        internal Touch m_CurrentTouch;
        internal Touch m_LastTouch;
        internal Touch[] m_History;
        internal int m_HistoryHead;
        internal int m_HistoryCount;

        internal Finger(Touchscreen screen, int index, int maxHistory)
        {
            m_Screen = screen;
            m_Index = index;
            m_History = maxHistory > 0 ? new Touch[maxHistory] : null;
        }

        public Touchscreen screen => m_Screen;
        public int index => m_Index;
        public bool isActive => m_IsActive;
        public Touch currentTouch => m_CurrentTouch;
        public Touch lastTouch => m_LastTouch;
        public Vector2 screenPosition => m_CurrentTouch.valid ? m_CurrentTouch.screenPosition : m_LastTouch.screenPosition;
        public TouchHistory touchHistory => new TouchHistory(this, m_HistoryCount);

        internal void RecordHistory(Touch touch)
        {
            if (m_History == null || m_History.Length == 0)
                return;
            m_History[m_HistoryHead] = touch;
            m_HistoryHead = (m_HistoryHead + 1) % m_History.Length;
            if (m_HistoryCount < m_History.Length)
                m_HistoryCount++;
        }

        internal Touch GetHistoryRecord(int index)
        {
            if (m_History == null || index < 0 || index >= m_HistoryCount)
                return default;
            // index 0 is most recent
            int pos = (m_HistoryHead - 1 - index) % m_History.Length;
            if (pos < 0) pos += m_History.Length;
            return m_History[pos];
        }
    }
}
