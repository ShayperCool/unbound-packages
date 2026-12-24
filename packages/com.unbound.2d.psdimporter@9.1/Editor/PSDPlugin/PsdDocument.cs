#if UNITY_EDITOR
using System;
using System.Buffers;
using System.Collections.Generic;
using System.IO;
using PhotoshopFile;
using Unity.Collections;
using UnityEngine;

namespace PDNWrapper
{
    internal enum LayerBlendMode
    {
        Normal,
        Multiply,
        Screen,
        Overlay,
        Darken,
        Lighten,
        ColorDodge,
        ColorBurn,
        HardLight,
        SoftLight,
        Difference,
        Exclusion
    }

    internal struct Size
    {
        public int Width;
        public int Height;

        public Size(int width, int height)
        {
            Width = width;
            Height = height;
        }
    }

    internal struct Rectangle
    {
        public int X;
        public int Y;
        public int Width;
        public int Height;

        public Rectangle(int x, int y, int width, int height)
        {
            X = x;
            Y = y;
            Width = width;
            Height = height;
        }

        public int Left => X;
        public int Top => Y;
        public int Right => X + Width;
        public int Bottom => Y + Height;
    }

    /// <summary>
    /// Owns a NativeArray&lt;Color32&gt; pixel buffer in Unity bottom-up row order.
    /// </summary>
    internal sealed class Surface : IDisposable
    {
        private NativeArray<Color32> m_Color;

        public int width { get; }
        public int height { get; }
        public NativeArray<Color32> color => m_Color;
        public bool IsCreated => m_Color.IsCreated;

        public Surface(int width, int height)
        {
            this.width = width;
            this.height = height;
            if (width > 0 && height > 0)
            {
                m_Color = new NativeArray<Color32>(checked(width * height), Allocator.Persistent, NativeArrayOptions.UninitializedMemory);
            }
        }

        public void Dispose()
        {
            if (m_Color.IsCreated)
                m_Color.Dispose();
        }
    }

    internal sealed class BitmapLayer : IDisposable
    {
        public string Name { get; set; } = string.Empty;
        public int LayerID { get; set; }
        public bool HasExplicitLayerID { get; set; }
        public bool Visible { get; set; } = true;
        public byte Opacity { get; set; } = 255;
        public bool IsGroup { get; set; }
        public LayerBlendMode BlendMode { get; set; } = LayerBlendMode.Normal;
        public Rectangle DocumentRect { get; set; }
        public RectInt UnityDocumentRect { get; set; }
        public BitmapLayer ParentLayer { get; set; }
        public List<BitmapLayer> ChildLayer { get; } = new List<BitmapLayer>();
        public Surface Surface { get; set; }

        public void Dispose()
        {
            if (Surface != null)
            {
                Surface.Dispose();
                Surface = null;
            }
            for (int i = 0; i < ChildLayer.Count; i++)
                ChildLayer[i]?.Dispose();
        }
    }

    internal sealed class Document : IDisposable
    {
        public int width { get; }
        public int height { get; }
        public PsdColorMode ColorMode { get; }
        public ushort BitDepth { get; }
        public List<BitmapLayer> Layers { get; } = new List<BitmapLayer>();

        public Document(int width, int height, PsdColorMode colorMode, ushort bitDepth)
        {
            this.width = width;
            this.height = height;
            ColorMode = colorMode;
            BitDepth = bitDepth;
        }

        public void Dispose()
        {
            for (int i = 0; i < Layers.Count; i++)
            {
                if (Layers[i] != null && Layers[i].Surface != null)
                {
                    Layers[i].Surface.Dispose();
                    Layers[i].Surface = null;
                }
            }
            Layers.Clear();
        }
    }
}

namespace PaintDotNet.Data.PhotoshopFileType
{
    using PDNWrapper;

    internal static class PsdLoad
    {
        /// <summary>
        /// Decodes a PSD (v1) or PSB (v2) stream into a Document with top-down layer hierarchy
        /// and Unity bottom-up Color32 surfaces. Does not close <paramref name="input"/>.
        /// </summary>
        private const long k_MaxPooledFileBytes = 64L * 1024L * 1024L;

