#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using Unity.Collections;
using UnityEditor.AssetImporters;
using UnityEditor.U2D.Aseprite.Common;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.U2D;

namespace UnityEditor.U2D.Aseprite
{
    internal static class TextureGeneration
    {
        public static TextureGenerationOutput Generate(
            AssetImportContext ctx,
            NativeArray<Color32> atlasBuffer,
            int atlasWidth,
            int atlasHeight,
            TextureImporterSettings importerSettings,
            TextureImporterPlatformSettings platformSettings,
            List<SpriteMetaData> spriteMetaData,
            string spritePackingTag,
            SecondarySpriteTexture[] secondaryTextures,
            bool generatePhysicsShape)
        {
            SpriteImportData[] spriteImportData = BuildSpriteImportData(
                importerSettings,
                spriteMetaData,
                atlasWidth,
                atlasHeight);

            var output = TextureGeneratorHelper.GenerateTextureSprite(
                atlasBuffer,
                atlasWidth,
                atlasHeight,
                importerSettings,
                platformSettings,
                spriteImportData,
                ctx != null ? ctx.assetPath : string.Empty,
                spritePackingTag,
                secondaryTextures,
                enablePostProcessor: false);

            if (output.sprites != null && output.sprites.Length > 0)
                ApplySpriteOverrides(output.sprites, spriteMetaData, generatePhysicsShape);

            return output;
        }

        private static SpriteImportData[] BuildSpriteImportData(
            TextureImporterSettings importerSettings,
            List<SpriteMetaData> spriteMetaData,
            int atlasWidth,
            int atlasHeight)
        {
            if (importerSettings.textureType != TextureImporterType.Sprite)
                return Array.Empty<SpriteImportData>();

            if (spriteMetaData == null || spriteMetaData.Count == 0)
                return Array.Empty<SpriteImportData>();

            bool isSingle = (SpriteImportMode)importerSettings.spriteMode == SpriteImportMode.Single;
            int count = isSingle ? 1 : spriteMetaData.Count;
            var result = new SpriteImportData[count];

            for (int i = 0; i < count; i++)
            {
                SpriteMetaData meta = spriteMetaData[i];
                if (meta == null)
                    continue;

                Rect rect = isSingle ? new Rect(0, 0, atlasWidth, atlasHeight) : meta.rect;
                var data = new SpriteImportData
                {
                    name = meta.name ?? string.Empty,
                    rect = rect,
                    alignment = meta.alignment,
                    pivot = meta.pivot,
                    border = meta.border,
                    tessellationDetail = meta.tessellationDetail,
                    spriteID = !meta.spriteID.Empty() ? meta.spriteID.ToString() : GUID.Generate().ToString()
                };

                if (meta.spriteOutline != null && meta.spriteOutline.Count > 0)
                {
                    var outlines = new List<Vector2[]>(meta.spriteOutline.Count);
                    for (int o = 0; o < meta.spriteOutline.Count; o++)
                    {
                        if (meta.spriteOutline[o]?.outline != null && meta.spriteOutline[o].outline.Length >= 3)
                            outlines.Add(meta.spriteOutline[o].outline);
                    }
                    if (outlines.Count > 0)
                        data.outline = outlines;
                }

                result[i] = data;
            }

            return result;
        }

        private static void ApplySpriteOverrides(
            Sprite[] sprites,
            List<SpriteMetaData> spriteMetaData,
            bool generatePhysicsShape)
        {
            Dictionary<GUID, SpriteMetaData> metaById = null;
            if (spriteMetaData != null && spriteMetaData.Count > 0)
            {
                metaById = new Dictionary<GUID, SpriteMetaData>(spriteMetaData.Count);
                for (int i = 0; i < spriteMetaData.Count; i++)
                {
                    var m = spriteMetaData[i];
                    if (m != null && !m.spriteID.Empty())
                        metaById[m.spriteID] = m;
                }
            }

            for (int i = 0; i < sprites.Length; i++)
            {
                Sprite sprite = sprites[i];
                if (sprite == null)
                    continue;

                SpriteMetaData meta = null;
                if (metaById != null)
                {
                    GUID sid = sprite.GetSpriteID();
                    if (!sid.Empty())
                        metaById.TryGetValue(sid, out meta);
                }

                ApplySpriteBonesAndMesh(sprite, meta);
                ApplySpritePhysicsShape(sprite, meta, generatePhysicsShape);
            }
        }

