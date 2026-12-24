// Clean-room Texture2DAtlas implementation with dynamic 2D rectangle packing and RTHandle backing.
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Experimental.Rendering;

namespace UnityEngine.Rendering
{
    public partial class Texture2DAtlas
    {
        protected const int kGPUTexInvalid = 0;
        protected const int kGPUTexValidMip0 = 1;
        protected const int kGPUTexValidMipAll = 2;

        protected RTHandle m_AtlasTexture;
        protected int m_Width;
        protected int m_Height;
        protected GraphicsFormat m_Format;
        protected bool m_UseMipMaps;
        private bool m_IsAtlasTextureOwner;
        private readonly Dictionary<int, (Vector4 scaleOffset, Vector2Int size)> m_AllocationCache = new Dictionary<int, (Vector4, Vector2Int)>();
        private readonly Dictionary<int, int> m_IsGPUTextureUpToDate = new Dictionary<int, int>();
        private readonly Dictionary<int, int> m_TextureHashes = new Dictionary<int, int>();

        // Simple 2D skyline/shelf packer node list (origin x, y, width, height)
        private readonly List<RectInt> m_FreeRects = new List<RectInt>();

        public static int maxMipLevelPadding => 10;

        public RTHandle AtlasTexture => m_AtlasTexture;

        public Texture2DAtlas(int width, int height, GraphicsFormat format, FilterMode filterMode = FilterMode.Point, bool powerOfTwoPadding = false, string name = "", bool useMipMap = true)
        {
            m_Width = Math.Max(1, width);
            m_Height = Math.Max(1, height);
            m_Format = format == GraphicsFormat.None ? GraphicsFormat.R8G8B8A8_UNorm : format;
            m_UseMipMaps = useMipMap;
            m_IsAtlasTextureOwner = true;

            m_AtlasTexture = RTHandles.Alloc(
                m_Width,
                m_Height,
                colorFormat: m_Format,
                filterMode: filterMode,
                wrapMode: TextureWrapMode.Clamp,
                useMipMap: m_UseMipMaps,
                autoGenerateMips: false,
                name: string.IsNullOrEmpty(name) ? "Texture2DAtlas" : name);

            ResetAllocator();
        }

        public void Release()
        {
            ResetAllocator();
            if (m_IsAtlasTextureOwner && m_AtlasTexture != null)
            {
                RTHandles.Release(m_AtlasTexture);
                m_AtlasTexture = null;
            }
        }

        public void ResetAllocator()
        {
            m_AllocationCache.Clear();
            m_IsGPUTextureUpToDate.Clear();
            m_TextureHashes.Clear();
            m_FreeRects.Clear();
            m_FreeRects.Add(new RectInt(0, 0, m_Width, m_Height));
        }

        public void ClearTarget(CommandBuffer cmd)
        {
            if (cmd == null || m_AtlasTexture == null)
                return;
            int mipCount = m_UseMipMaps ? (int)Math.Log(Math.Max(m_Width, m_Height), 2.0) + 1 : 1;
            for (int mip = 0; mip < mipCount; mip++)
            {
                cmd.SetRenderTarget(m_AtlasTexture, mip);
                cmd.ClearRenderTarget(false, true, Color.clear);
            }
            m_IsGPUTextureUpToDate.Clear();
        }

        protected int GetTextureMipmapCount(int width, int height)
        {
            if (!m_UseMipMaps)
                return 1;
            int dim = Math.Max(1, Math.Max(width, height));
            return (int)Math.Floor(Math.Log(dim, 2.0)) + 1;
        }

        protected bool Is2D(Texture texture)
        {
            return texture != null && (texture.dimension == TextureDimension.Tex2D || texture.dimension == TextureDimension.Tex2DArray);
        }

        protected bool IsSingleChannelBlit(Texture source, Texture destination)
        {
            if (source == null || destination == null)
                return false;
            uint srcCh = GraphicsFormatUtility.GetComponentCount(source.graphicsFormat);
            uint dstCh = GraphicsFormatUtility.GetComponentCount(destination.graphicsFormat);
            return srcCh == 1 && dstCh > 1;
        }

