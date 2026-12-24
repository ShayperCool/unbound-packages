// MIT License - Copyright (c) 2026 Unbound Contributors
using System;
using UnityEditor;
using UnityEngine;

namespace Cinemachine.Editor
{
    [Serializable]
    public class CinemachineImpulseChannels : ScriptableObject
    {
        public string[] ImpulseChannels = new string[] { "Default" };

        private static CinemachineImpulseChannels s_Instance;

        public static CinemachineImpulseChannels InstanceIfExists
        {
            get
            {
                if (s_Instance == null)
                {
                    string[] guids = AssetDatabase.FindAssets("t:CinemachineImpulseChannels");
                    if (guids != null && guids.Length > 0)
                        s_Instance = AssetDatabase.LoadAssetAtPath<CinemachineImpulseChannels>(AssetDatabase.GUIDToAssetPath(guids[0]));
                }
                return s_Instance;
            }
        }

        public static CinemachineImpulseChannels Instance
        {
            get
            {
                if (InstanceIfExists == null)
                    s_Instance = CreateInstance<CinemachineImpulseChannels>();
                return s_Instance;
            }
        }
    }
}
