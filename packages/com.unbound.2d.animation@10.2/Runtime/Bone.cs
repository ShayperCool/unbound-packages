using UnityEngine;

namespace UnityEngine.U2D.Animation
{
    internal class Bone : MonoBehaviour
    {
        [SerializeField]
        [HideInInspector]
        private string m_Guid;

        public string guid
        {
            get => m_Guid;
            set => m_Guid = value;
        }
    }
}