        private bool TryAllocateRect(int width, int height, out Vector4 scaleOffset)
        {
            int bestIdx = -1;
            int bestShortSide = int.MaxValue;
            int bestArea = int.MaxValue;
            for (int i = 0; i < m_FreeRects.Count; i++)
            {
                var r = m_FreeRects[i];
                if (r.width >= width && r.height >= height)
                {
                    int leftover = Math.Min(r.width - width, r.height - height);
                    int area = r.width * r.height;
                    if (leftover < bestShortSide || (leftover == bestShortSide && area < bestArea))
                    {
                        bestShortSide = leftover;
                        bestArea = area;
                        bestIdx = i;
                    }
                }
            }

            if (bestIdx < 0)
            {
                scaleOffset = Vector4.zero;
                return false;
            }

            var chosen = m_FreeRects[bestIdx];
            m_FreeRects.RemoveAt(bestIdx);

            int remW = chosen.width - width;
            int remH = chosen.height - height;
            if (remW > 0 && remH > 0)
            {
                if (remW >= remH)
                {
                    m_FreeRects.Add(new RectInt(chosen.x + width, chosen.y, remW, chosen.height));
                    m_FreeRects.Add(new RectInt(chosen.x, chosen.y + height, width, remH));
                }
                else
                {
                    m_FreeRects.Add(new RectInt(chosen.x, chosen.y + height, chosen.width, remH));
                    m_FreeRects.Add(new RectInt(chosen.x + width, chosen.y, remW, height));
                }
            }
            else if (remW > 0)
            {
                m_FreeRects.Add(new RectInt(chosen.x + width, chosen.y, remW, chosen.height));
            }
            else if (remH > 0)
            {
                m_FreeRects.Add(new RectInt(chosen.x, chosen.y + height, chosen.width, remH));
            }

            float invW = 1.0f / m_Width;
            float invH = 1.0f / m_Height;
            scaleOffset = new Vector4(width * invW, height * invH, chosen.x * invW, chosen.y * invH);
            return true;
        }

        public int GetTextureID(Texture texture)
        {
            return texture != null ? texture.GetInstanceID() : 0;
        }

        public int GetTextureID(Texture textureA, Texture textureB)
        {
            int a = GetTextureID(textureA);
            int b = GetTextureID(textureB);
            return unchecked(a * 397 ^ b);
        }

        public bool IsCached(out Vector4 scaleOffset, int id)
        {
            if (m_AllocationCache.TryGetValue(id, out var entry))
            {
                scaleOffset = entry.scaleOffset;
                return true;
            }
            scaleOffset = Vector4.zero;
            return false;
        }

        public bool IsCached(out Vector4 scaleOffset, Texture texture) => IsCached(out scaleOffset, GetTextureID(texture));
        public bool IsCached(out Vector4 scaleOffset, Texture textureA, Texture textureB) => IsCached(out scaleOffset, GetTextureID(textureA, textureB));

        public virtual bool NeedsUpdate(int id, int updateCount, bool needMips = false)
        {
            if (!m_IsGPUTextureUpToDate.TryGetValue(id, out int state))
                return true;
            if (m_TextureHashes.TryGetValue(id, out int prevCount) && prevCount != updateCount)
                return true;
            return needMips ? state < kGPUTexValidMipAll : state < kGPUTexValidMip0;
        }

        public virtual bool NeedsUpdate(Texture texture, bool needMips = false)
        {
            if (texture == null)
                return false;
            return NeedsUpdate(GetTextureID(texture), (int)texture.updateCount, needMips);
        }

        public virtual bool NeedsUpdate(Texture textureA, Texture textureB, bool needMips = false)
        {
            int id = GetTextureID(textureA, textureB);
            int hash = unchecked(((int)(textureA != null ? textureA.updateCount : 0u)) * 397 ^ ((int)(textureB != null ? textureB.updateCount : 0u)));
            return NeedsUpdate(id, hash, needMips);
        }

        protected void MarkGPUTextureValid(int instanceId, bool mipAreValid = false)
        {
            m_IsGPUTextureUpToDate[instanceId] = mipAreValid ? kGPUTexValidMipAll : kGPUTexValidMip0;
        }

        protected void MarkGPUTextureInvalid(int instanceId)
        {
            m_IsGPUTextureUpToDate[instanceId] = kGPUTexInvalid;
        }

        public virtual bool AllocateTextureWithoutBlit(int instanceId, int width, int height, ref Vector4 scaleOffset)
        {
            if (m_AllocationCache.TryGetValue(instanceId, out var existing))
            {
                scaleOffset = existing.scaleOffset;
                return true;
            }
            if (!TryAllocateRect(Math.Max(1, width), Math.Max(1, height), out scaleOffset))
                return false;
            m_AllocationCache[instanceId] = (scaleOffset, new Vector2Int(width, height));
            m_IsGPUTextureUpToDate[instanceId] = kGPUTexInvalid;
            return true;
        }

        public bool AllocateTextureWithoutBlit(Texture texture, int width, int height, ref Vector4 scaleOffset)
            => AllocateTextureWithoutBlit(GetTextureID(texture), width, height, ref scaleOffset);

