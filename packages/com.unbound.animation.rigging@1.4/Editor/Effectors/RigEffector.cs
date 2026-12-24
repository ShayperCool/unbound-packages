using UnityEngine;
using UnityEngine.Animations.Rigging;

namespace UnityEditor.Animations.Rigging
{
    internal class RigEffector : ScriptableObject, IRigEffector
    {
        [SerializeField]
        private RigEffectorData m_Data;

        public RigEffectorData data
        {
            get => m_Data;
            set => m_Data = value;
        }
    }
}
