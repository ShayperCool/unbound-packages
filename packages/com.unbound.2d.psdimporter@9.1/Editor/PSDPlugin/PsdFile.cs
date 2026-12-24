#if UNITY_EDITOR
using System;
using System.Buffers;
using System.Buffers.Binary;
using System.Collections.Generic;
using System.IO;
using System.Text;
using Unity.Collections;
using Unity.Collections.LowLevel.Unsafe;
using UnityEngine;

namespace PhotoshopFile
{
    internal struct PsdChannelRecord
    {
        public short Id;
        public long DataLength;
        public long DataOffset;
    }

    internal struct PsdMaskRecord
    {
        public bool HasMask;
        public int Top;
        public int Left;
        public int Bottom;
        public int Right;
        public byte DefaultColor;
        public byte Flags;

        public bool HasRealMask;
        public int RealTop;
        public int RealLeft;
        public int RealBottom;
        public int RealRight;
        public byte RealDefaultColor;
        public byte RealFlags;

        public bool IsRelativeToLayer => (Flags & 0x01) != 0;
        public bool IsDisabled => (Flags & 0x02) != 0;
        public bool IsInverted => (Flags & 0x04) != 0;
        public int Width => SafeSpan(Left, Right);
        public int Height => SafeSpan(Top, Bottom);

        public bool RealIsRelativeToLayer => (RealFlags & 0x01) != 0;
        public bool RealIsDisabled => (RealFlags & 0x02) != 0;
        public bool RealIsInverted => (RealFlags & 0x04) != 0;
        public int RealWidth => SafeSpan(RealLeft, RealRight);
        public int RealHeight => SafeSpan(RealTop, RealBottom);

        internal static int SafeSpan(int start, int end)
        {
            long diff = (long)end - start;
            if (diff <= 0)
                return 0;
            if (diff > int.MaxValue)
                throw new PsdInvalidException($"PSD rectangle span exceeds Int32 range ({start}..{end}).");
            return (int)diff;
        }
    }

    internal enum PsdSectionDividerType
    {
        Other = 0,
        OpenFolder = 1,
        ClosedFolder = 2,
        BoundingSectionDivider = 3
    }

    internal sealed class PsdLayerRecord
    {
        public int Top;
        public int Left;
        public int Bottom;
        public int Right;
        public PsdChannelRecord[] Channels;
        public uint BlendModeKey = 0x6E6F726Du; // "norm"
        public byte Opacity = 255;
        public byte Clipping;
        public byte Flags;
        public PsdMaskRecord Mask;
        public string Name = string.Empty;
        public int LayerId;
        public bool HasLayerId;
        public bool HasSectionDivider;
        public PsdSectionDividerType SectionDividerType;

        public int Width => PsdMaskRecord.SafeSpan(Left, Right);
        public int Height => PsdMaskRecord.SafeSpan(Top, Bottom);
        public bool IsVisible => (Flags & 0x02) == 0;
    }

    internal sealed class PsdFile
    {
        private const uint k_Sig8BPS = 0x38425053u; // "8BPS"
        private const uint k_Sig8BIM = 0x3842494Du; // "8BIM"
        private const uint k_Sig8B64 = 0x38423634u; // "8B64"
        private const uint k_TagLuni = 0x6C756E69u; // "luni"
        private const uint k_TagLyid = 0x6C796964u; // "lyid"
        private const uint k_TagLsct = 0x6C736374u; // "lsct"
        private const uint k_TagLsdk = 0x6C73646Bu; // "lsdk"
        private const uint k_TagLr16 = 0x4C723136u; // "Lr16"
        private const uint k_TagLr32 = 0x4C723332u; // "Lr32"
        private const uint k_TagLayr = 0x4C617972u; // "Layr"
        private const uint k_TagLMsk = 0x4C4D736Bu; // "LMsk"
        private const uint k_TagMt16 = 0x4D743136u; // "Mt16"
        private const uint k_TagMt32 = 0x4D743332u; // "Mt32"
        private const uint k_TagMtrn = 0x4D74726Eu; // "Mtrn"
        private const uint k_TagAlph = 0x416C7068u; // "Alph"
        private const uint k_TagFMsk = 0x464D736Bu; // "FMsk"
        private const uint k_TagLnk2 = 0x6C6E6B32u; // "lnk2"
        private const uint k_TagFEid = 0x46456964u; // "FEid"
        private const uint k_TagFXid = 0x46586964u; // "FXid"
        private const uint k_TagPxSD = 0x50785344u; // "PxSD"

