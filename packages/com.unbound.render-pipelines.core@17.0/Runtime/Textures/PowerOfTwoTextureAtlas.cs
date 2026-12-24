// Clean-room PowerOfTwoTextureAtlas implementation with mip-padding and relayout support.
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Experimental.Rendering;

namespace UnityEngine.Rendering
{
    public partial class PowerOfTwoTextureAtlas : Texture2DAtlas
    {
        private readonly int m_MipPadding;
        private readonly Dictionary<int, Vector2> m_RequestedTextures = new Dictionary<int, Vector2>();

        public int mipPadding => m_MipPadding;

        public PowerOfTwoTextureAtlas(int size, int mipPadding, GraphicsFormat format, FilterMode filterMode = FilterMode.Point, string name = "", bool useMipMap = true)
            : base(Mathf.NextPowerOfTwo(Math.Max(1, size)), Mathf.NextPowerOfTwo(Math.Max(1, size)), format, filterMode, powerOfTwoPadding: true, name: name, useMipMap: useMipMap)
        {
            m_MipPadding = Math.Max(0, mipPadding);
        }

        private int GetTexturePadding() => (int)Math.Pow(2.0, m_MipPadding) * 2;

        public Vector4 GetPayloadScaleOffset(Texture texture, in Vector4 scaleOffset)
        {
            if (texture == null)
                return scaleOffset;
            int pad = GetTexturePadding();
            Vector2 texSize = new Vector2(texture.width, texture.height);
            Vector2 padSize = new Vector2(pad, pad);
            return GetPayloadScaleOffset(in texSize, in padSize, in scaleOffset);
        }

        public static Vector4 GetPayloadScaleOffset(in Vector2 textureSize, in Vector2 paddingSize, in Vector4 scaleOffset)
        {
            Vector2 subTexScale = new Vector2(scaleOffset.x, scaleOffset.y);
            Vector2 subTexOffset = new Vector2(scaleOffset.z, scaleOffset.w);
            Vector2 totalSize = textureSize + paddingSize;
            Vector2 sizePadding = new Vector2(
                totalSize.x > 0f ? textureSize.x / totalSize.x : 1f,
                totalSize.y > 0f ? textureSize.y / totalSize.y : 1f);
            Vector2 offsetPadding = (Vector2.one - sizePadding) * 0.5f;
            Vector2 finalScale = Vector2.Scale(subTexScale, sizePadding);
            Vector2 finalOffset = subTexOffset + Vector2.Scale(subTexScale, offsetPadding);
            return new Vector4(finalScale.x, finalScale.y, finalOffset.x, finalOffset.y);
        }

        public override bool AllocateTexture(CommandBuffer cmd, ref Vector4 scaleOffset, Texture texture, int width, int height, int overrideInstanceID = -1)
        {
            int pad = GetTexturePadding();
            int paddedW = Mathf.NextPowerOfTwo(Math.Max(1, width + pad));
            int paddedH = Mathf.NextPowerOfTwo(Math.Max(1, height + pad));
            int id = overrideInstanceID != -1 ? overrideInstanceID : GetTextureID(texture);
            bool ok = AllocateTextureWithoutBlit(id, paddedW, paddedH, ref scaleOffset);
            if (ok && texture != null && cmd != null)
                BlitTexture(cmd, scaleOffset, texture, new Vector4(1f, 1f, 0f, 0f), m_UseMipMaps, id);
            return ok;
        }

        public override void BlitTexture(CommandBuffer cmd, Vector4 scaleOffset, Texture texture, Vector4 sourceScaleOffset, bool blitMips = true, int overrideInstanceID = -1)
        {
            if (cmd == null || texture == null || m_AtlasTexture == null)
                return;
            int id = overrideInstanceID != -1 ? overrideInstanceID : GetTextureID(texture);
            int mipCount = (blitMips && m_UseMipMaps) ? Math.Min(GetTextureMipmapCount(texture.width, texture.height), texture.mipmapCount) : 1;
            int padPx = GetTexturePadding() / 2;
            for (int mip = 0; mip < mipCount; mip++)
            {
                cmd.SetRenderTarget(m_AtlasTexture, mip);
                Vector2 mipSize = new Vector2(Math.Max(1, texture.width >> mip), Math.Max(1, texture.height >> mip));
                Blitter.BlitQuadWithPadding(cmd, texture, mipSize, sourceScaleOffset, scaleOffset, mip, bilinear: true, paddingInPixels: padPx);
            }
            MarkGPUTextureValid(id, blitMips && m_UseMipMaps);
        }

        public void BlitTextureMultiply(CommandBuffer cmd, Vector4 scaleOffset, Texture texture, Vector4 sourceScaleOffset, bool blitMips = true, int overrideInstanceID = -1)
        {
            if (cmd == null || texture == null || m_AtlasTexture == null)
                return;
            int id = overrideInstanceID != -1 ? overrideInstanceID : GetTextureID(texture);
            int mipCount = (blitMips && m_UseMipMaps) ? Math.Min(GetTextureMipmapCount(texture.width, texture.height), texture.mipmapCount) : 1;
            int padPx = GetTexturePadding() / 2;
            for (int mip = 0; mip < mipCount; mip++)
            {
                cmd.SetRenderTarget(m_AtlasTexture, mip);
                Vector2 mipSize = new Vector2(Math.Max(1, texture.width >> mip), Math.Max(1, texture.height >> mip));
                Blitter.BlitQuadWithPaddingMultiply(cmd, texture, mipSize, sourceScaleOffset, scaleOffset, mip, bilinear: true, paddingInPixels: padPx);
            }
            MarkGPUTextureValid(id, blitMips && m_UseMipMaps);
        }

