// MIT License - Copyright (c) 2026 Unbound Contributors
using UnityEditor;

namespace Cinemachine
{
    internal static class CinemachineColliderPrefs
    {
        private const string kShowColliderGizmosKey = "CNMCN_Collider_ShowGizmos";

        public static bool ShowColliderGizmos
        {
            get => EditorPrefs.GetBool(kShowColliderGizmosKey, true);
            set => EditorPrefs.SetBool(kShowColliderGizmosKey, value);
        }
    }
}