        public ushort Version { get; private set; }
        public bool IsPsb => Version == 2;
        public ushort ChannelCount { get; private set; }
        public int Height { get; private set; }
        public int Width { get; private set; }
        public ushort BitDepth { get; private set; }
        public PsdColorMode ColorMode { get; private set; }
        public byte[] ColorModeData { get; private set; }
        public bool MergedAlphaIsTransparency { get; private set; }
        public long ImageDataOffset { get; private set; }
        public List<PsdLayerRecord> RawLayers { get; } = new List<PsdLayerRecord>();

        public static PsdFile Parse(PsdBinaryReader reader)
        {
            if (reader == null)
                throw new ArgumentNullException(nameof(reader));

            var psd = new PsdFile();

            // 1. Header (26 bytes)
            uint sig = reader.ReadTagUInt32();
            if (sig != k_Sig8BPS)
                throw new PsdInvalidException("Invalid PSD/PSB signature (expected '8BPS').");

            psd.Version = reader.ReadUInt16();
            if (psd.Version != 1 && psd.Version != 2)
                throw new PsdInvalidException($"Unsupported PSD version: {psd.Version}.");

            reader.Skip(6); // reserved bytes

            psd.ChannelCount = reader.ReadUInt16();
            if (psd.ChannelCount < 1 || psd.ChannelCount > 56)
                throw new PsdInvalidException($"Invalid PSD channel count: {psd.ChannelCount}.");

            uint height = reader.ReadUInt32();
            uint width = reader.ReadUInt32();
            uint maxDim = psd.IsPsb ? 300000u : 30000u;
            if (width == 0 || height == 0 || width > maxDim || height > maxDim)
                throw new PsdInvalidException($"Invalid PSD dimensions: {width}x{height} (v{psd.Version}).");

            psd.Height = (int)height;
            psd.Width = (int)width;

            psd.BitDepth = reader.ReadUInt16();
            if (psd.BitDepth != 1 && psd.BitDepth != 8 && psd.BitDepth != 16 && psd.BitDepth != 32)
                throw new PsdInvalidException($"Unsupported PSD bit depth: {psd.BitDepth}.");

            psd.ColorMode = (PsdColorMode)reader.ReadUInt16();

            // 2. Color Mode Data Section
            uint colorModeLen = reader.ReadUInt32();
            if (colorModeLen > 0)
            {
                if (colorModeLen > reader.Length - reader.Position)
                    throw new PsdInvalidException("Color Mode Data section extends past end of file.");
                if (psd.ColorMode == PsdColorMode.Indexed)
                {
                    if (colorModeLen > int.MaxValue)
                        throw new PsdInvalidException($"Color Mode Data length {colorModeLen} exceeds maximum supported size.");
                    psd.ColorModeData = new byte[colorModeLen];
                    reader.ReadExactly(psd.ColorModeData, 0, (int)colorModeLen);
                }
                else
                {
                    reader.Skip(colorModeLen);
                }
            }

            // 3. Image Resources Section (skip safely by section length)
            uint imgResourcesLen = reader.ReadUInt32();
            if (imgResourcesLen > 0)
                reader.Skip(imgResourcesLen);

            // 4. Layer and Mask Information Section
            long layerAndMaskLen = reader.ReadLength(psd.IsPsb);
            if (layerAndMaskLen < 0 || layerAndMaskLen > reader.Length - reader.Position)
                throw new PsdInvalidException("Layer and Mask section extends past end of file.");
            long layerAndMaskEnd = reader.Position + layerAndMaskLen;

            if (layerAndMaskLen > 0)
            {
                ParseLayerAndMaskSection(reader, psd, layerAndMaskEnd);
                reader.Position = layerAndMaskEnd;
            }

            // 5. Image Data Section offset (used when RawLayers.Count == 0)
            psd.ImageDataOffset = reader.Position;

            return psd;
        }

