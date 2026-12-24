// Clean-room Unbound Input System implementation.
#pragma warning disable CS0108, CS0114, CS0169, CS0414, CS0618, CS0649, CS0660, CS0661, CS1591

namespace UnityEngine.InputSystem.Editor
{
#if UNITY_EDITOR
    internal partial class InputActionsEditorSessionAnalytic
    {
        [global::System.Serializable]
        internal partial struct Data
        {
            public global::UnityEngine.InputSystem.Editor.InputActionsEditorSessionAnalytic.Data.Kind kind;
            public double session_duration_seconds;
            public double session_focus_duration_seconds;
            public int session_focus_switch_count;
            public int action_map_modification_count;
            public int action_modification_count;
            public int binding_modification_count;
            public int control_scheme_modification_count;
            public int explicit_save_count;
            public int auto_save_count;
            public int reset_count;
        }
    }
#endif
}
