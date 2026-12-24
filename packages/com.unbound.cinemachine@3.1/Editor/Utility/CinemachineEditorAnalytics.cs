// Clean-room Unbound Cinemachine implementation.
#pragma warning disable 0108, 0109, 0114, 0649, 0067
namespace Unity.Cinemachine.Editor
{
    internal static partial class CinemachineEditorAnalytics
    {

        [System.Serializable]
        internal partial class CreateEventData
        {
            public string vcam_created;
        }

        [System.Serializable]
        internal partial class ProjectData
        {
            public int brain_count;
            public int vcam_count;
            public int cam_count;
            public Unity.Cinemachine.Editor.CinemachineEditorAnalytics.VcamData[] vcams;
            public float time_elapsed;
        }

        [System.Serializable]
        internal partial class VcamData
        {
            public string id;
            public string vcam_class;
            public bool has_follow_target;
            public bool has_lookat_target;
            public string blend_hint;
            public bool inherit_position;
            public string standby_update;
            public string mode_overwrite;
            public string body_component;
            public string aim_component;
            public string noise_component;
            public int custom_component_count;
            public string[] extensions;
            public int custom_extension_count;
        }
    }
}