        private static void ParseLayerAndMaskSection(PsdBinaryReader reader, PsdFile psd, long sectionEnd)
        {
            if (sectionEnd - reader.Position < (psd.IsPsb ? 8 : 4))
                return;

            long layerInfoLen = reader.ReadLength(psd.IsPsb);
            if (layerInfoLen < 0 || layerInfoLen > sectionEnd - reader.Position)
                throw new PsdInvalidException("Layer Info sub-section extends past Layer and Mask section.");
            long layerInfoEnd = reader.Position + layerInfoLen;

            if (layerInfoLen > 0)
            {
                ParseLayerInfoSubSection(reader, psd, layerInfoEnd);
                reader.Position = layerInfoEnd;
            }

            // Global Layer Mask Info
            if (sectionEnd - reader.Position >= 4)
            {
                uint globalMaskLen = reader.ReadUInt32();
                if (globalMaskLen <= sectionEnd - reader.Position)
                    reader.Skip(globalMaskLen);
                else
                    reader.Position = sectionEnd;
            }

            // Global Additional Layer Information (handles Lr16 / Lr32 / Layr for 16-bit & 32-bit files)
            while (sectionEnd - reader.Position >= 12)
            {
                long blockPos = reader.Position;
                uint sig = reader.ReadTagUInt32();
                if (sig != k_Sig8BIM && sig != k_Sig8B64)
                {
                    // Some files pad tagged blocks to 2-byte or 4-byte boundaries; try stepping 2 bytes once.
                    if (sectionEnd - blockPos >= 14)
                    {
                        reader.Position = blockPos + 2;
                        sig = reader.ReadTagUInt32();
                    }
                    if (sig != k_Sig8BIM && sig != k_Sig8B64)
                        break;
                }

                uint key = reader.ReadTagUInt32();
                bool is64 = psd.IsPsb && IsPsbLargeBlockKey(key);
                int lenBytes = is64 ? 8 : 4;
                if (sectionEnd - reader.Position < lenBytes)
                    break;

                long blockLen = reader.ReadLength(is64);
                long dataStart = reader.Position;
                if (blockLen < 0 || blockLen > sectionEnd - dataStart)
                    break;
                long nextPos = dataStart + blockLen;

                if (psd.RawLayers.Count == 0 && (key == k_TagLr16 || key == k_TagLr32 || key == k_TagLayr) && blockLen > 2)
                {
                    ParseLayerInfoSubSection(reader, psd, nextPos);
                }

                // Advance to next block (handle both 2-byte and 4-byte padding cleanly)
                long pad2 = (blockLen & 1L) != 0 ? 1L : 0L;
                long pad4 = (4L - (blockLen & 3L)) & 3L;
                long aligned2 = pad2 <= sectionEnd - nextPos ? nextPos + pad2 : sectionEnd;
                long aligned4 = pad4 <= sectionEnd - nextPos ? nextPos + pad4 : sectionEnd;
                if (sectionEnd - aligned2 >= 4)
                {
                    reader.Position = aligned2;
                    uint peek = reader.ReadTagUInt32();
                    if (peek == k_Sig8BIM || peek == k_Sig8B64)
                    {
                        reader.Position = aligned2;
                        continue;
                    }
                }
                reader.Position = aligned4;
            }
        }

        private static void ParseLayerInfoSubSection(PsdBinaryReader reader, PsdFile psd, long subSectionEnd)
        {
            if (subSectionEnd - reader.Position < 2)
                return;

            short rawCount = reader.ReadInt16();
            if (rawCount < 0)
                psd.MergedAlphaIsTransparency = true;

            int layerCount = Math.Abs((int)rawCount);
            if (layerCount == 0)
                return;

            psd.RawLayers.Capacity = Math.Max(psd.RawLayers.Capacity, layerCount);

            for (int i = 0; i < layerCount; i++)
            {
                var layer = new PsdLayerRecord
                {
                    Top = reader.ReadInt32(),
                    Left = reader.ReadInt32(),
                    Bottom = reader.ReadInt32(),
                    Right = reader.ReadInt32()
                };

                ushort chCount = reader.ReadUInt16();
                layer.Channels = new PsdChannelRecord[chCount];
                for (int c = 0; c < chCount; c++)
                {
                    layer.Channels[c] = new PsdChannelRecord
                    {
                        Id = reader.ReadInt16(),
                        DataLength = reader.ReadLength(psd.IsPsb)
                    };
                }

                uint blendSig = reader.ReadTagUInt32();
                if (blendSig != k_Sig8BIM)
                    throw new PsdInvalidException($"Invalid layer blend mode signature at layer {i}.");

                layer.BlendModeKey = reader.ReadTagUInt32();
                layer.Opacity = reader.ReadByte();
                layer.Clipping = reader.ReadByte();
                layer.Flags = reader.ReadByte();
                reader.ReadByte(); // filler

                uint extraLen = reader.ReadUInt32();
                if (extraLen > subSectionEnd - reader.Position)
                    throw new PsdInvalidException($"Layer {i} extra data extends past Layer Info section.");
                long extraEnd = reader.Position + extraLen;

                ParseLayerExtraData(reader, psd, layer, extraEnd);
                reader.Position = extraEnd;

                psd.RawLayers.Add(layer);
            }

            // Record channel data stream offsets (do not decompress yet)
            for (int i = 0; i < psd.RawLayers.Count; i++)
            {
                var channels = psd.RawLayers[i].Channels;
                for (int c = 0; c < channels.Length; c++)
                {
                    channels[c].DataOffset = reader.Position;
                    long skip = channels[c].DataLength;
                    if (skip < 0 || skip > subSectionEnd - reader.Position)
                        throw new PsdInvalidException($"Channel {channels[c].Id} on layer {i} extends past Layer Info section.");
                    reader.Skip(skip);
                }
            }
        }

