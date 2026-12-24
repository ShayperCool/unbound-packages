using System.Collections.Generic;
using UnityEngine;

namespace UnityEditor.U2D.Animation
{
    internal class TransformCache : SkinningObject
    {
        [SerializeField]
        private TransformCache m_Parent;

        [SerializeField]
        private List<TransformCache> m_Children = new List<TransformCache>();

        [SerializeField]
        private Vector3 m_LocalPosition;

        [SerializeField]
        private Quaternion m_LocalRotation = Quaternion.identity;

        [SerializeField]
        private Vector3 m_LocalScale = Vector3.one;

        [SerializeField]
        private Matrix4x4 m_LocalToWorldMatrix = Matrix4x4.identity;
    }
}