        private static void ApplySpriteBonesAndMesh(Sprite sprite, SpriteMetaData meta)
        {
            if (meta == null)
                return;

            float ppu = sprite.pixelsPerUnit > 0f ? sprite.pixelsPerUnit : 100f;
            float invPpu = 1f / ppu;
            Vector2 pivot = sprite.pivot;

            bool hasBones = meta.spriteBone != null && meta.spriteBone.Count > 0;
            if (hasBones)
            {
                int boneCount = meta.spriteBone.Count;
                var bones = new SpriteBone[boneCount];
                var worldMatrices = new Matrix4x4[boneCount];
                var computed = new bool[boneCount];

                for (int b = 0; b < boneCount; b++)
                {
                    SpriteBone srcBone = meta.spriteBone[b];
                    Vector3 localPos = srcBone.parentId == -1
                        ? new Vector3((srcBone.position.x - pivot.x) * invPpu, (srcBone.position.y - pivot.y) * invPpu, srcBone.position.z)
                        : new Vector3(srcBone.position.x * invPpu, srcBone.position.y * invPpu, srcBone.position.z);
                    bones[b] = new SpriteBone
                    {
                        name = srcBone.name,
                        guid = srcBone.guid,
                        position = localPos,
                        rotation = srcBone.rotation,
                        length = srcBone.length * invPpu,
                        parentId = srcBone.parentId,
                        color = srcBone.color
                    };
                }

                var bindPoses = new NativeArray<Matrix4x4>(boneCount, Allocator.Temp);
                try
                {
                    for (int b = 0; b < boneCount; b++)
                    {
                        Matrix4x4 world = ComputeBoneWorldMatrix(b, bones, worldMatrices, computed, 0);
                        bindPoses[b] = world.inverse;
                    }
                    sprite.SetBones(bones);
                    sprite.SetBindPoses(bindPoses);
                }
                finally
                {
                    bindPoses.Dispose();
                }
            }

            if (meta.vertices != null && meta.vertices.Count >= 3 && meta.indices != null && meta.indices.Length >= 3)
            {
                int vCount = meta.vertices.Count;
                int iCount = meta.indices.Length;

                NativeArray<Vector3> positions = default;
                NativeArray<BoneWeight> weights = default;
                NativeArray<ushort> indices = default;
                try
                {
                    positions = new NativeArray<Vector3>(vCount, Allocator.Temp);
                    if (hasBones)
                        weights = new NativeArray<BoneWeight>(vCount, Allocator.Temp);
                    indices = new NativeArray<ushort>(iCount, Allocator.Temp);

                    for (int v = 0; v < vCount; v++)
                    {
                        var vm = meta.vertices[v];
                        positions[v] = new Vector3((vm.position.x - pivot.x) * invPpu, (vm.position.y - pivot.y) * invPpu, 0f);
                        if (hasBones)
                            weights[v] = vm.boneWeight;
                    }
                    for (int idx = 0; idx < iCount; idx++)
                        indices[idx] = (ushort)Mathf.Clamp(meta.indices[idx], 0, vCount - 1);

                    sprite.SetVertexCount(vCount);
                    sprite.SetVertexAttribute(VertexAttribute.Position, positions);
                    if (hasBones)
                        sprite.SetVertexAttribute(VertexAttribute.BlendWeight, weights);
                    sprite.SetIndices(indices);
                }
                finally
                {
                    if (positions.IsCreated)
                        positions.Dispose();
                    if (weights.IsCreated)
                        weights.Dispose();
                    if (indices.IsCreated)
                        indices.Dispose();
                }
            }
        }