        private static void ParseLayerExtraData(PsdBinaryReader reader, PsdFile psd, PsdLayerRecord layer, long extraEnd)
        {
            // 1. Layer Mask / Adjustment Layer Data
            if (extraEnd - reader.Position < 4)
                return;
            uint maskSize = reader.ReadUInt32();
            long maskStart = reader.Position;
            bool maskInBounds = maskSize <= extraEnd - maskStart;
            long maskEnd = maskInBounds ? maskStart + maskSize : extraEnd;
            if (maskSize >= 20 && maskInBounds)
            {
                var mask = new PsdMaskRecord
                {
                    HasMask = true,
                    Top = reader.ReadInt32(),
                    Left = reader.ReadInt32(),
                    Bottom = reader.ReadInt32(),
                    Right = reader.ReadInt32(),
                    DefaultColor = reader.ReadByte(),
                    Flags = reader.ReadByte()
                };

                bool hasParams = (mask.Flags & 0x10) != 0;
                if (maskSize >= 36 && (!hasParams || maskSize >= 38) && maskEnd - reader.Position >= 18)
                {
                    mask.HasRealMask = true;
                    mask.RealFlags = reader.ReadByte();
                    mask.RealDefaultColor = reader.ReadByte();
                    mask.RealTop = reader.ReadInt32();
                    mask.RealLeft = reader.ReadInt32();
                    mask.RealBottom = reader.ReadInt32();
                    mask.RealRight = reader.ReadInt32();
                }
                layer.Mask = mask;
            }
            reader.Position = maskEnd;

            // 2. Layer Blending Ranges
            if (extraEnd - reader.Position < 4)
                return;
            uint blendRangeLen = reader.ReadUInt32();
            reader.Position = blendRangeLen <= extraEnd - reader.Position
                ? reader.Position + blendRangeLen
                : extraEnd;

            // 3. Layer Name (Pascal string padded to 4-byte multiple)
            if (reader.Position >= extraEnd)
                return;
            layer.Name = reader.ReadPascalString(4);

            // 4. Additional Layer Information tagged blocks
            while (extraEnd - reader.Position >= 12)
            {
                uint sig = reader.ReadTagUInt32();
                if (sig != k_Sig8BIM && sig != k_Sig8B64)
                    break;

                uint key = reader.ReadTagUInt32();
                bool is64 = psd.IsPsb && IsPsbLargeBlockKey(key);
                int lenBytes = is64 ? 8 : 4;
                if (extraEnd - reader.Position < lenBytes)
                    break;

                long dataLen = reader.ReadLength(is64);
                long dataStart = reader.Position;
                if (dataLen < 0 || dataLen > extraEnd - dataStart)
                    break;
                long dataEnd = dataStart + dataLen;

                if (key == k_TagLuni && dataLen >= 4)
                {
                    string unicodeName = reader.ReadUnicodeString();
                    if (!string.IsNullOrEmpty(unicodeName))
                        layer.Name = unicodeName;
                }
                else if (key == k_TagLyid && dataLen >= 4)
                {
                    layer.LayerId = reader.ReadInt32();
                    layer.HasLayerId = true;
                }
                else if ((key == k_TagLsct || key == k_TagLsdk) && dataLen >= 4)
                {
                    int dividerType = reader.ReadInt32();
                    layer.HasSectionDivider = true;
                    layer.SectionDividerType = (PsdSectionDividerType)dividerType;
                }

                // Probe both 2-byte and 4-byte alignment for per-layer tagged blocks
                long pad2 = (dataLen & 1L) != 0 ? 1L : 0L;
                long pad4 = (4L - (dataLen & 3L)) & 3L;
                long aligned2 = pad2 <= extraEnd - dataEnd ? dataEnd + pad2 : extraEnd;
                long aligned4 = pad4 <= extraEnd - dataEnd ? dataEnd + pad4 : extraEnd;
                if (extraEnd - aligned2 >= 4)
                {
                    reader.Position = aligned2;
                    uint peek = reader.ReadTagUInt32();
                    if (peek == k_Sig8BIM || peek == k_Sig8B64)
                    {
                        reader.Position = aligned2;
                        continue;
                    }
                }
                reader.Position = aligned4;
            }
        }

        private static bool IsPsbLargeBlockKey(uint key)
        {
            return key == k_TagLMsk || key == k_TagLr16 || key == k_TagLr32 || key == k_TagLayr ||
                   key == k_TagMt16 || key == k_TagMt32 || key == k_TagMtrn || key == k_TagAlph ||
                   key == k_TagFMsk || key == k_TagLnk2 || key == k_TagFEid || key == k_TagFXid ||
                   key == k_TagPxSD;
        }

