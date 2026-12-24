// Clean-room Unbound UGUI Outline (MIT License)
using UnityEngine;

namespace UnityEngine.UI
{
    public partial class Outline : Shadow
    {
        protected Outline() { }

        public override void ModifyMesh(VertexHelper vh)
        {
            if (!IsActive()) return;
            var verts = UguiListPool<UIVertex>.Get();
            vh.GetUIVertexStream(verts);

            var neededCapacity = verts.Count * 5;
            if (verts.Capacity < neededCapacity)
                verts.Capacity = neededCapacity;

            var start = 0;
            var end = verts.Count;
            ApplyShadowZeroAlloc(verts, effectColor, start, verts.Count, effectDistance.x, effectDistance.y);

            start = end;
            end = verts.Count;
            ApplyShadowZeroAlloc(verts, effectColor, start, verts.Count, effectDistance.x, -effectDistance.y);

            start = end;
            end = verts.Count;
            ApplyShadowZeroAlloc(verts, effectColor, start, verts.Count, -effectDistance.x, effectDistance.y);

            start = end;
            end = verts.Count;
            ApplyShadowZeroAlloc(verts, effectColor, start, verts.Count, -effectDistance.x, -effectDistance.y);

            vh.Clear();
            vh.AddUIVertexTriangleStream(verts);
            UguiListPool<UIVertex>.Release(verts);
        }
    }
}
