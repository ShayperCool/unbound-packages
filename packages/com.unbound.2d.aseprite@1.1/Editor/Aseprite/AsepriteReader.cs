#if UNITY_EDITOR
using System;
using System.Buffers;
using System.IO;
using UnityEngine;

namespace UnityEditor.U2D.Aseprite
{
    public static class AsepriteReader
    {
        private sealed class CompositePalette : IPaletteProvider
        {
            private Color32[] m_Colors = new Color32[256];
            private bool[] m_Present = new bool[256];

            public void ApplyModernPalette(PaletteChunk chunk)
            {
                if (chunk == null)
                    return;
                var entries = chunk.entries;
                if (entries.Count == 0)
                    return;

                uint last = chunk.firstColorIndex + (uint)entries.Count - 1u;
                EnsureCapacity((int)Math.Min(last + 1u, 65536u));

                for (int i = 0; i < entries.Count; i++)
                {
                    int idx = (int)(chunk.firstColorIndex + (uint)i);
                    if (idx >= 0 && idx < m_Colors.Length)
                    {
                        m_Colors[idx] = entries[i].color;
                        m_Present[idx] = true;
                    }
                }
            }

            public void ApplyOldPalette(IPaletteProvider oldPalette)
            {
                if (oldPalette == null)
                    return;
                for (int i = 0; i < 256; i++)
                {
                    if (oldPalette.TryGetColor(i, out Color32 c))
                    {
                        m_Colors[i] = c;
                        m_Present[i] = true;
                    }
                }
            }

            private void EnsureCapacity(int required)
            {
                if (required <= m_Colors.Length)
                    return;
                int newLen = m_Colors.Length;
                while (newLen < required)
                    newLen *= 2;
                Array.Resize(ref m_Colors, newLen);
                Array.Resize(ref m_Present, newLen);
            }

            public bool TryGetColor(int index, out Color32 color)
            {
                if (index >= 0 && index < m_Colors.Length && m_Present[index])
                {
                    color = m_Colors[index];
                    return true;
                }
                color = default;
                return false;
            }
        }

