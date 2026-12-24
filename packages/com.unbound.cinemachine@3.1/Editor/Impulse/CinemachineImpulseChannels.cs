using System;
using UnityEngine;

namespace Unity.Cinemachine.Editor
{
    [Serializable]
    public partial class CinemachineImpulseChannels : ScriptableObject
    {
        public string[] ImpulseChannels = Array.Empty<string>();

        private static CinemachineImpulseChannels s_Instance;

        public static CinemachineImpulseChannels InstanceIfExists => s_Instance;
        public static CinemachineImpulseChannels Instance
        {
            get
            {
                if (s_Instance == null)
                    s_Instance = CreateInstance<CinemachineImpulseChannels>();
                return s_Instance;
            }
        }

        public CinemachineImpulseChannels() { }
    }
}
