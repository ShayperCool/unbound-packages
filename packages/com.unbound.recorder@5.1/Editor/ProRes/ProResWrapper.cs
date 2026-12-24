// Copyright (c) 2026 Unbound Engine Contributors
// Licensed under the MIT License. See LICENSE.md in the package root.

using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using Unity.Collections;
using Unity.Collections.LowLevel.Unsafe;
using UnityEditor.Recorder;
using UnityEditor.Recorder.Encoder;
using UnityEngine;

/// <summary>
/// Clean-room QuickTime MOV container & pixel-optimizer bridge for ProRes pipelines.
/// Emits complete QuickTime moov/mvhd/trak/stbl atoms:
///  - Video: '2vuy' (Rec.709 4:2:2 8-bit via Hidden/Recorder/ProResPixelOptimizer) or
///           'b64a' (16-bit unsigned big-endian ARGB when alpha is enabled)
///  - Audio: QTFF Version 1 'fl32' with wave/frma/enda (little-endian 32-bit IEEE float PCM)
/// </summary>
internal sealed class ProResWrapper : IDisposable
{
    private FileStream m_Stream;
    private Material m_OptimizerMaterial;
    private RenderTexture m_PackedTarget;
    private Texture2D m_ReadbackTexture;
    private byte[] m_VideoScratch;
    private byte[] m_AudioScratch;

    private readonly List<uint> m_VideoFrameSizes = new List<uint>();
    private readonly List<uint> m_VideoFrameOffsets = new List<uint>();
    private readonly List<uint> m_AudioChunkOffsets = new List<uint>();
    private readonly List<uint> m_AudioChunkSampleCounts = new List<uint>();

    private long m_MdatStartPos;
    private readonly int m_Width;
    private readonly int m_Height;
    private readonly int m_FpsNum;
    private readonly int m_FpsDen;
    private readonly bool m_UseAlpha;
    private readonly bool m_HasAudio;
    private readonly int m_AudioSampleRate;
    private readonly int m_AudioChannels;
    private bool m_Closed;

    public ProResWrapper(
        string path,
        int width,
        int height,
        int fpsNum,
        int fpsDen,
        ProResEncoderSettings.OutputFormat format,
        bool useAlpha,
        bool captureAudio)
    {
        if (Application.platform == RuntimePlatform.LinuxEditor)
            throw new PlatformNotSupportedException("Apple ProRes encoding is not supported on Linux.");

        m_Width = Math.Max(2, width);
        m_Height = Math.Max(2, height);
        m_FpsNum = Math.Max(1, fpsNum);
        m_FpsDen = Math.Max(1, fpsDen);
        m_UseAlpha = useAlpha && (format == ProResEncoderSettings.OutputFormat.ProRes4444 || format == ProResEncoderSettings.OutputFormat.ProRes4444XQ);
        m_HasAudio = captureAudio;
        m_AudioSampleRate = Math.Max(1, AudioSettings.outputSampleRate);
        m_AudioChannels = AudioSettings.speakerMode == AudioSpeakerMode.Mono ? 1 : 2;

        int initialVideoBytes = m_UseAlpha ? (m_Width * m_Height * 8) : (Math.Max(1, m_Width / 2) * m_Height * 4);
        m_VideoScratch = new byte[initialVideoBytes];
        m_AudioScratch = new byte[16384];

        string dir = Path.GetDirectoryName(path);
        if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
            Directory.CreateDirectory(dir);

        m_Stream = new FileStream(path, FileMode.Create, FileAccess.Write, FileShare.None, 65536);

        // QuickTime ftyp atom ("qt  ")
        WriteAtomHeader(m_Stream, "ftyp", 20);
        WriteAscii(m_Stream, "qt  ");
        WriteUInt32BE(m_Stream, 0x20050300u);
        WriteAscii(m_Stream, "qt  ");

        // Reserve mdat atom header
        m_MdatStartPos = m_Stream.Position;
        WriteAtomHeader(m_Stream, "mdat", 8);

        var shader = Shader.Find("Hidden/Recorder/ProResPixelOptimizer");
        if (shader != null)
            m_OptimizerMaterial = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
    }

