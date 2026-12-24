using System;
using UnityEngine;

namespace Unity.Cinemachine
{
    [Serializable]
    public partial struct PrioritySettings
    {
        public bool Enabled;
        [SerializeField]
        private int m_Value;

        public int Value
        {
            get => Enabled ? m_Value : 0;
            set
            {
                Enabled = true;
                m_Value = value;
            }
        }

        public static implicit operator PrioritySettings(int priority) => new PrioritySettings { Enabled = true, m_Value = priority };
        public static implicit operator int(PrioritySettings prioritySettings) => prioritySettings.Value;
    }
}