        public unsafe void DecodeLayerPixelsUnityBottomUp(
            PsdBinaryReader reader,
            PsdLayerRecord layer,
            NativeArray<Color32> dstUnityBottomUp)
        {
            int w = layer.Width;
            int h = layer.Height;
            if (w <= 0 || h <= 0 || !dstUnityBottomUp.IsCreated)
                return;

            int rowBytes = PsdChannelDecompressor.GetRowByteCount(w, BitDepth);
            int planeBytes = checked(rowBytes * h);

            int idxR = -1, idxG = -1, idxB = -1, idxK = -1, idxA = -1, idxMask = -1, idxRealMask = -1;
            for (int c = 0; c < layer.Channels.Length; c++)
            {
                switch (layer.Channels[c].Id)
                {
                    case 0: idxR = c; break;
                    case 1: idxG = c; break;
                    case 2: idxB = c; break;
                    case 3: idxK = c; break;
                    case -1: idxA = c; break;
                    case -2: idxMask = c; break;
                    case -3: idxRealMask = c; break;
                }
            }

            byte[] ch0 = null, ch1 = null, ch2 = null, ch3 = null, chA = null, chMask = null;
            int maskLeft = 0, maskTop = 0, maskW = 0, maskH = 0;
            byte maskDefault = 255;
            bool applyMask = false;
            bool invertMask = false;

            try
            {
                if (idxR >= 0)
                {
                    ch0 = ArrayPool<byte>.Shared.Rent(planeBytes);
                    PsdChannelDecompressor.DecompressChannel(reader, layer.Channels[idxR].DataOffset, layer.Channels[idxR].DataLength, w, h, BitDepth, IsPsb, ch0);
                }
                if (idxG >= 0)
                {
                    ch1 = ArrayPool<byte>.Shared.Rent(planeBytes);
                    PsdChannelDecompressor.DecompressChannel(reader, layer.Channels[idxG].DataOffset, layer.Channels[idxG].DataLength, w, h, BitDepth, IsPsb, ch1);
                }
                if (idxB >= 0)
                {
                    ch2 = ArrayPool<byte>.Shared.Rent(planeBytes);
                    PsdChannelDecompressor.DecompressChannel(reader, layer.Channels[idxB].DataOffset, layer.Channels[idxB].DataLength, w, h, BitDepth, IsPsb, ch2);
                }
                if (idxK >= 0 && ColorMode == PsdColorMode.CMYK)
                {
                    ch3 = ArrayPool<byte>.Shared.Rent(planeBytes);
                    PsdChannelDecompressor.DecompressChannel(reader, layer.Channels[idxK].DataOffset, layer.Channels[idxK].DataLength, w, h, BitDepth, IsPsb, ch3);
                }
                if (idxA >= 0)
                {
                    chA = ArrayPool<byte>.Shared.Rent(planeBytes);
                    PsdChannelDecompressor.DecompressChannel(reader, layer.Channels[idxA].DataOffset, layer.Channels[idxA].DataLength, w, h, BitDepth, IsPsb, chA);
                }

                // Resolve active user layer mask (-3 real mask takes precedence over -2 if present)
                if (idxRealMask >= 0 && layer.Mask.HasRealMask && !layer.Mask.RealIsDisabled)
                {
                    maskLeft = layer.Mask.RealIsRelativeToLayer ? unchecked(layer.Left + layer.Mask.RealLeft) : layer.Mask.RealLeft;
                    maskTop = layer.Mask.RealIsRelativeToLayer ? unchecked(layer.Top + layer.Mask.RealTop) : layer.Mask.RealTop;
                    maskW = layer.Mask.RealWidth;
                    maskH = layer.Mask.RealHeight;
                    maskDefault = layer.Mask.RealDefaultColor;
                    invertMask = layer.Mask.RealIsInverted;
                    applyMask = true;
                    if (maskW > 0 && maskH > 0)
                    {
                        int maskBytes = checked(PsdChannelDecompressor.GetRowByteCount(maskW, BitDepth) * maskH);
                        chMask = ArrayPool<byte>.Shared.Rent(maskBytes);
                        PsdChannelDecompressor.DecompressChannel(reader, layer.Channels[idxRealMask].DataOffset, layer.Channels[idxRealMask].DataLength, maskW, maskH, BitDepth, IsPsb, chMask);
                    }
                }
                else if (idxMask >= 0 && layer.Mask.HasMask && !layer.Mask.IsDisabled)
                {
                    maskLeft = layer.Mask.IsRelativeToLayer ? unchecked(layer.Left + layer.Mask.Left) : layer.Mask.Left;
                    maskTop = layer.Mask.IsRelativeToLayer ? unchecked(layer.Top + layer.Mask.Top) : layer.Mask.Top;
                    maskW = layer.Mask.Width;
                    maskH = layer.Mask.Height;
                    maskDefault = layer.Mask.DefaultColor;
                    invertMask = layer.Mask.IsInverted;
                    applyMask = true;
                    if (maskW > 0 && maskH > 0)
                    {
                        int maskBytes = checked(PsdChannelDecompressor.GetRowByteCount(maskW, BitDepth) * maskH);
                        chMask = ArrayPool<byte>.Shared.Rent(maskBytes);
                        PsdChannelDecompressor.DecompressChannel(reader, layer.Channels[idxMask].DataOffset, layer.Channels[idxMask].DataLength, maskW, maskH, BitDepth, IsPsb, chMask);
                    }
                }

                ConvertChannelsToUnityBottomUp(
                    w, h, rowBytes,
                    ch0, ch1, ch2, ch3, chA,
                    layer.Opacity,
                    applyMask, chMask, layer.Left, layer.Top, maskLeft, maskTop, maskW, maskH, maskDefault, invertMask,
                    dstUnityBottomUp);
            }
            finally
            {
                if (ch0 != null) ArrayPool<byte>.Shared.Return(ch0);
                if (ch1 != null) ArrayPool<byte>.Shared.Return(ch1);
                if (ch2 != null) ArrayPool<byte>.Shared.Return(ch2);
                if (ch3 != null) ArrayPool<byte>.Shared.Return(ch3);
                if (chA != null) ArrayPool<byte>.Shared.Return(chA);
                if (chMask != null) ArrayPool<byte>.Shared.Return(chMask);
            }
        }

