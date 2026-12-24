// Clean-room Unbound Input System implementation.
#pragma warning disable CS0108, CS0114, CS0169, CS0414, CS0618, CS0649, CS0660, CS0661, CS1591

namespace UnityEngine.InputSystem.Editor
{
#if UNITY_EDITOR
    internal partial class InputStateWindow : global::UnityEditor.EditorWindow
    {
        [global::UnityEngine.SerializeField]
        internal int m_SelectedStateBuffer;
        [global::UnityEngine.SerializeField]
        internal bool m_CompareStateBuffers;
        [global::UnityEngine.SerializeField]
        internal bool m_ShowDifferentOnly;
        [global::UnityEngine.SerializeField]
        internal bool m_ShowRawBytes;
        [global::UnityEngine.SerializeField]
        internal bool m_ShowAsBits;
        [global::UnityEngine.SerializeField]
        internal bool m_PollControlState;
        [global::UnityEngine.SerializeField]
        internal global::UnityEngine.Vector2 m_HexDumpScrollPosition;
    }
#endif
}
