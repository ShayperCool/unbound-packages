using System;
using System.Collections.Generic;
using Unity.Collections;
using UnityEditor;
using UnityEditor.U2D;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.U2D;
#if HAS_UNITY_2D_SPRITE
using UnityEditor.U2D.Sprites;
#endif

namespace UnityEditor.U2D.Animation
{
    internal class SpritePostProcess : AssetPostprocessor
    {
        public override int GetPostprocessOrder() => 1;

        private void OnPostprocessSprites(Texture2D texture, Sprite[] sprites)
        {
#if HAS_UNITY_2D_SPRITE
            if (sprites == null || sprites.Length == 0)
                return;

            AssetImporter importer = assetImporter;
            if (importer == null && !string.IsNullOrEmpty(assetPath))
                importer = AssetImporter.GetAtPath(assetPath);
            if (importer == null)
                return;

            var factories = new SpriteDataProviderFactories();
            factories.Init();
            ISpriteEditorDataProvider dataProvider = factories.GetSpriteEditorDataProviderFromObject(importer);
            if (dataProvider == null)
                return;

            dataProvider.InitSpriteEditorDataProvider();

            var boneProvider = dataProvider.GetDataProvider<ISpriteBoneDataProvider>();
            var meshProvider = dataProvider.GetDataProvider<ISpriteMeshDataProvider>();
            var characterProvider = dataProvider.GetDataProvider<ICharacterDataProvider>();
            var mainSkeletonProvider = dataProvider.GetDataProvider<IMainSkeletonDataProvider>();
            var textureProvider = dataProvider.GetDataProvider<ITextureDataProvider>();

            if (boneProvider == null && meshProvider == null && characterProvider == null)
                return;

            float scaleX = 1f;
            float scaleY = 1f;
            if (texture != null && textureProvider != null)
            {
                textureProvider.GetTextureActualWidthAndHeight(out int actualW, out int actualH);
                if (actualW > 0 && actualH > 0)
                {
                    scaleX = (float)texture.width / actualW;
                    scaleY = (float)texture.height / actualH;
                }
            }

            Dictionary<string, CharacterPart> characterPartsBySpriteId = null;
            SpriteBone[] characterBones = null;
            bool hasMainSkeleton = false;
            Vector3[] charWorldPosPx = null;
            Quaternion[] charWorldRot = null;

            if (characterProvider != null)
            {
                CharacterData charData = characterProvider.GetCharacterData();
                SpriteBone[] mainBones = null;
                if (mainSkeletonProvider != null)
                    mainBones = mainSkeletonProvider.GetMainSkeletonData().bones;

                hasMainSkeleton = mainBones != null && mainBones.Length > 0;
                characterBones = hasMainSkeleton ? mainBones : charData.bones;
                if (charData.parts != null && charData.parts.Length > 0)
                {
                    characterPartsBySpriteId = new Dictionary<string, CharacterPart>(charData.parts.Length, StringComparer.OrdinalIgnoreCase);
                    for (int i = 0; i < charData.parts.Length; i++)
                    {
                        string sid = charData.parts[i].spriteId;
                        if (!string.IsNullOrEmpty(sid))
                            characterPartsBySpriteId[sid] = charData.parts[i];
                    }
                }

                if (characterBones != null && characterBones.Length > 0)
                    ComputeBoneWorldPoses(characterBones, scaleX, scaleY, out charWorldPosPx, out charWorldRot);
            }

            for (int i = 0; i < sprites.Length; i++)
            {
                Sprite sprite = sprites[i];
                if (sprite == null)
                    continue;

                // Mapped parts of an external main skeleton must use its current bones.
                bool shared = hasMainSkeleton && characterPartsBySpriteId != null &&
                              characterPartsBySpriteId.TryGetValue(sprite.GetSpriteID().ToString(), out var mapped) &&
                              mapped.bones != null && mapped.bones.Length > 0;
                ProcessSingleSprite(
                    sprite,
                    scaleX,
                    scaleY,
                    shared ? null : boneProvider,
                    meshProvider,
                    characterPartsBySpriteId,
                    characterBones,
                    charWorldPosPx,
                    charWorldRot);
            }
#endif
        }

#if HAS_UNITY_2D_SPRITE
        private static void ProcessSingleSprite(
            Sprite sprite,
            float scaleX,
            float scaleY,
            ISpriteBoneDataProvider boneProvider,
            ISpriteMeshDataProvider meshProvider,
            Dictionary<string, CharacterPart> characterPartsBySpriteId,
            SpriteBone[] characterBones,
            Vector3[] charWorldPosPx,
            Quaternion[] charWorldRot)
        {
            GUID spriteId = sprite.GetSpriteID();
            string spriteIdStr = spriteId.ToString();
            float ppu = sprite.pixelsPerUnit > 0f ? sprite.pixelsPerUnit : 100f;
            Vector2 pivotPx = sprite.pivot;

            // A part can have its own authored bind pose even when it shares a character skeleton.
            SpriteBone[] runtimeBones = null;
            Matrix4x4[] bindPoses = null;

            CharacterPart part = default;
            bool hasCharPart = characterPartsBySpriteId != null &&
                               characterPartsBySpriteId.TryGetValue(spriteIdStr, out part);

            bool canUseCharacter = hasCharPart && characterBones != null && characterBones.Length > 0 &&
                                   part.bones != null && part.bones.Length > 0;
            var localBones = boneProvider?.GetBones(spriteId);
            if (localBones != null && localBones.Count > 0)
            {
                BuildSpriteSheetBones(localBones, scaleX, scaleY, pivotPx, ppu, out runtimeBones);
            }
            else if (canUseCharacter)
            {
                BuildCharacterPartBones(part, characterBones, charWorldPosPx,
                    charWorldRot, scaleX, scaleY, pivotPx, ppu, out runtimeBones);
            }

            if (runtimeBones != null)
            {
                bindPoses = new Matrix4x4[runtimeBones.Length];
                var state = new byte[runtimeBones.Length];
                for (int i = 0; i < runtimeBones.Length; i++)
                    ResolveBindPose(i, runtimeBones, bindPoses, state);
            }

            // Read custom mesh vertices and triangle indices
            var srcVertices = meshProvider?.GetVertices(spriteId);
            var srcIndices = meshProvider?.GetIndices(spriteId);

            bool hasValidMesh = srcVertices != null && srcVertices.Length >= 3 &&
                                srcIndices != null && srcIndices.Length >= 3;
            bool hasBones = runtimeBones != null && runtimeBones.Length > 0 &&
                            bindPoses != null && bindPoses.Length == runtimeBones.Length;

            if (!hasValidMesh && !hasBones)
                return;

            // Apply mesh geometry (positions + indices)
            if (hasValidMesh)
            {
                int vCount = srcVertices.Length;
                int iCount = srcIndices.Length;

                var positions = new NativeArray<Vector3>(vCount, Allocator.Temp);
                var indices = new NativeArray<ushort>(iCount, Allocator.Temp);
                try
                {
                    for (int v = 0; v < vCount; v++)
                    {
                        Vector2 p = srcVertices[v].position;
                        float x = (p.x * scaleX - pivotPx.x) / ppu;
                        float y = (p.y * scaleY - pivotPx.y) / ppu;
                        positions[v] = new Vector3(x, y, 0f);
                    }

                    bool indicesValid = true;
                    for (int idx = 0; idx < iCount; idx++)
                    {
                        int val = srcIndices[idx];
                        if (val < 0 || val >= vCount || val > ushort.MaxValue)
                        {
                            indicesValid = false;
                            break;
                        }
                        indices[idx] = (ushort)val;
                    }

                    if (indicesValid)
                    {
                        sprite.SetVertexCount(vCount);
                        sprite.SetVertexAttribute(VertexAttribute.Position, positions);
                        sprite.SetIndices(indices);
                    }
                }
                finally
                {
                    positions.Dispose();
                    indices.Dispose();
                }
            }

            // Apply bones, bind poses, bone weights, and skinning tangents
            if (hasBones)
            {
                int boneCount = runtimeBones.Length;
                sprite.SetBones(runtimeBones);

                var nativeBindPoses = new NativeArray<Matrix4x4>(bindPoses, Allocator.Temp);
                try
                {
                    sprite.SetBindPoses(nativeBindPoses);
                }
                finally
                {
                    nativeBindPoses.Dispose();
                }

                int vertexCount = sprite.GetVertexCount();
                if (vertexCount > 0)
                {
                    if (hasValidMesh && srcVertices.Length == vertexCount)
                    {
                        var weights = new NativeArray<BoneWeight>(vertexCount, Allocator.Temp);
                        try
                        {
                            for (int v = 0; v < vertexCount; v++)
                                weights[v] = SanitizeBoneWeight(srcVertices[v].boneWeight, boneCount);

                            sprite.SetVertexAttribute(VertexAttribute.BlendWeight, weights);
                        }
                        finally
                        {
                            weights.Dispose();
                        }
                    }

                    // Skinned sprites require a tangent stream for 2D normal-mapped lighting (URP 2D Sprite-Lit).
                    var tangents = new NativeArray<Vector4>(vertexCount, Allocator.Temp);
                    try
                    {
                        Vector4 defaultTangent = new Vector4(1f, 0f, 0f, -1f);
                        for (int v = 0; v < vertexCount; v++)
                            tangents[v] = defaultTangent;
                        sprite.SetVertexAttribute(VertexAttribute.Tangent, tangents);
                    }
                    finally
                    {
                        tangents.Dispose();
                    }
                }
            }
        }