        public void DecodeMergedImageUnityBottomUp(PsdBinaryReader reader, NativeArray<Color32> dstUnityBottomUp)
        {
            int w = Width;
            int h = Height;
            if (w <= 0 || h <= 0 || !dstUnityBottomUp.IsCreated)
                return;

            reader.Position = ImageDataOffset;
            int rowBytes = PsdChannelDecompressor.GetRowByteCount(w, BitDepth);
            int planeBytes = checked(rowBytes * h);

            int maxNeeded = Math.Min((int)ChannelCount, 5);
            byte[][] rented = new byte[maxNeeded][];
            try
            {
                for (int c = 0; c < maxNeeded; c++)
                    rented[c] = ArrayPool<byte>.Shared.Rent(planeBytes);

                PsdChannelDecompressor.DecompressMergedChannels(reader, ChannelCount, w, h, BitDepth, IsPsb, rented);

                byte[] ch0 = maxNeeded > 0 ? rented[0] : null;
                byte[] ch1 = maxNeeded > 1 ? rented[1] : null;
                byte[] ch2 = maxNeeded > 2 ? rented[2] : null;
                byte[] ch3 = null;
                byte[] chA = null;

                switch (ColorMode)
                {
                    case PsdColorMode.RGB:
                    case PsdColorMode.Lab:
                        if (maxNeeded > 3 && MergedAlphaIsTransparency)
                            chA = rented[3];
                        else if (maxNeeded > 3 && RawLayers.Count == 0 && ChannelCount >= 4)
                            chA = rented[3];
                        break;
                    case PsdColorMode.CMYK:
                        ch3 = maxNeeded > 3 ? rented[3] : null;
                        if (maxNeeded > 4 && MergedAlphaIsTransparency)
                            chA = rented[4];
                        break;
                    case PsdColorMode.Grayscale:
                    case PsdColorMode.Duotone:
                    case PsdColorMode.Indexed:
                        if (maxNeeded > 1)
                            chA = rented[1];
                        ch1 = null;
                        ch2 = null;
                        break;
                    default:
                        ch1 = null;
                        ch2 = null;
                        break;
                }

                ConvertChannelsToUnityBottomUp(
                    w, h, rowBytes,
                    ch0, ch1, ch2, ch3, chA,
                    255,
                    false, null, 0, 0, 0, 0, 0, 0, 255, false,
                    dstUnityBottomUp);
            }
            finally
            {
                for (int c = 0; c < rented.Length; c++)
                {
                    if (rented[c] != null)
                        ArrayPool<byte>.Shared.Return(rented[c]);
                }
            }
        }