    public void AddVideoFrame(RenderTexture frame)
    {
        if (m_Closed || m_Stream == null || frame == null)
            return;

        if (m_UseAlpha)
        {
            EnsureGpuBuffers(m_Width, m_Height);
            if (m_OptimizerMaterial != null)
            {
                // Output sRGB RGBA for b64a packing (neither 2vuy nor AYCbCr keyword enabled)
                m_OptimizerMaterial.DisableKeyword("RGB24_TO_2VUY8BITS");
                m_OptimizerMaterial.DisableKeyword("RGBA64_TO_AYCBCR");
                if (QualitySettings.activeColorSpace == ColorSpace.Gamma)
                    m_OptimizerMaterial.EnableKeyword("INPUT_IS_SRGB");
                else
                    m_OptimizerMaterial.DisableKeyword("INPUT_IS_SRGB");
                Graphics.Blit(frame, m_PackedTarget, m_OptimizerMaterial);
            }
            else
            {
                Graphics.Blit(frame, m_PackedTarget);
            }

            using (new RenderTextureActiveGuard(m_PackedTarget))
            {
                m_ReadbackTexture.ReadPixels(new Rect(0, 0, m_Width, m_Height), 0, 0, false);
                m_ReadbackTexture.Apply(false, false);
            }

            WriteB64aFromRgbaFloat(m_ReadbackTexture.GetRawTextureData<float>());
        }
        else
        {
            int packedWidth = Math.Max(1, m_Width / 2);
            EnsureGpuBuffers(packedWidth, m_Height);

            if (m_OptimizerMaterial != null)
            {
                m_OptimizerMaterial.EnableKeyword("RGB24_TO_2VUY8BITS");
                m_OptimizerMaterial.DisableKeyword("RGBA64_TO_AYCBCR");
                if (QualitySettings.activeColorSpace == ColorSpace.Gamma)
                    m_OptimizerMaterial.EnableKeyword("INPUT_IS_SRGB");
                else
                    m_OptimizerMaterial.DisableKeyword("INPUT_IS_SRGB");
                Graphics.Blit(frame, m_PackedTarget, m_OptimizerMaterial);
            }
            else
            {
                Graphics.Blit(frame, m_PackedTarget);
            }

            using (new RenderTextureActiveGuard(m_PackedTarget))
            {
                m_ReadbackTexture.ReadPixels(new Rect(0, 0, packedWidth, m_Height), 0, 0, false);
                m_ReadbackTexture.Apply(false, false);
            }

            WriteVideoPayload(m_ReadbackTexture.GetRawTextureData<byte>());
        }
    }

    public void AddVideoFrameBytes(NativeArray<byte> bytes)
    {
        if (m_Closed || m_Stream == null || !bytes.IsCreated || bytes.Length == 0)
            return;

        WriteVideoPayload(bytes);
    }

    public unsafe void AddAudioSamples(NativeArray<float> samples)
    {
        if (m_Closed || m_Stream == null || !m_HasAudio || !samples.IsCreated || samples.Length == 0)
            return;

        int byteCount = samples.Length * sizeof(float);
        if (m_AudioScratch.Length < byteCount)
            m_AudioScratch = new byte[byteCount];

        void* src = samples.GetUnsafeReadOnlyPtr();
        fixed (byte* dst = m_AudioScratch)
        {
            Buffer.MemoryCopy(src, dst, m_AudioScratch.Length, byteCount);
        }

        uint offset = (uint)m_Stream.Position;
        m_Stream.Write(m_AudioScratch, 0, byteCount);
        m_AudioChunkOffsets.Add(offset);
        m_AudioChunkSampleCounts.Add((uint)(samples.Length / m_AudioChannels));
    }

    private unsafe void WriteVideoPayload(NativeArray<byte> payload)
    {
        int byteCount = payload.Length;
        if (byteCount <= 0)
            return;

        if (m_VideoScratch.Length < byteCount)
            m_VideoScratch = new byte[byteCount];

        void* src = payload.GetUnsafeReadOnlyPtr();
        fixed (byte* dst = m_VideoScratch)
        {
            Buffer.MemoryCopy(src, dst, m_VideoScratch.Length, byteCount);
        }

        uint offset = (uint)m_Stream.Position;
        m_Stream.Write(m_VideoScratch, 0, byteCount);
        m_VideoFrameOffsets.Add(offset);
        m_VideoFrameSizes.Add((uint)byteCount);
    }

