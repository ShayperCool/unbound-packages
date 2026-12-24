using Unity.Collections;
using Unity.Jobs;
using Unity.Mathematics;
using UnityEngine;

namespace UnityEngine.U2D
{
    internal class SpriteShapeDefaultCreator : SpriteShapeGeometryCreator
    {
        private static SpriteShapeDefaultCreator s_Creator;

        internal static SpriteShapeDefaultCreator defaultInstance
        {
            get
            {
                if (s_Creator == null)
                {
                    s_Creator = CreateInstance<SpriteShapeDefaultCreator>();
                    s_Creator.hideFlags = HideFlags.DontSave;
                }
                return s_Creator;
            }
        }

        public override int GetVertexArrayCount(SpriteShapeController sc)
        {
            if (sc == null || sc.spline == null)
                return 0;

            var spline = sc.spline;
            int pointCount = spline.GetPointCount();
            if (pointCount < 2)
                return 0;

            bool isClosed = !spline.isOpenEnded && pointCount >= 3;
            int segCount = isClosed ? pointCount : pointCount - 1;
            int detail = Mathf.Max(4, sc.splineDetail);

            // Estimate total spline arc length from control point chords + tangent handles (zero alloc)
            float totalLength = 0f;
            int curvedSegs = 0;
            for (int i = 0; i < segCount; i++)
            {
                int j = (i + 1) % pointCount;
                Vector3 p0 = spline.GetPosition(i);
                Vector3 p1 = spline.GetPosition(j);
                float chord = Vector3.Distance(p0, p1);
                bool curved = spline.GetTangentMode(i) != ShapeTangentMode.Linear ||
                              spline.GetTangentMode(j) != ShapeTangentMode.Linear;
                if (curved)
                {
                    curvedSegs++;
                    chord += spline.GetRightTangent(i).magnitude + spline.GetLeftTangent(j).magnitude;
                }
                totalLength += chord;
            }

            // Find narrowest edge sprite world width (center span if bordered) to bound tiled quads
            float minTileWidth = 1f;
            var edgeSprites = sc.edgeSpriteArray;
            if (edgeSprites != null && edgeSprites.Length > 0)
            {
                float smallest = float.MaxValue;
                for (int i = 0; i < edgeSprites.Length; i++)
                {
                    var sp = edgeSprites[i];
                    if (sp == null)
                        continue;
                    float ppu = Mathf.Max(sp.pixelsPerUnit, 1f);
                    float w = sp.rect.width;
                    float inner = w - sp.border.x - sp.border.z;
                    float worldW = (inner > 1f ? inner : w) / ppu;
                    if (worldW > 0.01f && worldW < smallest)
                        smallest = worldW;
                }
                if (smallest < float.MaxValue)
                    minTileWidth = Mathf.Max(smallest, 0.05f);
            }

            // Account for 6 indices per tiled quad + curved samples + 9-slice caps + fill + corners
            int tilesEst = Mathf.CeilToInt(totalLength / minTileWidth) + pointCount * 4;
            int curveQuads = curvedSegs * detail;
            int edgeIndices = (tilesEst + curveQuads) * 6;
            int fillIndices = isClosed ? (pointCount * detail * 6) : 0;
            int cornerIndices = pointCount * 6;
            int raw = edgeIndices + fillIndices + cornerIndices + 512;

            // Round up to a 1024-slot bucket so small dynamic vertex edits reuse SpriteShapeRenderer buffers
            int bucketed = ((raw + 1023) / 1024) * 1024;
            return Mathf.Clamp(bucketed, 1024, 65536);
        }

        public override JobHandle MakeCreatorJob(
            SpriteShapeController sc,
            NativeArray<ushort> indices,
            NativeSlice<Vector3> positions,
            NativeSlice<Vector2> texCoords,
            NativeSlice<Vector4> tangents,
            NativeArray<SpriteShapeSegment> segments,
            NativeArray<float2> colliderData)
        {
            return sc.ScheduleDefaultGeneratorJob(
                indices,
                positions,
                texCoords,
                tangents,
                segments,
                colliderData);
        }

        public override int GetVersion()
        {
            return 1;
        }
    }
}
