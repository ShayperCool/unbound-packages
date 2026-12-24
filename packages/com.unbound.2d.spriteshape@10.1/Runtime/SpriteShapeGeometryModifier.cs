using Unity.Collections;
using Unity.Jobs;
using Unity.Mathematics;
using UnityEngine;

namespace UnityEngine.U2D
{
    public abstract class SpriteShapeGeometryModifier : ScriptableObject
    {
        public abstract JobHandle MakeModifierJob(
            JobHandle generator,
            SpriteShapeController spriteShapeController,
            NativeArray<ushort> indices,
            NativeSlice<Vector3> positions,
            NativeSlice<Vector2> texCoords,
            NativeSlice<Vector4> tangents,
            NativeArray<SpriteShapeSegment> segments,
            NativeArray<float2> colliderData);

        public virtual int GetVersion()
        {
            return GetInstanceID();
        }
    }
}
