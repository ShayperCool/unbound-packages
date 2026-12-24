// MIT License - Copyright (c) 2026 Unbound Contributors
using System;
using System.Collections.Generic;

namespace Cinemachine.Editor
{
    internal static class CinemachineEditorAnalytics
    {
        [Serializable]
        internal struct ProjectData
        {
            public int brain_count;
            public int vcam_count;
            public int cam_count;
            public List<VcamData> vcams;
            public float time_elapsed;
        }

        [Serializable]
        internal struct VcamData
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

        public static ProjectData CollectSceneSnapshot()
        {
            var data = new ProjectData
            {
                vcams = new List<VcamData>(),
                time_elapsed = (float)UnityEditor.EditorApplication.timeSinceStartup
            };
            var brains = UnityEngine.Object.FindObjectsByType<CinemachineBrain>(UnityEngine.FindObjectsSortMode.None);
            var vcams = UnityEngine.Object.FindObjectsByType<CinemachineVirtualCameraBase>(UnityEngine.FindObjectsSortMode.None);
            var cams = UnityEngine.Object.FindObjectsByType<UnityEngine.Camera>(UnityEngine.FindObjectsSortMode.None);
            data.brain_count = brains.Length;
            data.vcam_count = vcams.Length;
            data.cam_count = cams.Length;
            for (int i = 0; i < vcams.Length; ++i)
            {
                var v = vcams[i];
                if (v == null) continue;
                var entry = new VcamData
                {
                    id = v.GetInstanceID().ToString(),
                    vcam_class = v.GetType().Name,
                    has_follow_target = v.Follow != null,
                    has_lookat_target = v.LookAt != null,
                    standby_update = v.m_StandbyUpdate.ToString(),
                    extensions = Array.Empty<string>()
                };
                if (v is CinemachineVirtualCamera cmv)
                {
                    entry.blend_hint = cmv.m_Transitions.m_BlendHint.ToString();
                    entry.inherit_position = cmv.m_Transitions.m_InheritPosition;
                    entry.mode_overwrite = cmv.m_Lens.ModeOverride.ToString();
                    var body = cmv.GetCinemachineComponent(CinemachineCore.Stage.Body);
                    var aim = cmv.GetCinemachineComponent(CinemachineCore.Stage.Aim);
                    var noise = cmv.GetCinemachineComponent(CinemachineCore.Stage.Noise);
                    entry.body_component = body != null ? body.GetType().Name : "";
                    entry.aim_component = aim != null ? aim.GetType().Name : "";
                    entry.noise_component = noise != null ? noise.GetType().Name : "";
                }
                data.vcams.Add(entry);
            }
            return data;
        }
    }
}