    /// <summary>
    /// Packs RGBA float pixels into QuickTime 'b64a' (16-bit unsigned integer big-endian ARGB, top-to-bottom).
    /// </summary>
    private void WriteB64aFromRgbaFloat(NativeArray<float> rgba)
    {
        int totalBytes = m_Width * m_Height * 8;
        if (m_VideoScratch.Length < totalBytes)
            m_VideoScratch = new byte[totalBytes];

        int dst = 0;
        for (int y = 0; y < m_Height; y++)
        {
            int rowStart = y * m_Width * 4;
            for (int x = 0; x < m_Width; x++)
            {
                int i = rowStart + x * 4;
                ushort r = FloatToUInt16(rgba[i]);
                ushort g = FloatToUInt16(rgba[i + 1]);
                ushort b = FloatToUInt16(rgba[i + 2]);
                ushort a = FloatToUInt16(rgba[i + 3]);

                // Big-endian ARGB order for QuickTime 'b64a'
                m_VideoScratch[dst++] = (byte)(a >> 8);
                m_VideoScratch[dst++] = (byte)(a & 0xFF);
                m_VideoScratch[dst++] = (byte)(r >> 8);
                m_VideoScratch[dst++] = (byte)(r & 0xFF);
                m_VideoScratch[dst++] = (byte)(g >> 8);
                m_VideoScratch[dst++] = (byte)(g & 0xFF);
                m_VideoScratch[dst++] = (byte)(b >> 8);
                m_VideoScratch[dst++] = (byte)(b & 0xFF);
            }
        }

        uint offset = (uint)m_Stream.Position;
        m_Stream.Write(m_VideoScratch, 0, totalBytes);
        m_VideoFrameOffsets.Add(offset);
        m_VideoFrameSizes.Add((uint)totalBytes);
    }

    private static ushort FloatToUInt16(float value)
    {
        if (float.IsNaN(value) || value <= 0.0f) return 0;
        if (value >= 1.0f) return 65535;
        return (ushort)(value * 65535.0f + 0.5f);
    }

    private void EnsureGpuBuffers(int width, int height)
    {
        RenderTextureFormat rtFmt = m_UseAlpha ? RenderTextureFormat.ARGBFloat : RenderTextureFormat.ARGB32;
        TextureFormat texFmt = m_UseAlpha ? TextureFormat.RGBAFloat : TextureFormat.RGBA32;

        if (m_PackedTarget == null || m_PackedTarget.width != width || m_PackedTarget.height != height)
        {
            if (m_PackedTarget != null)
            {
                m_PackedTarget.Release();
                UnityHelpers.Destroy(m_PackedTarget);
            }
            m_PackedTarget = new RenderTexture(width, height, 0, rtFmt, RenderTextureReadWrite.Linear) { hideFlags = HideFlags.HideAndDontSave };
            m_PackedTarget.Create();
        }

        if (m_ReadbackTexture == null || m_ReadbackTexture.width != width || m_ReadbackTexture.height != height)
        {
            if (m_ReadbackTexture != null)
                UnityHelpers.Destroy(m_ReadbackTexture);
            m_ReadbackTexture = new Texture2D(width, height, texFmt, false, true) { hideFlags = HideFlags.HideAndDontSave };
        }
    }

    public void Close()
    {
        if (m_Closed)
            return;
        m_Closed = true;

        if (m_Stream != null)
        {
            long mdatEnd = m_Stream.Position;
            uint mdatSize = (uint)(mdatEnd - m_MdatStartPos);
            m_Stream.Seek(m_MdatStartPos, SeekOrigin.Begin);
            WriteUInt32BE(m_Stream, mdatSize);
            m_Stream.Seek(mdatEnd, SeekOrigin.Begin);

            byte[] moov = BuildMoovAtom();
            m_Stream.Write(moov, 0, moov.Length);
            m_Stream.Flush();
            m_Stream.Dispose();
            m_Stream = null;
        }

        if (m_PackedTarget != null)
        {
            m_PackedTarget.Release();
            UnityHelpers.Destroy(m_PackedTarget);
            m_PackedTarget = null;
        }

        if (m_ReadbackTexture != null)
        {
            UnityHelpers.Destroy(m_ReadbackTexture);
            m_ReadbackTexture = null;
        }

        if (m_OptimizerMaterial != null)
        {
            UnityHelpers.Destroy(m_OptimizerMaterial);
            m_OptimizerMaterial = null;
        }
    }

