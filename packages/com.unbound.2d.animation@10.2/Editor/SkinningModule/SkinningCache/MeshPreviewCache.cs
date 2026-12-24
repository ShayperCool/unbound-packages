using UnityEngine;

namespace UnityEditor.U2D.Animation
{
    internal class MeshPreviewCache : SkinningObject
    {
        [SerializeField]
        private SpriteCache m_Sprite;

        [SerializeField]
        private Mesh m_Mesh;

        [SerializeField]
        private Mesh m_DefaultMesh;
    }
}
