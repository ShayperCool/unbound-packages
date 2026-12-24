// Clean-room Unbound UGUI PositionAsUV1 (MIT License)
using UnityEngine;

namespace UnityEngine.UI
{
    public partial class PositionAsUV1 : BaseMeshEffect
    {
        protected PositionAsUV1() { }

        public override void ModifyMesh(VertexHelper vh)
        {
            if (!IsActive()) return;
            UIVertex vert = new UIVertex();
            for (int i = 0; i < vh.currentVertCount; i++)
            {
                vh.PopulateUIVertex(ref vert, i);
                vert.uv1 = new Vector4(vert.position.x, vert.position.y, 0f, 0f);
                vh.SetUIVertex(vert, i);
            }
        }
    }
}