    public void Dispose()
    {
        Close();
    }

    private byte[] BuildMoovAtom()
    {
        uint movieTimescale = (uint)m_FpsNum;
        uint videoDuration = (uint)(m_VideoFrameSizes.Count * m_FpsDen);
        bool includeAudioTrack = m_HasAudio && m_AudioChunkOffsets.Count > 0;
        uint nextTrackId = includeAudioTrack ? 3u : 2u;

        byte[] mvhd = BuildMvhdAtom(movieTimescale, videoDuration, nextTrackId);
        byte[] videoTrak = BuildVideoTrakAtom(1, movieTimescale, videoDuration);
        byte[] audioTrak = includeAudioTrack ? BuildAudioTrakAtom(2, movieTimescale, videoDuration) : Array.Empty<byte>();

        return WrapAtom("moov", mvhd, videoTrak, audioTrak);
    }

    private static byte[] BuildMvhdAtom(uint timescale, uint duration, uint nextTrackId)
    {
        using (var ms = new MemoryStream(100))
        {
            WriteUInt32BE(ms, 0); // version + flags
            WriteUInt32BE(ms, 0); // creation time
            WriteUInt32BE(ms, 0); // modification time
            WriteUInt32BE(ms, timescale);
            WriteUInt32BE(ms, duration);
            WriteUInt32BE(ms, 0x00010000u); // preferred rate 1.0
            WriteUInt16BE(ms, 0x0100);      // preferred volume 1.0
            WriteZeros(ms, 10);
            WriteIdentityMatrix(ms);
            WriteZeros(ms, 24);
            WriteUInt32BE(ms, nextTrackId);
            return WrapAtom("mvhd", ms.ToArray());
        }
    }

    private byte[] BuildVideoTrakAtom(uint trackId, uint movieTimescale, uint duration)
    {
        byte[] tkhd = BuildTkhdAtom(trackId, duration, (uint)(m_Width << 16), (uint)(m_Height << 16), volume: 0);
        byte[] mdhd = BuildMdhdAtom(movieTimescale, duration);
        byte[] hdlr = BuildHdlrAtom("mhlr", "vide", "VideoHandler");
        byte[] vmhd = WrapAtom("vmhd", new byte[] { 0, 0, 0, 1, 0, 0, 0, 0, 0, 0, 0, 0 });
        byte[] dinf = BuildDinfAtom();

        byte[] stsd = BuildVideoStsdAtom(m_UseAlpha ? "b64a" : "2vuy", (ushort)m_Width, (ushort)m_Height, (ushort)(m_UseAlpha ? 64 : 24));
        byte[] stts = BuildUniformSttsAtom((uint)m_VideoFrameSizes.Count, (uint)m_FpsDen);
        byte[] stsc = BuildSingleSamplePerChunkStscAtom();
        byte[] stsz = BuildVariableStszAtom(m_VideoFrameSizes);
        byte[] stco = BuildStcoAtom(m_VideoFrameOffsets);

        byte[] stbl = WrapAtom("stbl", stsd, stts, stsc, stsz, stco);
        byte[] minf = WrapAtom("minf", vmhd, dinf, stbl);
        byte[] mdia = WrapAtom("mdia", mdhd, hdlr, minf);
        return WrapAtom("trak", tkhd, mdia);
    }

