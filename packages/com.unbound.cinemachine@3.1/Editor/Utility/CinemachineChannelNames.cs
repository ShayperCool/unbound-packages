using System;
using UnityEngine;

namespace Unity.Cinemachine.Editor
{
    [Serializable]
    public partial class CinemachineChannelNames : ScriptableObject
    {
        public string[] ChannelNames = Array.Empty<string>();

        private static CinemachineChannelNames s_Instance;

        public static CinemachineChannelNames InstanceIfExists => s_Instance;
        public static CinemachineChannelNames Instance
        {
            get
            {
                if (s_Instance == null)
                    s_Instance = CreateInstance<CinemachineChannelNames>();
                return s_Instance;
            }
        }

        public CinemachineChannelNames() { }
    }
}