        private static BoneWeight SanitizeBoneWeight(BoneWeight bw, int boneCount)
        {
            if (!float.IsFinite(bw.weight0) || bw.weight0 < 0f || bw.boneIndex0 < 0 || bw.boneIndex0 >= boneCount)
            {
                bw.weight0 = 0f;
                bw.boneIndex0 = 0;
            }
            if (!float.IsFinite(bw.weight1) || bw.weight1 < 0f || bw.boneIndex1 < 0 || bw.boneIndex1 >= boneCount)
            {
                bw.weight1 = 0f;
                bw.boneIndex1 = 0;
            }
            if (!float.IsFinite(bw.weight2) || bw.weight2 < 0f || bw.boneIndex2 < 0 || bw.boneIndex2 >= boneCount)
            {
                bw.weight2 = 0f;
                bw.boneIndex2 = 0;
            }
            if (!float.IsFinite(bw.weight3) || bw.weight3 < 0f || bw.boneIndex3 < 0 || bw.boneIndex3 >= boneCount)
            {
                bw.weight3 = 0f;
                bw.boneIndex3 = 0;
            }
            return bw;
        }

        private static void ComputeBoneWorldPoses(
            SpriteBone[] bones,
            float scaleX,
            float scaleY,
            out Vector3[] worldPosPx,
            out Quaternion[] worldRot)
        {
            int count = bones.Length;
            worldPosPx = new Vector3[count];
            worldRot = new Quaternion[count];
            var state = new byte[count]; // 0 = unvisited, 1 = visiting, 2 = done

            for (int i = 0; i < count; i++)
                ResolveBoneWorldPose(i, bones, scaleX, scaleY, worldPosPx, worldRot, state);
        }