        public static Document LoadFromFile(string filePath, bool decodeHiddenLayers = true)
        {
            byte[] rented = null;
            int fileLen = 0;
            try
            {
                using (var fs = new FileStream(filePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
                {
                    long len = fs.Length;
                    if (len <= k_MaxPooledFileBytes)
                    {
                        fileLen = (int)len;
                        rented = ArrayPool<byte>.Shared.Rent(Math.Max(1, fileLen));
                        int readTotal = 0;
                        while (readTotal < fileLen)
                        {
                            int n = fs.Read(rented, readTotal, fileLen - readTotal);
                            if (n <= 0)
                                break;
                            readTotal += n;
                        }
                        fileLen = readTotal;
                    }
                    else
                    {
                        return LoadInternal(new PsdBinaryReader(fs), decodeHiddenLayers);
                    }
                }

                return LoadInternal(new PsdBinaryReader(rented, fileLen), decodeHiddenLayers);
            }
            finally
            {
                if (rented != null)
                    ArrayPool<byte>.Shared.Return(rented);
            }
        }

        public static Document Load(Stream input, bool decodeHiddenLayers = true)
        {
            return LoadInternal(new PsdBinaryReader(input), decodeHiddenLayers);
        }

        private static Document LoadInternal(PsdBinaryReader reader, bool decodeHiddenLayers)
        {
            PsdFile psd = PsdFile.Parse(reader);
            var doc = new Document(psd.Width, psd.Height, psd.ColorMode, psd.BitDepth);

            try
            {
                if (psd.RawLayers.Count == 0)
                {
                    // Flat single-layer fallback using Merged Image Data section
                    var flat = new BitmapLayer
                    {
                        Name = "Background",
                        LayerID = 0,
                        HasExplicitLayerID = false,
                        Visible = true,
                        Opacity = 255,
                        IsGroup = false,
                        BlendMode = LayerBlendMode.Normal,
                        DocumentRect = new Rectangle(0, 0, psd.Width, psd.Height),
                        UnityDocumentRect = new RectInt(0, 0, psd.Width, psd.Height),
                        Surface = new Surface(psd.Width, psd.Height)
                    };
                    doc.Layers.Add(flat);
                    psd.DecodeMergedImageUnityBottomUp(reader, flat.Surface.color);
                    return doc;
                }

                // PSD stores layers bottom-to-top; iterate in reverse to build top-to-bottom document order.
                // In top-down order:
                //   OpenFolder (1) / ClosedFolder (2) starts a group scope and pushes onto groupStack.
                //   BoundingSectionDivider (3) closes the active group scope and pops groupStack.
                var groupStack = new Stack<BitmapLayer>();
                int fallbackId = 1;

                for (int i = psd.RawLayers.Count - 1; i >= 0; i--)
                {
                    PsdLayerRecord rec = psd.RawLayers[i];

                    if (rec.HasSectionDivider && rec.SectionDividerType == PsdSectionDividerType.BoundingSectionDivider)
                    {
                        if (groupStack.Count > 0)
                            groupStack.Pop();
                        continue;
                    }

                    bool isGroup = rec.HasSectionDivider &&
                                   (rec.SectionDividerType == PsdSectionDividerType.OpenFolder ||
                                    rec.SectionDividerType == PsdSectionDividerType.ClosedFolder);

                    BitmapLayer parent = groupStack.Count > 0 ? groupStack.Peek() : null;

                    int w = rec.Width;
                    int h = rec.Height;
                    int unityY = psd.Height - rec.Bottom;

                    var layer = new BitmapLayer
                    {
                        Name = rec.Name ?? string.Empty,
                        LayerID = rec.HasLayerId ? rec.LayerId : fallbackId++,
                        HasExplicitLayerID = rec.HasLayerId,
                        Visible = rec.IsVisible,
                        Opacity = rec.Opacity,
                        IsGroup = isGroup,
                        BlendMode = MapBlendMode(rec.BlendModeKey),
                        DocumentRect = new Rectangle(rec.Left, rec.Top, w, h),
                        UnityDocumentRect = new RectInt(rec.Left, unityY, w, h),
                        ParentLayer = parent
                    };

                    if (parent != null)
                        parent.ChildLayer.Add(layer);

                    doc.Layers.Add(layer);

                    if (isGroup)
                    {
                        groupStack.Push(layer);
                    }
                    else if (w > 0 && h > 0)
                    {
                        bool effectivelyVisible = IsEffectivelyVisible(layer);
                        if (decodeHiddenLayers || effectivelyVisible)
                        {
                            var surface = new Surface(w, h);
                            try
                            {
                                psd.DecodeLayerPixelsUnityBottomUp(reader, rec, surface.color);
                                layer.Surface = surface;
                            }
                            catch
                            {
                                surface.Dispose();
                                throw;
                            }
                        }
                    }
                }

                return doc;
            }
            catch
            {
                doc.Dispose();
                throw;
            }
        }

        private static bool IsEffectivelyVisible(BitmapLayer layer)
        {
            BitmapLayer cur = layer;
            while (cur != null)
            {
                if (!cur.Visible)
                    return false;
                cur = cur.ParentLayer;
            }
            return true;
        }

        private static LayerBlendMode MapBlendMode(uint key)
        {
            return key switch
            {
                0x6D756C20u => LayerBlendMode.Multiply,    // "mul "
                0x7363726Eu => LayerBlendMode.Screen,      // "scrn"
                0x6F766572u => LayerBlendMode.Overlay,     // "over"
                0x6461726Bu => LayerBlendMode.Darken,      // "dark"
                0x6C697465u => LayerBlendMode.Lighten,     // "lite"
                0x64697620u => LayerBlendMode.ColorDodge,  // "div "
                0x69646976u => LayerBlendMode.ColorBurn,   // "idiv"
                0x684C6974u => LayerBlendMode.HardLight,   // "hLit"
                0x734C6974u => LayerBlendMode.SoftLight,   // "sLit"
                0x64696666u => LayerBlendMode.Difference,  // "diff"
                0x736D7564u => LayerBlendMode.Exclusion,   // "smud"
                _ => LayerBlendMode.Normal
            };
        }
    }
}
#endif