    private byte[] BuildAudioTrakAtom(uint trackId, uint movieTimescale, uint movieDuration)
    {
        uint totalSamples = 0;
        for (int i = 0; i < m_AudioChunkSampleCounts.Count; i++)
            totalSamples += m_AudioChunkSampleCounts[i];

        byte[] tkhd = BuildTkhdAtom(trackId, movieDuration, 0, 0, volume: 0x0100);
        byte[] mdhd = BuildMdhdAtom((uint)m_AudioSampleRate, totalSamples);
        byte[] hdlr = BuildHdlrAtom("mhlr", "soun", "SoundHandler");
        byte[] smhd = WrapAtom("smhd", new byte[] { 0, 0, 0, 0, 0, 0, 0, 0 });
        byte[] dinf = BuildDinfAtom();

        byte[] stsd = BuildAudioStsdAtomV1LittleEndianFloat32((ushort)m_AudioChannels, (uint)m_AudioSampleRate);
        byte[] stts = BuildUniformSttsAtom(totalSamples, 1u);
        byte[] stsc = BuildAudioStscAtom(m_AudioChunkSampleCounts);
        byte[] stsz = BuildConstantStszAtom((uint)(m_AudioChannels * sizeof(float)), totalSamples);
        byte[] stco = BuildStcoAtom(m_AudioChunkOffsets);

        byte[] stbl = WrapAtom("stbl", stsd, stts, stsc, stsz, stco);
        byte[] minf = WrapAtom("minf", smhd, dinf, stbl);
        byte[] mdia = WrapAtom("mdia", mdhd, hdlr, minf);
        return WrapAtom("trak", tkhd, mdia);
    }

    private static byte[] BuildTkhdAtom(uint trackId, uint duration, uint widthFixed, uint heightFixed, ushort volume)
    {
        using (var ms = new MemoryStream(84))
        {
            WriteUInt32BE(ms, 0x00000003u); // version 0, flags = enabled + in-movie
            WriteUInt32BE(ms, 0);
            WriteUInt32BE(ms, 0);
            WriteUInt32BE(ms, trackId);
            WriteUInt32BE(ms, 0);
            WriteUInt32BE(ms, duration);
            WriteZeros(ms, 8);
            WriteUInt16BE(ms, 0); // layer
            WriteUInt16BE(ms, 0); // alternate group
            WriteUInt16BE(ms, volume);
            WriteUInt16BE(ms, 0);
            WriteIdentityMatrix(ms);
            WriteUInt32BE(ms, widthFixed);
            WriteUInt32BE(ms, heightFixed);
            return WrapAtom("tkhd", ms.ToArray());
        }
    }

    private static byte[] BuildMdhdAtom(uint timescale, uint duration)
    {
        using (var ms = new MemoryStream(24))
        {
            WriteUInt32BE(ms, 0);
            WriteUInt32BE(ms, 0);
            WriteUInt32BE(ms, 0);
            WriteUInt32BE(ms, timescale);
            WriteUInt32BE(ms, duration);
            WriteUInt16BE(ms, 0);
            WriteUInt16BE(ms, 0);
            return WrapAtom("mdhd", ms.ToArray());
        }
    }

    private static byte[] BuildHdlrAtom(string componentType, string subType, string name)
    {
        using (var ms = new MemoryStream(48))
        {
            WriteUInt32BE(ms, 0);
            WriteAscii(ms, componentType);
            WriteAscii(ms, subType);
            WriteZeros(ms, 12);
            byte[] nameBytes = Encoding.ASCII.GetBytes(name);
            ms.WriteByte((byte)nameBytes.Length);
            ms.Write(nameBytes, 0, nameBytes.Length);
            return WrapAtom("hdlr", ms.ToArray());
        }
    }

    private static byte[] BuildDinfAtom()
    {
        byte[] alis = WrapAtom("alis", new byte[] { 0, 0, 0, 1 });
        using (var ms = new MemoryStream(8 + alis.Length))
        {
            WriteUInt32BE(ms, 0);
            WriteUInt32BE(ms, 1);
            ms.Write(alis, 0, alis.Length);
            return WrapAtom("dinf", WrapAtom("dref", ms.ToArray()));
        }
    }