        private static void ResolveBoneWorldPose(
            int idx,
            SpriteBone[] bones,
            float scaleX,
            float scaleY,
            Vector3[] worldPosPx,
            Quaternion[] worldRot,
            byte[] state)
        {
            if (state[idx] == 2)
                return;
            if (state[idx] == 1)
            {
                // Cycle guard (2D sprite bones lie in the XY plane; Z is editor depth only)
                SpriteBone b = bones[idx];
                worldPosPx[idx] = new Vector3(b.position.x * scaleX, b.position.y * scaleY, 0f);
                worldRot[idx] = b.rotation;
                return;
            }

            state[idx] = 1;
            SpriteBone bone = bones[idx];
            Vector3 localPos = new Vector3(bone.position.x * scaleX, bone.position.y * scaleY, 0f);
            Quaternion localRot = bone.rotation;

            int parent = bone.parentId;
            if (parent >= 0 && parent < bones.Length && parent != idx)
            {
                ResolveBoneWorldPose(parent, bones, scaleX, scaleY, worldPosPx, worldRot, state);
                worldPosPx[idx] = worldPosPx[parent] + worldRot[parent] * localPos;
                worldRot[idx] = worldRot[parent] * localRot;
            }
            else
            {
                worldPosPx[idx] = localPos;
                worldRot[idx] = localRot;
            }

            state[idx] = 2;
        }