        private unsafe void ConvertChannelsToUnityBottomUp(
            int w,
            int h,
            int rowBytes,
            byte[] ch0,
            byte[] ch1,
            byte[] ch2,
            byte[] ch3,
            byte[] chA,
            byte opacity,
            bool applyMask,
            byte[] chMask,
            int layerLeft,
            int layerTop,
            int maskLeft,
            int maskTop,
            int maskW,
            int maskH,
            byte maskDefault,
            bool invertMask,
            NativeArray<Color32> dstUnityBottomUp)
        {
            Color32* dstPtr = (Color32*)NativeArrayUnsafeUtility.GetUnsafePtr(dstUnityBottomUp);
            int maskRowBytes = applyMask && maskW > 0 ? PsdChannelDecompressor.GetRowByteCount(maskW, BitDepth) : 0;

            // Fast path: 8-bit RGB without mask (covers 99% of game PSD/PSB assets)
            if (ColorMode == PsdColorMode.RGB && BitDepth == 8 && !applyMask)
            {
                bool hasOpacity = opacity < 255;
                fixed (byte* pR = ch0)
                fixed (byte* pG = ch1)
                fixed (byte* pB = ch2)
                fixed (byte* pA = chA)
                {
                    for (int psdY = 0; psdY < h; psdY++)
                    {
                        int srcRow = psdY * w;
                        Color32* dstRow = dstPtr + (h - 1 - psdY) * w;
                        if (pR != null && pG != null && pB != null && pA != null && !hasOpacity)
                        {
                            byte* rRow = pR + srcRow;
                            byte* gRow = pG + srcRow;
                            byte* bRow = pB + srcRow;
                            byte* aRow = pA + srcRow;
                            for (int x = 0; x < w; x++)
                                dstRow[x] = new Color32(rRow[x], gRow[x], bRow[x], aRow[x]);
                        }
                        else
                        {
                            for (int x = 0; x < w; x++)
                            {
                                int idx = srcRow + x;
                                byte r = pR != null ? pR[idx] : (byte)0;
                                byte g = pG != null ? pG[idx] : (byte)0;
                                byte b = pB != null ? pB[idx] : (byte)0;
                                byte a = pA != null ? pA[idx] : (byte)255;
                                if (hasOpacity)
                                    a = (byte)((a * opacity + 127) / 255);
                                dstRow[x] = new Color32(r, g, b, a);
                            }
                        }
                    }
                }
                return;
            }

            // General path for all color modes, bit depths (1/8/16/32), and layer masks
            byte[] palette = ColorModeData;
            int maskDx = layerLeft - maskLeft;
            int maskDy = layerTop - maskTop;

            for (int psdY = 0; psdY < h; psdY++)
            {
                int srcRowOff = psdY * rowBytes;
                Color32* dstRow = dstPtr + (h - 1 - psdY) * w;
                int my = psdY + maskDy;
                bool maskRowValid = applyMask && chMask != null && (uint)my < (uint)maskH;
                int maskRowOff = maskRowValid ? my * maskRowBytes : 0;

                for (int x = 0; x < w; x++)
                {
                    byte r = 0, g = 0, b = 0;
                    byte a = chA != null ? ReadSample8(chA, srcRowOff, x, BitDepth) : (byte)255;

                    switch (ColorMode)
                    {
                        case PsdColorMode.RGB:
                            r = ch0 != null ? ReadSample8(ch0, srcRowOff, x, BitDepth) : (byte)0;
                            g = ch1 != null ? ReadSample8(ch1, srcRowOff, x, BitDepth) : (byte)0;
                            b = ch2 != null ? ReadSample8(ch2, srcRowOff, x, BitDepth) : (byte)0;
                            break;

                        case PsdColorMode.Grayscale:
                        case PsdColorMode.Duotone:
                        {
                            byte gray = ch0 != null ? ReadSample8(ch0, srcRowOff, x, BitDepth) : (byte)0;
                            r = gray;
                            g = gray;
                            b = gray;
                            break;
                        }

                        case PsdColorMode.Indexed:
                        {
                            byte idx = ch0 != null ? ReadSample8(ch0, srcRowOff, x, BitDepth) : (byte)0;
                            if (palette != null && palette.Length >= 768)
                            {
                                r = palette[idx];
                                g = palette[256 + idx];
                                b = palette[512 + idx];
                            }
                            else
                            {
                                r = g = b = idx;
                            }
                            break;
                        }

                        case PsdColorMode.Bitmap:
                        {
                            if (ch0 != null)
                            {
                                byte packed = ch0[srcRowOff + (x >> 3)];
                                int bit = (packed >> (7 - (x & 7))) & 1;
                                byte v = bit == 0 ? (byte)255 : (byte)0;
                                r = g = b = v;
                            }
                            break;
                        }

                        case PsdColorMode.CMYK:
                        {
                            // Photoshop CMYK channels are inverted (255 = 0% ink, 0 = 100% ink)
                            byte c = ch0 != null ? ReadSample8(ch0, srcRowOff, x, BitDepth) : (byte)255;
                            byte m = ch1 != null ? ReadSample8(ch1, srcRowOff, x, BitDepth) : (byte)255;
                            byte y = ch2 != null ? ReadSample8(ch2, srcRowOff, x, BitDepth) : (byte)255;
                            byte k = ch3 != null ? ReadSample8(ch3, srcRowOff, x, BitDepth) : (byte)255;
                            r = (byte)((c * k + 127) / 255);
                            g = (byte)((m * k + 127) / 255);
                            b = (byte)((y * k + 127) / 255);
                            break;
                        }

                        case PsdColorMode.Lab:
                        {
                            byte lByte = ch0 != null ? ReadSample8(ch0, srcRowOff, x, BitDepth) : (byte)0;
                            byte aByte = ch1 != null ? ReadSample8(ch1, srcRowOff, x, BitDepth) : (byte)128;
                            byte bByte = ch2 != null ? ReadSample8(ch2, srcRowOff, x, BitDepth) : (byte)128;
                            LabToRgb(lByte, aByte, bByte, out r, out g, out b);
                            break;
                        }

                        default:
                        {
                            r = ch0 != null ? ReadSample8(ch0, srcRowOff, x, BitDepth) : (byte)0;
                            g = ch1 != null ? ReadSample8(ch1, srcRowOff, x, BitDepth) : r;
                            b = ch2 != null ? ReadSample8(ch2, srcRowOff, x, BitDepth) : r;
                            break;
                        }
                    }

                    if (opacity < 255)
                        a = (byte)((a * opacity + 127) / 255);

                    if (applyMask)
                    {
                        int mx = x + maskDx;
                        byte mv = (maskRowValid && (uint)mx < (uint)maskW)
                            ? ReadSample8(chMask, maskRowOff, mx, BitDepth)
                            : maskDefault;
                        if (invertMask)
                            mv = (byte)(255 - mv);
                        a = (byte)((a * mv + 127) / 255);
                    }

                    dstRow[x] = new Color32(r, g, b, a);
                }
            }
        }

