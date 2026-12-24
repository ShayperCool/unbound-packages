// Clean-room Unbound Input System implementation.
#pragma warning disable CS0108, CS0114, CS0169, CS0414, CS0618, CS0649, CS0660, CS0661, CS1591

namespace UnityEngine.InputSystem
{
    internal partial class InputAnalytics
    {
        [global::System.Serializable]
        internal partial struct FirstUserInteractionEventData
        {
        }
        [global::System.Serializable]
        internal partial struct ShutdownEventData
        {
            public int max_num_devices;
            public int max_state_size_in_bytes;
            public int total_event_bytes;
            public int total_event_count;
            public int total_frame_count;
            public float total_event_processing_time;
        }
        [global::System.Serializable]
        internal partial struct StartupEventData
        {
            public string version;
            public global::UnityEngine.InputSystem.InputAnalytics.StartupEventData.DeviceInfo[] devices;
            public global::UnityEngine.InputSystem.InputAnalytics.StartupEventData.DeviceInfo[] unrecognized_devices;
            public bool new_enabled;
            public bool old_enabled;
            [global::System.Serializable]
            internal partial struct DeviceInfo
            {
                public string layout;
                public string @interface;
                public string product;
                public bool native;
            }
        }
    }
}
