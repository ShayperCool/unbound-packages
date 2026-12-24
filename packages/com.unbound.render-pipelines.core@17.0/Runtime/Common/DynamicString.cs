// Auto-generated clean-room contract scaffold for com.unbound.render-pipelines.core.
// Authored exclusively from frozen Room A public API and serialization contracts.
#pragma warning disable 0108, 0109, 0114, 0169, 0414, 0618, 0649, 0659, 0660, 0661, 8600, 8601, 8602, 8603, 8604, 8618, 8625

namespace UnityEngine.Rendering
{
    public partial class DynamicString : global::UnityEngine.Rendering.DynamicArray<char>
    {
        public DynamicString() : base() { }

        public DynamicString(int capacity) : base(capacity, false) { }

        public DynamicString(string s) : base(s != null ? s.Length : 0, false)
        {
            Append(s);
        }

        public void Append(string s)
        {
            if (string.IsNullOrEmpty(s))
                return;
            int oldSize = size;
            Resize(oldSize + s.Length, true);
            for (int i = 0; i < s.Length; i++)
                m_Array[oldSize + i] = s[i];
        }

        public void Append(global::UnityEngine.Rendering.DynamicString s)
        {
            if (s == null || s.size == 0)
                return;
            int oldSize = size;
            int count = s.size;
            Resize(oldSize + count, true);
            global::System.Array.Copy(s.m_Array, 0, m_Array, oldSize, count);
        }

        public override string ToString()
        {
            return size > 0 ? new string(m_Array, 0, size) : string.Empty;
        }
    }
}
