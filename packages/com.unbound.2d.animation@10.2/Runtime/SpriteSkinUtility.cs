using System;
using System.Reflection;
using Unity.Collections;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.U2D;

namespace UnityEngine.U2D.Animation
{
    internal static class SpriteRendererBridge
    {
        private static readonly Action<SpriteRenderer, NativeArray<byte>> s_SetDeformableBuffer = ResolveSetDeformableBuffer();
        private static readonly Action<SpriteRenderer, Bounds> s_SetLocalAABB = ResolveSetLocalAABB();
        private static readonly Func<bool> s_IsGpuSkinningEnabled = ResolveIsGpuSkinningEnabled();

        private static Action<SpriteRenderer, NativeArray<byte>> ResolveSetDeformableBuffer()
        {
            const BindingFlags flags = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
            MethodInfo mi = typeof(SpriteRendererDataAccessExtensions).GetMethod(
                "SetDeformableBuffer",
                flags,
                null,
                new[] { typeof(SpriteRenderer), typeof(NativeArray<byte>) },
                null);
            if (mi != null)
                return (Action<SpriteRenderer, NativeArray<byte>>)Delegate.CreateDelegate(
                    typeof(Action<SpriteRenderer, NativeArray<byte>>), mi);
            return null;
        }

        private static Action<SpriteRenderer, Bounds> ResolveSetLocalAABB()
        {
            const BindingFlags flags = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
            MethodInfo mi = typeof(SpriteRendererDataAccessExtensions).GetMethod(
                "SetLocalAABB",
                flags,
                null,
                new[] { typeof(SpriteRenderer), typeof(Bounds) },
                null);
            if (mi != null)
                return (Action<SpriteRenderer, Bounds>)Delegate.CreateDelegate(
                    typeof(Action<SpriteRenderer, Bounds>), mi);
            return null;
        }

        private static Func<bool> ResolveIsGpuSkinningEnabled()
        {
            const BindingFlags flags = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
            MethodInfo mi = typeof(SpriteRendererDataAccessExtensions).GetMethod(
                "IsGPUSkinningEnabled",
                flags,
                null,
                Type.EmptyTypes,
                null);
            if (mi != null)
                return (Func<bool>)Delegate.CreateDelegate(typeof(Func<bool>), mi);
            return null;
        }

        public static void SetDeformableBuffer(SpriteRenderer sr, NativeArray<byte> buffer)
        {
            s_SetDeformableBuffer?.Invoke(sr, buffer);
        }

        public static void SetLocalAABB(SpriteRenderer sr, Bounds bounds)
        {
            s_SetLocalAABB?.Invoke(sr, bounds);
        }

        public static bool IsGPUSkinningEnabled()
        {
            return s_IsGpuSkinningEnabled != null && s_IsGpuSkinningEnabled();
        }
    }

    internal static class SpriteSkinUtility
    {
        public static bool IsUsingGpuDeformation()
        {
            return SpriteRendererBridge.IsGPUSkinningEnabled();
        }

        public static Bounds CalculateSpriteSkinBounds(NativeSlice<Vector3> deformablePositions)
        {
            if (deformablePositions.Length == 0)
                return new Bounds(Vector3.zero, Vector3.zero);

            Vector3 min = deformablePositions[0];
            Vector3 max = min;
            for (int i = 1; i < deformablePositions.Length; i++)
            {
                Vector3 p = deformablePositions[i];
                if (p.x < min.x) min.x = p.x;
                if (p.y < min.y) min.y = p.y;
                if (p.z < min.z) min.z = p.z;
                if (p.x > max.x) max.x = p.x;
                if (p.y > max.y) max.y = p.y;
                if (p.z > max.z) max.z = p.z;
            }
            return new Bounds((min + max) * 0.5f, max - min);
        }

        public static int GetVertexStreamSize(Sprite sprite)
        {
            if (sprite == null)
                return 0;
            int size = 12;
            if (sprite.HasVertexAttribute(VertexAttribute.Normal)) size += 12;
            if (sprite.HasVertexAttribute(VertexAttribute.Tangent)) size += 16;
            return size;
        }
    }
}