        private static Matrix4x4 ComputeBoneWorldMatrix(
            int index,
            SpriteBone[] bones,
            Matrix4x4[] cache,
            bool[] computed,
            int depth)
        {
            if (computed[index])
                return cache[index];

            SpriteBone bone = bones[index];
            Quaternion rot = bone.rotation;
            if (rot.x == 0f && rot.y == 0f && rot.z == 0f && rot.w == 0f)
                rot = Quaternion.identity;

            Matrix4x4 local = Matrix4x4.TRS(bone.position, rot, Vector3.one);
            Matrix4x4 world = local;
            if (bone.parentId >= 0 && bone.parentId < bones.Length && bone.parentId != index && depth < bones.Length)
                world = ComputeBoneWorldMatrix(bone.parentId, bones, cache, computed, depth + 1) * local;

            cache[index] = world;
            computed[index] = true;
            return world;
        }

        private static void ApplySpritePhysicsShape(
            Sprite sprite,
            SpriteMetaData meta,
            bool generatePhysicsShape)
        {
            // Sprite.OverridePhysicsShape expects points in sprite-rect pixel space [0..rect.width, 0..rect.height]
            // and internally converts each point via (p - sprite.pivot) / sprite.pixelsPerUnit.
            Vector2 rectHalfSize = sprite.rect.size * 0.5f;

            if (meta != null && meta.spritePhysicsOutline != null && meta.spritePhysicsOutline.Count > 0)
            {
                var customPaths = new List<Vector2[]>(meta.spritePhysicsOutline.Count);
                for (int p = 0; p < meta.spritePhysicsOutline.Count; p++)
                {
                    Vector2[] src = meta.spritePhysicsOutline[p]?.outline;
                    if (src == null || src.Length < 3)
                        continue;

                    // ISpritePhysicsOutlineDataProvider stores coordinates relative to sprite rect center
                    var rectSpace = new Vector2[src.Length];
                    for (int k = 0; k < src.Length; k++)
                        rectSpace[k] = src[k] + rectHalfSize;
                    customPaths.Add(rectSpace);
                }
                if (customPaths.Count > 0)
                {
                    sprite.OverridePhysicsShape(customPaths);
                    return;
                }
            }

            if (generatePhysicsShape)
            {
                // GenerateOutlineFromSprite returns points in world units relative to sprite.pivot;
                // convert back to sprite-rect pixel space before passing to OverridePhysicsShape.
                InternalEditorBridge.GenerateOutlineFromSprite(sprite, 0.25f, 200, true, out Vector2[][] traced);
                if (traced != null && traced.Length > 0)
                {
                    float ppu = sprite.pixelsPerUnit > 0f ? sprite.pixelsPerUnit : 100f;
                    Vector2 pivot = sprite.pivot;
                    var rectPaths = new List<Vector2[]>(traced.Length);
                    for (int p = 0; p < traced.Length; p++)
                    {
                        Vector2[] src = traced[p];
                        if (src == null || src.Length < 3)
                            continue;
                        var rectSpace = new Vector2[src.Length];
                        for (int k = 0; k < src.Length; k++)
                            rectSpace[k] = src[k] * ppu + pivot;
                        rectPaths.Add(rectSpace);
                    }
                    if (rectPaths.Count > 0)
                    {
                        sprite.OverridePhysicsShape(rectPaths);
                        return;
                    }
                }

                // Fallback full-rect quad in sprite-rect pixel space [0..w, 0..h]
                float w = sprite.rect.width;
                float h = sprite.rect.height;
                if (w > 0f && h > 0f)
                {
                    sprite.OverridePhysicsShape(new[]
                    {
                        new[]
                        {
                            new Vector2(0f, 0f),
                            new Vector2(w, 0f),
                            new Vector2(w, h),
                            new Vector2(0f, h)
                        }
                    });
                }
            }
        }
    }
}
#endif