        public static AsepriteFile ReadFile(string assetPath)
        {
            if (string.IsNullOrEmpty(assetPath) || !File.Exists(assetPath))
            {
                Debug.LogError($"File does not exist: {assetPath}");
                return null;
            }

            AsepriteFile asepriteFile = null;
            byte[] fileBuffer = null;
            try
            {
                int fileLength;
                using (var fs = new FileStream(assetPath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
                {
                    if (fs.Length < 128)
                    {
                        Debug.LogError($"Failed to import file '{assetPath}': file is smaller than 128-byte Aseprite header.");
                        return null;
                    }
                    if (fs.Length > int.MaxValue)
                    {
                        Debug.LogError($"Failed to import file '{assetPath}': file exceeds maximum supported size.");
                        return null;
                    }

                    fileLength = (int)fs.Length;
                    fileBuffer = ArrayPool<byte>.Shared.Rent(fileLength);
                    int offset = 0;
                    while (offset < fileLength)
                    {
                        int read = fs.Read(fileBuffer, offset, fileLength - offset);
                        if (read <= 0)
                            break;
                        offset += read;
                    }
                    fileLength = offset;
                }

                asepriteFile = new AsepriteFile();
                using var ms = new MemoryStream(fileBuffer, 0, fileLength, writable: false);
                using var reader = new BinaryReader(ms);

                if (!asepriteFile.ReadHeader(reader))
                {
                    asepriteFile.Dispose();
                    Debug.LogError($"Failed to import file '{assetPath}': invalid Aseprite header or magic number.");
                    return null;
                }

                bool hasLayerUuids = (asepriteFile.headerFlags & AsepriteFile.HeaderFlagLayersHaveUuid) != 0;
                CompositePalette compositePalette = null;
                bool hasModernPalette = false;
                var chunkHeader = new ChunkHeader();
                bool abortFile = false;

                for (int f = 0; f < asepriteFile.noOfFrames && !abortFile; f++)
                {
                    var frame = new FrameData();
                    if (!frame.ReadHeader(reader))
                    {
                        frame.Dispose();
                        asepriteFile.Dispose();
                        Debug.LogError($"Failed to import file '{assetPath}': invalid or truncated frame header at frame {f}.");
                        return null;
                    }
                    asepriteFile.AddFrame(frame);

                    for (uint c = 0; c < frame.chunkCount; c++)
                    {
                        if (reader.BaseStream.Position + ChunkHeader.stride > reader.BaseStream.Length)
                        {
                            Debug.LogError($"Failed to import file '{assetPath}': truncated chunk header at frame {f}, chunk {c}.");
                            asepriteFile.Dispose();
                            return null;
                        }

                        chunkHeader.Read(reader);
                        if (chunkHeader.chunkSize < ChunkHeader.stride)
                        {
                            Debug.LogError($"Failed to import file '{assetPath}': invalid chunk size {chunkHeader.chunkSize}.");
                            asepriteFile.Dispose();
                            return null;
                        }

                        BaseChunk chunk = CreateChunk(
                            chunkHeader.chunkType,
                            chunkHeader.chunkSize,
                            asepriteFile.colorDepth,
                            compositePalette,
                            asepriteFile.alphaPaletteEntry,
                            hasLayerUuids);

                        if (chunk == null)
                        {
                            Debug.LogWarning($"Unrecognized Aseprite chunk type 0x{(ushort)chunkHeader.chunkType:X4} in '{assetPath}'; stopping further chunk parsing.");
                            abortFile = true;
                            break;
                        }

                        if (!chunk.Read(reader))
                        {
                            chunk.Dispose();
                            frame.AddChunk(new NoneChunk(chunkHeader.chunkSize));
                            continue;
                        }

                        frame.AddChunk(chunk);

                        if (chunk is PaletteChunk paletteChunk)
                        {
                            if (!hasModernPalette)
                            {
                                compositePalette = new CompositePalette();
                                hasModernPalette = true;
                            }
                            compositePalette.ApplyModernPalette(paletteChunk);
                        }
                        else if (chunk is OldPaletteChunk oldPaletteChunk && !hasModernPalette)
                        {
                            if (compositePalette == null)
                                compositePalette = new CompositePalette();
                            compositePalette.ApplyOldPalette(oldPaletteChunk);
                        }
                        else if (chunk is UserDataChunk userDataChunk)
                        {
                            var chunks = frame.internalChunks;
                            for (int prev = chunks.Count - 2; prev >= 0; prev--)
                            {
                                if (chunks[prev] is UserDataChunk)
                                    continue;
                                if (chunks[prev] is CellChunk prevCell)
                                    prevCell.dataChunk = userDataChunk;
                                break;
                            }
                        }
                    }
                }

                return asepriteFile;
            }
            catch (Exception ex)
            {
                asepriteFile?.Dispose();
                Debug.LogError($"Failed to import file '{assetPath}': {ex.Message}");
                return null;
            }
            finally
            {
                if (fileBuffer != null)
                    ArrayPool<byte>.Shared.Return(fileBuffer);
            }
        }

        private static BaseChunk CreateChunk(
            ChunkTypes type,
            uint chunkSize,
            ushort colorDepth,
            IPaletteProvider paletteProvider,
            byte alphaPaletteEntry,
            bool hasLayerUuids)
        {
            switch (type)
            {
                case ChunkTypes.None:
                    return new NoneChunk(chunkSize);
                case ChunkTypes.OldPalette:
                    return new OldPaletteChunk(chunkSize);
                case ChunkTypes.OldPalette2:
                    return new OldPaletteChunk2(chunkSize);
                case ChunkTypes.Layer:
                    return new LayerChunk(chunkSize, hasLayerUuids);
                case ChunkTypes.Cell:
                    return new CellChunk(chunkSize, colorDepth, paletteProvider, alphaPaletteEntry);
                case ChunkTypes.CellExtra:
                    return new CellExtra(chunkSize);
                case ChunkTypes.ColorProfile:
                    return new ColorProfileChunk(chunkSize);
                case ChunkTypes.ExternalFiles:
                    return new ExternalFilesChunk(chunkSize);
                case ChunkTypes.Mask:
                    return new MaskChunk(chunkSize);
                case ChunkTypes.Path:
                    return new PathChunk(chunkSize);
                case ChunkTypes.Tags:
                    return new TagsChunk(chunkSize);
                case ChunkTypes.Palette:
                    return new PaletteChunk(chunkSize);
                case ChunkTypes.UserData:
                    return new UserDataChunk(chunkSize);
                case ChunkTypes.Slice:
                    return new SliceChunk(chunkSize);
                case ChunkTypes.Tileset:
                    return new TilesetChunk(chunkSize);
                default:
                    return null;
            }
        }
    }
}
#endif
