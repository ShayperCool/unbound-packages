// Clean-room Unbound Input System implementation.
#pragma warning disable CS0108, CS0114, CS0169, CS0414, CS0618, CS0649, CS0660, CS0661, CS1591

namespace UnityEngine.InputSystem.Editor
{
#if UNITY_EDITOR
    internal partial class InputBuildAnalytic
    {
        [global::System.Serializable]
        internal partial struct InputBuildAnalyticData
        {
            public global::UnityEngine.InputSystem.Editor.InputBuildAnalytic.InputBuildAnalyticData.UpdateMode update_mode;
            public bool compensate_for_screen_orientation;
            public global::UnityEngine.InputSystem.Editor.InputBuildAnalytic.InputBuildAnalyticData.BackgroundBehavior background_behavior;
            public float default_deadzone_min;
            public float default_deadzone_max;
            public float default_button_press_point;
            public float button_release_threshold;
            public float default_tap_time;
            public float default_slow_tap_time;
            public float default_hold_time;
            public float tap_radius;
            public float multi_tap_delay_time;
            public global::UnityEngine.InputSystem.Editor.InputBuildAnalytic.InputBuildAnalyticData.EditorInputBehaviorInPlayMode editor_input_behavior_in_playmode;
            public global::UnityEngine.InputSystem.Editor.InputBuildAnalytic.InputBuildAnalyticData.InputActionPropertyDrawerMode input_action_property_drawer_mode;
            public int max_event_bytes_per_update;
            public int max_queued_events_per_update;
            public string[] supported_devices;
            public bool disable_redundant_events_merging;
            public bool shortcut_keys_consume_input;
            public bool shortcut_keys_use_action_priority;
            public bool feature_optimized_controls_enabled;
            public bool feature_read_value_caching_enabled;
            public bool feature_paranoid_read_value_caching_checks_enabled;
            public bool feature_use_imgui_editor_for_assets;
            public bool feature_disable_unity_remote_support;
            public bool feature_run_player_updates_in_editmode;
            public bool has_projectwide_input_action_asset;
            public bool has_settings_asset;
            public bool has_default_settings;
            public string build_guid;
        }
    }
#endif
}