    private static byte[] BuildVideoStsdAtom(string fourcc, ushort width, ushort height, ushort depth)
    {
        using (var entry = new MemoryStream(86))
        {
            WriteZeros(entry, 6);
            WriteUInt16BE(entry, 1); // data reference index
            WriteUInt16BE(entry, 0); // version
            WriteUInt16BE(entry, 0); // revision
            WriteAscii(entry, "unbd");
            WriteUInt32BE(entry, 0);
            WriteUInt32BE(entry, 0);
            WriteUInt16BE(entry, width);
            WriteUInt16BE(entry, height);
            WriteUInt32BE(entry, 0x00480000u); // 72 dpi horiz
            WriteUInt32BE(entry, 0x00480000u); // 72 dpi vert
            WriteUInt32BE(entry, 0);
            WriteUInt16BE(entry, 1); // frame count
            WriteZeros(entry, 32);   // compressor name
            WriteUInt16BE(entry, depth);
            WriteUInt16BE(entry, 0xFFFF); // color table id
            byte[] sampleEntry = WrapAtom(fourcc, entry.ToArray());

            using (var stsd = new MemoryStream(8 + sampleEntry.Length))
            {
                WriteUInt32BE(stsd, 0);
                WriteUInt32BE(stsd, 1);
                stsd.Write(sampleEntry, 0, sampleEntry.Length);
                return WrapAtom("stsd", stsd.ToArray());
            }
        }
    }

    /// <summary>
    /// Emits a QTFF Version 1 Sound Sample Description for little-endian 32-bit IEEE float PCM ('fl32')
    /// with nested wave -> frma('fl32') + enda(1 = little-endian) + 8-byte null terminator.
    /// </summary>
    private static byte[] BuildAudioStsdAtomV1LittleEndianFloat32(ushort channels, uint sampleRate)
    {
        byte[] frma = WrapAtom("frma", Encoding.ASCII.GetBytes("fl32"));
        byte[] enda = WrapAtom("enda", new byte[] { 0x00, 0x01 }); // 1 = little-endian
        byte[] terminator = new byte[] { 0, 0, 0, 8, 0, 0, 0, 0 };
        byte[] wave = WrapAtom("wave", frma, enda, terminator);

        using (var entry = new MemoryStream(64 + wave.Length))
        {
            WriteZeros(entry, 6);
            WriteUInt16BE(entry, 1);   // data reference index
            WriteUInt16BE(entry, 1);   // QTFF Sound Sample Description Version 1
            WriteUInt16BE(entry, 0);   // revision level
            WriteUInt32BE(entry, 0);   // vendor
            WriteUInt16BE(entry, channels);
            WriteUInt16BE(entry, 16);  // legacy v0 sampleSize field (per QTFF spec, set to 16 for v1)
            WriteUInt16BE(entry, 0xFFFE); // compressionID = -2 (variable/extension)
            WriteUInt16BE(entry, 0);   // packetSize
            WriteUInt32BE(entry, sampleRate << 16); // fixed-point 16.16 sample rate

            // Version 1 extension fields (16 bytes)
            WriteUInt32BE(entry, 1u);                // samplesPerPacket
            WriteUInt32BE(entry, 4u);                // bytesPerPacket (4 bytes per float32 sample)
            WriteUInt32BE(entry, (uint)(channels * 4)); // bytesPerFrame
            WriteUInt32BE(entry, 4u);                // bytesPerSample

            // Nested wave atom declaring little-endian fl32
            entry.Write(wave, 0, wave.Length);

            byte[] sampleEntry = WrapAtom("fl32", entry.ToArray());

            using (var stsd = new MemoryStream(8 + sampleEntry.Length))
            {
                WriteUInt32BE(stsd, 0);
                WriteUInt32BE(stsd, 1);
                stsd.Write(sampleEntry, 0, sampleEntry.Length);
                return WrapAtom("stsd", stsd.ToArray());
            }
        }
    }

    private static byte[] BuildUniformSttsAtom(uint sampleCount, uint sampleDelta)
    {
        using (var ms = new MemoryStream(16))
        {
            WriteUInt32BE(ms, 0);
            WriteUInt32BE(ms, sampleCount > 0 ? 1u : 0u);
            if (sampleCount > 0)
            {
                WriteUInt32BE(ms, sampleCount);
                WriteUInt32BE(ms, sampleDelta);
            }
            return WrapAtom("stts", ms.ToArray());
        }
    }

    private static byte[] BuildSingleSamplePerChunkStscAtom()
    {
        using (var ms = new MemoryStream(20))
        {
            WriteUInt32BE(ms, 0);
            WriteUInt32BE(ms, 1);
            WriteUInt32BE(ms, 1);
            WriteUInt32BE(ms, 1);
            WriteUInt32BE(ms, 1);
            return WrapAtom("stsc", ms.ToArray());
        }
    }