        private static byte ReadSample8(byte[] buf, int rowOffset, int x, int bitDepth)
        {
            switch (bitDepth)
            {
                case 8:
                    return buf[rowOffset + x];
                case 16:
                    // Big-endian 16-bit: MSB is first byte
                    return buf[rowOffset + (x << 1)];
                case 32:
                {
                    int off = rowOffset + (x << 2);
                    int bits = BinaryPrimitives.ReadInt32BigEndian(buf.AsSpan(off, 4));
                    float linear = BitConverter.Int32BitsToSingle(bits);
                    return LinearToSrgbByte(linear);
                }
                case 1:
                {
                    byte packed = buf[rowOffset + (x >> 3)];
                    return ((packed >> (7 - (x & 7))) & 1) == 0 ? (byte)255 : (byte)0;
                }
                default:
                    return 0;
            }
        }

        private static byte LinearToSrgbByte(float linear)
        {
            if (float.IsNaN(linear) || linear <= 0f)
                return 0;
            if (linear >= 1f)
                return 255;
            float srgb = linear <= 0.0031308f
                ? linear * 12.92f
                : 1.055f * MathF.Pow(linear, 1f / 2.4f) - 0.055f;
            int iv = (int)MathF.Round(srgb * 255f);
            return iv <= 0 ? (byte)0 : iv >= 255 ? (byte)255 : (byte)iv;
        }

        private static void LabToRgb(byte lByte, byte aByte, byte bByte, out byte r, out byte g, out byte b)
        {
            float L = lByte * (100f / 255f);
            float a = aByte - 128f;
            float bv = bByte - 128f;

            float fy = (L + 16f) / 116f;
            float fx = a / 500f + fy;
            float fz = fy - bv / 200f;

            const float delta = 6f / 29f;
            const float deltaSq3 = 3f * delta * delta;
            float xr = fx > delta ? fx * fx * fx : (fx - 4f / 29f) * deltaSq3;
            float yr = fy > delta ? fy * fy * fy : (fy - 4f / 29f) * deltaSq3;
            float zr = fz > delta ? fz * fz * fz : (fz - 4f / 29f) * deltaSq3;

            // D65 reference white
            float X = xr * 0.95047f;
            float Y = yr * 1.00000f;
            float Z = zr * 1.08883f;

            float rl = 3.2406f * X - 1.5372f * Y - 0.4986f * Z;
            float gl = -0.9689f * X + 1.8758f * Y + 0.0415f * Z;
            float bl = 0.0557f * X - 0.2040f * Y + 1.0570f * Z;

            r = LinearToSrgbByte(rl);
            g = LinearToSrgbByte(gl);
            b = LinearToSrgbByte(bl);
        }
    }
}
#endif