        public override void BlitOctahedralTexture(CommandBuffer cmd, Vector4 scaleOffset, Texture texture, Vector4 sourceScaleOffset, bool blitMips = true, int overrideInstanceID = -1)
        {
            if (cmd == null || texture == null || m_AtlasTexture == null)
                return;
            int id = overrideInstanceID != -1 ? overrideInstanceID : GetTextureID(texture);
            int mipCount = (blitMips && m_UseMipMaps) ? Math.Min(GetTextureMipmapCount(texture.width, texture.height), texture.mipmapCount) : 1;
            int padPx = GetTexturePadding() / 2;
            for (int mip = 0; mip < mipCount; mip++)
            {
                cmd.SetRenderTarget(m_AtlasTexture, mip);
                Vector2 mipSize = new Vector2(Math.Max(1, texture.width >> mip), Math.Max(1, texture.height >> mip));
                Blitter.BlitOctahedralWithPadding(cmd, texture, mipSize, sourceScaleOffset, scaleOffset, mip, bilinear: true, paddingInPixels: padPx);
            }
            MarkGPUTextureValid(id, blitMips && m_UseMipMaps);
        }

        public void BlitOctahedralTextureMultiply(CommandBuffer cmd, Vector4 scaleOffset, Texture texture, Vector4 sourceScaleOffset, bool blitMips = true, int overrideInstanceID = -1)
        {
            if (cmd == null || texture == null || m_AtlasTexture == null)
                return;
            int id = overrideInstanceID != -1 ? overrideInstanceID : GetTextureID(texture);
            int mipCount = (blitMips && m_UseMipMaps) ? Math.Min(GetTextureMipmapCount(texture.width, texture.height), texture.mipmapCount) : 1;
            int padPx = GetTexturePadding() / 2;
            for (int mip = 0; mip < mipCount; mip++)
            {
                cmd.SetRenderTarget(m_AtlasTexture, mip);
                Vector2 mipSize = new Vector2(Math.Max(1, texture.width >> mip), Math.Max(1, texture.height >> mip));
                Blitter.BlitOctahedralWithPaddingMultiply(cmd, texture, mipSize, sourceScaleOffset, scaleOffset, mip, bilinear: true, paddingInPixels: padPx);
            }
            MarkGPUTextureValid(id, blitMips && m_UseMipMaps);
        }

        public void ResetRequestedTexture()
        {
            m_RequestedTextures.Clear();
        }

        public bool ReserveSpace(int id, int width, int height)
        {
            m_RequestedTextures[id] = new Vector2(Math.Max(1, width), Math.Max(1, height));
            Vector4 scaleOffset = default;
            return IsCached(out scaleOffset, id) || AllocateTextureWithoutBlit(id, Mathf.NextPowerOfTwo(width + GetTexturePadding()), Mathf.NextPowerOfTwo(height + GetTexturePadding()), ref scaleOffset);
        }

        public bool ReserveSpace(Texture texture)
        {
            return texture != null && ReserveSpace(GetTextureID(texture), texture.width, texture.height);
        }

        public bool ReserveSpace(Texture texture, int width, int height)
        {
            return texture != null && ReserveSpace(GetTextureID(texture), width, height);
        }

        public bool ReserveSpace(Texture textureA, Texture textureB, int width, int height)
        {
            return ReserveSpace(GetTextureID(textureA, textureB), width, height);
        }

        public bool RelayoutEntries()
        {
            if (m_RequestedTextures.Count == 0)
                return true;

            var entries = new List<(int id, Vector2 size)>(m_RequestedTextures.Count);
            foreach (var kv in m_RequestedTextures)
                entries.Add((kv.Key, kv.Value));
            entries.Sort((a, b) => (b.size.x * b.size.y).CompareTo(a.size.x * a.size.y));

            ResetAllocator();
            bool allFit = true;
            int pad = GetTexturePadding();
            for (int i = 0; i < entries.Count; i++)
            {
                int w = Mathf.NextPowerOfTwo(Math.Max(1, (int)entries[i].size.x + pad));
                int h = Mathf.NextPowerOfTwo(Math.Max(1, (int)entries[i].size.y + pad));
                Vector4 scaleOffset = default;
                if (!AllocateTextureWithoutBlit(entries[i].id, w, h, ref scaleOffset))
                    allFit = false;
            }
            return allFit;
        }

        public static long GetApproxCacheSizeInByte(int nbElement, int resolution, bool hasMipmap, GraphicsFormat format)
        {
            long bytesPerPixel = Math.Max(1L, (long)GraphicsFormatUtility.GetBlockSize(format));
            long texBytes = (long)resolution * resolution * bytesPerPixel;
            if (hasMipmap)
                texBytes = (texBytes * 4L) / 3L;
            return Math.Max(0L, (long)nbElement * texBytes);
        }

        public static int GetMaxCacheSizeForWeightInByte(int weight, bool hasMipmap, GraphicsFormat format)
        {
            long bytesPerPixel = Math.Max(1L, (long)GraphicsFormatUtility.GetBlockSize(format));
            double factor = hasMipmap ? 4.0 / 3.0 : 1.0;
            double maxPixels = Math.Max(1.0, weight / (bytesPerPixel * factor));
            int dim = (int)Math.Sqrt(maxPixels);
            int pot = 1;
            while ((pot << 1) <= dim && pot < 16384)
                pot <<= 1;
            return pot;
        }
    }
}