        private static void BuildCharacterPartBones(
            CharacterPart part,
            SpriteBone[] characterBones,
            Vector3[] charWorldPosPx,
            Quaternion[] charWorldRot,
            float scaleX,
            float scaleY,
            Vector2 pivotPx,
            float ppu,
            out SpriteBone[] runtimeBones)
        {
            int partBoneCount = part.bones.Length;
            var charToLocal = new Dictionary<int, int>(partBoneCount);
            for (int i = 0; i < partBoneCount; i++)
            {
                int charIdx = part.bones[i];
                if (charIdx >= 0 && charIdx < characterBones.Length && !charToLocal.ContainsKey(charIdx))
                    charToLocal[charIdx] = i;
            }

            Vector3 spriteOriginInCharPx = new Vector3(
                part.spritePosition.x * scaleX + pivotPx.x,
                part.spritePosition.y * scaleY + pivotPx.y,
                0f);

            runtimeBones = new SpriteBone[partBoneCount];

            for (int i = 0; i < partBoneCount; i++)
            {
                int charIdx = part.bones[i];
                if (charIdx < 0 || charIdx >= characterBones.Length)
                {
                    runtimeBones[i] = new SpriteBone
                    {
                        name = string.Empty,
                        guid = string.Empty,
                        parentId = -1,
                        position = Vector3.zero,
                        rotation = Quaternion.identity,
                        length = 0f
                    };
                    continue;
                }

                SpriteBone src = characterBones[charIdx];
                Vector3 boneInSpriteUnits = (charWorldPosPx[charIdx] - spriteOriginInCharPx) / ppu;
                boneInSpriteUnits.z = 0f;
                Quaternion rotInSprite = charWorldRot[charIdx];

                int localParent = (src.parentId >= 0 && charToLocal.TryGetValue(src.parentId, out int lp)) ? lp : -1;
                SpriteBone rb = src;
                rb.parentId = localParent;
                rb.length = src.length * scaleX / ppu;
                if (localParent >= 0)
                {
                    rb.position = new Vector3(src.position.x * scaleX / ppu, src.position.y * scaleY / ppu, 0f);
                    rb.rotation = src.rotation;
                }
                else
                {
                    rb.position = boneInSpriteUnits;
                    rb.rotation = rotInSprite;
                }
                runtimeBones[i] = rb;
            }
        }

        private static void BuildSpriteSheetBones(
            List<SpriteBone> sheetBones,
            float scaleX,
            float scaleY,
            Vector2 pivotPx,
            float ppu,
            out SpriteBone[] runtimeBones)
        {
            int count = sheetBones.Count;
            runtimeBones = new SpriteBone[count];
            for (int i = 0; i < count; i++)
            {
                SpriteBone bone = sheetBones[i];
                bool root = (uint)bone.parentId >= (uint)count;
                if (root)
                    bone.parentId = -1;
                bone.position = new Vector3(
                    (bone.position.x * scaleX - (root ? pivotPx.x : 0f)) / ppu,
                    (bone.position.y * scaleY - (root ? pivotPx.y : 0f)) / ppu, 0f);
                bone.length = bone.length * scaleX / ppu;
                runtimeBones[i] = bone;
            }
        }

        private static void ResolveBindPose(int index, SpriteBone[] bones, Matrix4x4[] poses, byte[] state)
        {
            if (state[index] == 2)
                return;

            state[index] = 1;
            SpriteBone bone = bones[index];
            Vector3 position = bone.position;
            Quaternion rotation = bone.rotation;
            int parent = bone.parentId;
            if (parent >= 0 && state[parent] != 1)
            {
                ResolveBindPose(parent, bones, poses, state);
                // Children inherit the frame represented by the stored parent bind pose.
                Matrix4x4 parentFrame = poses[parent].inverse;
                position = parentFrame.MultiplyPoint3x4(position);
                rotation = parentFrame.rotation * rotation;
            }

            // Inverse of a rigid transform: transpose the basis, then translate in that basis.
            Matrix4x4 inverse = Matrix4x4.Rotate(rotation).transpose;
            Vector3 offset = inverse.MultiplyVector(-position);
            inverse.SetColumn(3, new Vector4(offset.x, offset.y, offset.z, 1f));
            poses[index] = inverse;
            state[index] = 2;
        }
#endif
    }
}