        public virtual bool AllocateTexture(CommandBuffer cmd, ref Vector4 scaleOffset, Texture texture, int width, int height, int overrideInstanceID = -1)
        {
            int id = overrideInstanceID != -1 ? overrideInstanceID : GetTextureID(texture);
            bool allocated = AllocateTextureWithoutBlit(id, width, height, ref scaleOffset);
            if (allocated && texture != null && cmd != null)
            {
                if (texture.dimension == TextureDimension.Cube)
                    BlitCubeTexture2D(cmd, scaleOffset, texture, m_UseMipMaps, id);
                else
                    BlitTexture(cmd, scaleOffset, texture, new Vector4(1f, 1f, 0f, 0f), m_UseMipMaps, id);
                m_TextureHashes[id] = (int)texture.updateCount;
            }
            return allocated;
        }

        public virtual bool AddTexture(CommandBuffer cmd, ref Vector4 scaleOffset, Texture texture)
        {
            if (texture == null)
                return false;
            if (IsCached(out scaleOffset, texture))
                return true;
            return AllocateTexture(cmd, ref scaleOffset, texture, texture.width, texture.height);
        }

        public virtual void BlitTexture(CommandBuffer cmd, Vector4 scaleOffset, Texture texture, Vector4 sourceScaleOffset, bool blitMips = true, int overrideInstanceID = -1)
        {
            if (cmd == null || texture == null || m_AtlasTexture == null)
                return;
            int id = overrideInstanceID != -1 ? overrideInstanceID : GetTextureID(texture);
            int mipCount = (blitMips && m_UseMipMaps) ? Math.Min(GetTextureMipmapCount(texture.width, texture.height), texture.mipmapCount) : 1;
            for (int mip = 0; mip < mipCount; mip++)
            {
                cmd.SetRenderTarget(m_AtlasTexture, mip);
                Blitter.BlitQuad(cmd, texture, sourceScaleOffset, scaleOffset, mip, bilinear: true);
            }
            MarkGPUTextureValid(id, blitMips && m_UseMipMaps);
        }

        public virtual void BlitOctahedralTexture(CommandBuffer cmd, Vector4 scaleOffset, Texture texture, Vector4 sourceScaleOffset, bool blitMips = true, int overrideInstanceID = -1)
        {
            BlitTexture(cmd, scaleOffset, texture, sourceScaleOffset, blitMips, overrideInstanceID);
        }

        public virtual void BlitCubeTexture2D(CommandBuffer cmd, Vector4 scaleOffset, Texture texture, bool blitMips = true, int overrideInstanceID = -1)
        {
            if (cmd == null || texture == null || m_AtlasTexture == null)
                return;
            int id = overrideInstanceID != -1 ? overrideInstanceID : GetTextureID(texture);
            int mipCount = (blitMips && m_UseMipMaps) ? Math.Min(GetTextureMipmapCount(texture.width, texture.height), texture.mipmapCount) : 1;
            for (int mip = 0; mip < mipCount; mip++)
            {
                cmd.SetRenderTarget(m_AtlasTexture, mip);
                Blitter.BlitCubeToOctahedral2DQuad(cmd, texture, scaleOffset, mip);
            }
            MarkGPUTextureValid(id, blitMips && m_UseMipMaps);
        }

        public virtual bool UpdateTexture(CommandBuffer cmd, Texture oldTexture, Texture newTexture, ref Vector4 scaleOffset, Vector4 sourceScaleOffset, bool updateIfNeeded = true, bool blitMips = true)
        {
            if (newTexture == null)
                return false;
            int oldId = GetTextureID(oldTexture);
            int newId = GetTextureID(newTexture);
            if (!IsCached(out scaleOffset, oldId))
                return AllocateTexture(cmd, ref scaleOffset, newTexture, newTexture.width, newTexture.height, newId);

            if (oldId != newId && m_AllocationCache.TryGetValue(oldId, out var entry))
            {
                m_AllocationCache.Remove(oldId);
                m_AllocationCache[newId] = entry;
            }

            if (!updateIfNeeded || NeedsUpdate(newTexture, blitMips))
            {
                BlitTexture(cmd, scaleOffset, newTexture, sourceScaleOffset, blitMips, newId);
                m_TextureHashes[newId] = (int)newTexture.updateCount;
            }
            return true;
        }

        public virtual bool UpdateTexture(CommandBuffer cmd, Texture texture, ref Vector4 scaleOffset, bool updateIfNeeded = true, bool blitMips = true)
        {
            return UpdateTexture(cmd, texture, texture, ref scaleOffset, new Vector4(1f, 1f, 0f, 0f), updateIfNeeded, blitMips);
        }
    }
}