    private static byte[] BuildAudioStscAtom(List<uint> chunkSampleCounts)
    {
        using (var ms = new MemoryStream(8 + chunkSampleCounts.Count * 12))
        {
            WriteUInt32BE(ms, 0);
            WriteUInt32BE(ms, (uint)chunkSampleCounts.Count);
            for (int i = 0; i < chunkSampleCounts.Count; i++)
            {
                WriteUInt32BE(ms, (uint)(i + 1));
                WriteUInt32BE(ms, chunkSampleCounts[i]);
                WriteUInt32BE(ms, 1u);
            }
            return WrapAtom("stsc", ms.ToArray());
        }
    }

    private static byte[] BuildVariableStszAtom(List<uint> sizes)
    {
        using (var ms = new MemoryStream(12 + sizes.Count * 4))
        {
            WriteUInt32BE(ms, 0);
            WriteUInt32BE(ms, 0);
            WriteUInt32BE(ms, (uint)sizes.Count);
            for (int i = 0; i < sizes.Count; i++)
                WriteUInt32BE(ms, sizes[i]);
            return WrapAtom("stsz", ms.ToArray());
        }
    }

    private static byte[] BuildConstantStszAtom(uint constantSize, uint sampleCount)
    {
        using (var ms = new MemoryStream(12))
        {
            WriteUInt32BE(ms, 0);
            WriteUInt32BE(ms, constantSize);
            WriteUInt32BE(ms, sampleCount);
            return WrapAtom("stsz", ms.ToArray());
        }
    }

    private static byte[] BuildStcoAtom(List<uint> offsets)
    {
        using (var ms = new MemoryStream(8 + offsets.Count * 4))
        {
            WriteUInt32BE(ms, 0);
            WriteUInt32BE(ms, (uint)offsets.Count);
            for (int i = 0; i < offsets.Count; i++)
                WriteUInt32BE(ms, offsets[i]);
            return WrapAtom("stco", ms.ToArray());
        }
    }

    private static byte[] WrapAtom(string fourcc, params byte[][] payloads)
    {
        int totalPayload = 0;
        for (int i = 0; i < payloads.Length; i++)
            totalPayload += payloads[i].Length;

        using (var ms = new MemoryStream(8 + totalPayload))
        {
            WriteAtomHeader(ms, fourcc, (uint)(8 + totalPayload));
            for (int i = 0; i < payloads.Length; i++)
            {
                if (payloads[i].Length > 0)
                    ms.Write(payloads[i], 0, payloads[i].Length);
            }
            return ms.ToArray();
        }
    }

    private static void WriteIdentityMatrix(Stream s)
    {
        WriteUInt32BE(s, 0x00010000u); WriteUInt32BE(s, 0); WriteUInt32BE(s, 0);
        WriteUInt32BE(s, 0); WriteUInt32BE(s, 0x00010000u); WriteUInt32BE(s, 0);
        WriteUInt32BE(s, 0); WriteUInt32BE(s, 0); WriteUInt32BE(s, 0x40000000u);
    }

    private static void WriteZeros(Stream s, int count)
    {
        for (int i = 0; i < count; i++)
            s.WriteByte(0);
    }

    private static void WriteAtomHeader(Stream s, string fourcc, uint size)
    {
        WriteUInt32BE(s, size);
        WriteAscii(s, fourcc);
    }

    private static void WriteAscii(Stream s, string text)
    {
        byte[] bytes = Encoding.ASCII.GetBytes(text);
        s.Write(bytes, 0, bytes.Length);
    }

    private static void WriteUInt32BE(Stream s, uint val)
    {
        s.WriteByte((byte)((val >> 24) & 0xFF));
        s.WriteByte((byte)((val >> 16) & 0xFF));
        s.WriteByte((byte)((val >> 8) & 0xFF));
        s.WriteByte((byte)(val & 0xFF));
    }

    private static void WriteUInt16BE(Stream s, ushort val)
    {
        s.WriteByte((byte)((val >> 8) & 0xFF));
        s.WriteByte((byte)(val & 0xFF));
    }
}
