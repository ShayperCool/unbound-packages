// Clean-room Unbound VectorGraphics Atlas Packing, Mesh & Sprite Builders (MIT License)
using System;
using System.Collections.Generic;
using Unity.Collections;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.U2D;

namespace Unity.VectorGraphics
{
    public static partial class VectorUtils
    {
        private sealed class AtlasFillComparer : IEqualityComparer<IFill>
        {
            public static readonly AtlasFillComparer Instance = new AtlasFillComparer();

            public bool Equals(IFill x, IFill y)
            {
                if (ReferenceEquals(x, y))
                    return true;
                if (x == null || y == null || x.GetType() != y.GetType())
                    return false;

                if (x is GradientFill gx && y is GradientFill gy)
                {
                    if (gx.Type != gy.Type || gx.Addressing != gy.Addressing || gx.RadialFocus != gy.RadialFocus)
                        return false;
                    var sx = gx.Stops;
                    var sy = gy.Stops;
                    if (ReferenceEquals(sx, sy))
                        return true;
                    if (sx == null || sy == null || sx.Length != sy.Length)
                        return false;
                    for (int i = 0; i < sx.Length; i++)
                    {
                        if (sx[i].StopPercentage != sy[i].StopPercentage || sx[i].Color != sy[i].Color)
                            return false;
                    }
                    return true;
                }

                if (x is TextureFill tx && y is TextureFill ty)
                {
                    return tx.Addressing == ty.Addressing && ReferenceEquals(tx.Texture, ty.Texture);
                }

                return false;
            }

            public int GetHashCode(IFill obj)
            {
                if (obj == null)
                    return 0;

                unchecked
                {
                    if (obj is GradientFill g)
                    {
                        int h = ((int)g.Type * 397) ^ (int)g.Addressing;
                        h = (h * 397) ^ g.RadialFocus.GetHashCode();
                        if (g.Stops != null)
                        {
                            h = (h * 397) ^ g.Stops.Length;
                            for (int i = 0; i < g.Stops.Length; i++)
                            {
                                h = (h * 397) ^ g.Stops[i].StopPercentage.GetHashCode();
                                h = (h * 397) ^ g.Stops[i].Color.GetHashCode();
                            }
                        }
                        return h;
                    }

                    if (obj is TextureFill t)
                    {
                        int h = (int)t.Addressing * 397;
                        if (t.Texture != null)
                            h ^= t.Texture.GetHashCode();
                        return h;
                    }

                    return obj.GetHashCode();
                }
            }
        }

        public static TextureAtlas GenerateAtlas(
            IEnumerable<Geometry> geoms,
            uint rasterSize,
            bool generatePOTTexture = true,
            bool encodeSettings = true,
            bool linear = true)
        {
            if (geoms == null)
                return null;

            int gradRes = Mathf.Clamp((int)rasterSize, 2, 4096);
            var uniqueFills = new List<IFill>();
            var fillSet = new HashSet<IFill>(AtlasFillComparer.Instance);

            foreach (Geometry g in geoms)
            {
                if (g == null || g.Fill == null)
                    continue;

                if (g.Fill is GradientFill || g.Fill is TextureFill)
                {
                    if (fillSet.Add(g.Fill))
                        uniqueFills.Add(g.Fill);
                }
            }

            if (uniqueFills.Count == 0)
                return null;

            // Entry 0 is always the reserved white fallback for solid fills sharing the atlas
            int totalEntries = uniqueFills.Count + 1;
            int settingCols = encodeSettings ? 3 : 0;

            var entries = new List<PackRectItem>(totalEntries);
            // Simple shelf-based rectangle packing to the right of control columns
            int shelfX = settingCols;
            int shelfY = 0;
            int shelfH = 0;
            int maxWidth = settingCols;

            // Determine target packing width
            int targetWidth = settingCols + gradRes;
            for (int i = 0; i < uniqueFills.Count; i++)
            {
                if (uniqueFills[i] is TextureFill tf && tf.Texture != null)
                {
                    targetWidth = Mathf.Max(targetWidth, settingCols + tf.Texture.width);
                }
            }
            if (generatePOTTexture)
                targetWidth = Mathf.NextPowerOfTwo(targetWidth);

            // Entry 0: 1x1 white texel
            entries.Add(new PackRectItem
            {
                Position = new Vector2(shelfX, shelfY),
                Size = new Vector2(1, 1),
                Rotated = false,
                Fill = null
            });
            shelfX += 2; // 1px padding to avoid bilinear bleed
            shelfH = Mathf.Max(shelfH, 2);
            maxWidth = Mathf.Max(maxWidth, shelfX);

            for (int i = 0; i < uniqueFills.Count; i++)
            {
                IFill fill = uniqueFills[i];
                int w, h;
                if (fill is GradientFill)
                {
                    w = gradRes;
                    h = 1;
                }
                else
                {
                    var tf = (TextureFill)fill;
                    w = tf.Texture != null ? tf.Texture.width : 1;
                    h = tf.Texture != null ? tf.Texture.height : 1;
                }

                if (shelfX + w > targetWidth && shelfX > settingCols)
                {
                    shelfX = settingCols;
                    shelfY += shelfH;
                    shelfH = 0;
                }

                entries.Add(new PackRectItem
                {
                    Position = new Vector2(shelfX, shelfY),
                    Size = new Vector2(w, h),
                    Rotated = false,
                    Fill = fill
                });

                shelfX += w + 1;
                shelfH = Mathf.Max(shelfH, h + 1);
                maxWidth = Mathf.Max(maxWidth, shelfX);
            }

            int rawHeight = Mathf.Max(shelfY + shelfH, encodeSettings ? totalEntries : 1);
            int rawWidth = Mathf.Max(maxWidth, settingCols + 1);

            int texW = generatePOTTexture ? Mathf.NextPowerOfTwo(rawWidth) : rawWidth;
            int texH = generatePOTTexture ? Mathf.NextPowerOfTwo(rawHeight) : rawHeight;

            var pixels = new Color32[texW * texH];

            // Write entry 0 (white fallback)
            {
                int px = (int)entries[0].Position.x;
                int py = (int)entries[0].Position.y;
                pixels[py * texW + px] = new Color32(255, 255, 255, 255);
            }

            // Rasterize gradient ramps and copy texture fills
            for (int e = 1; e < entries.Count; e++)
            {
                PackRectItem item = entries[e];
                int px = (int)item.Position.x;
                int py = (int)item.Position.y;
                int w = (int)item.Size.x;
                int h = (int)item.Size.y;

                if (item.Fill is GradientFill gf)
                {
                    RasterizeGradientRow(gf, pixels, texW, px, py, w);
                }
                else if (item.Fill is TextureFill tf && tf.Texture != null)
                {
                    CopyTextureIntoAtlas(tf.Texture, pixels, texW, px, py, w, h);
                }
            }

            // Encode 3-texel control rows in columns 0, 1, 2
            if (encodeSettings)
            {
                for (int row = 0; row < entries.Count; row++)
                {
                    PackRectItem item = entries[row];
                    byte gradType = 0;
                    byte addressMode = (byte)AddressMode.Clamp;
                    byte focusX = 128;
                    byte focusY = 128;

                    if (item.Fill is GradientFill gf)
                    {
                        gradType = gf.Type == GradientFillType.Radial ? (byte)1 : (byte)0;
                        addressMode = (byte)gf.Addressing;
                        focusX = (byte)Mathf.Clamp(Mathf.RoundToInt((gf.RadialFocus.x + 1f) * 0.5f * 255f), 0, 255);
                        focusY = (byte)Mathf.Clamp(Mathf.RoundToInt((gf.RadialFocus.y + 1f) * 0.5f * 255f), 0, 255);
                    }
                    else if (item.Fill is TextureFill tf)
                    {
                        gradType = 0;
                        addressMode = (byte)tf.Addressing;
                    }

                    int posX = (int)item.Position.x;
                    int posY = (int)item.Position.y;
                    int spanX = Mathf.Max(0, (int)item.Size.x - 1);
                    int spanY = Mathf.Max(0, (int)item.Size.y - 1);

                    int rowOffset = row * texW;
                    pixels[rowOffset + 0] = new Color32(gradType, addressMode, focusX, focusY);
                    pixels[rowOffset + 1] = new Color32((byte)(posX / 255), (byte)(posX % 255), (byte)(posY / 255), (byte)(posY % 255));
                    pixels[rowOffset + 2] = new Color32((byte)(spanX / 255), (byte)(spanX % 255), (byte)(spanY / 255), (byte)(spanY % 255));
                }
            }

            var tex = new Texture2D(texW, texH, TextureFormat.RGBA32, false, linear)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };
            tex.SetPixels32(pixels);
            tex.Apply(updateMipmaps: false, makeNoLongerReadable: true);

            return new TextureAtlas
            {
                Texture = tex,
                Entries = entries
            };
        }

        private static void RasterizeGradientRow(GradientFill gf, Color32[] pixels, int texW, int px, int py, int width)
        {
            GradientStop[] stops = gf.Stops;
            if (stops == null || stops.Length == 0)
            {
                for (int x = 0; x < width; x++)
                    pixels[py * texW + px + x] = new Color32(255, 255, 255, 255);
                return;
            }

            // Copy & stably sort stops by StopPercentage (preserves declared order on equal hard-step stops)
            var sorted = new GradientStop[stops.Length];
            Array.Copy(stops, sorted, stops.Length);
            for (int i = 1; i < sorted.Length; i++)
            {
                GradientStop key = sorted[i];
                int j = i - 1;
                while (j >= 0 && sorted[j].StopPercentage > key.StopPercentage)
                {
                    sorted[j + 1] = sorted[j];
                    j--;
                }
                sorted[j + 1] = key;
            }

            int rowBase = py * texW + px;
            float invDenom = width > 1 ? 1f / (width - 1) : 0f;

            for (int x = 0; x < width; x++)
            {
                float t = x * invDenom;
                Color c = EvaluateStops(sorted, t);
                pixels[rowBase + x] = new Color32(
                    (byte)Mathf.Clamp(Mathf.RoundToInt(c.r * 255f), 0, 255),
                    (byte)Mathf.Clamp(Mathf.RoundToInt(c.g * 255f), 0, 255),
                    (byte)Mathf.Clamp(Mathf.RoundToInt(c.b * 255f), 0, 255),
                    (byte)Mathf.Clamp(Mathf.RoundToInt(c.a * 255f), 0, 255));
            }
        }

        private static Color EvaluateStops(GradientStop[] sorted, float t)
        {
            if (sorted.Length == 1 || t <= sorted[0].StopPercentage)
                return sorted[0].Color;

            int last = sorted.Length - 1;
            if (t >= sorted[last].StopPercentage)
                return sorted[last].Color;

            for (int i = 0; i < last; i++)
            {
                float t0 = sorted[i].StopPercentage;
                float t1 = sorted[i + 1].StopPercentage;
                if (t >= t0 && t <= t1)
                {
                    float span = t1 - t0;
                    float frac = span > 1e-6f ? (t - t0) / span : 0f;
                    return Color.Lerp(sorted[i].Color, sorted[i + 1].Color, frac);
                }
            }

            return sorted[last].Color;
        }

        private static void CopyTextureIntoAtlas(Texture2D src, Color32[] dst, int dstW, int px, int py, int w, int h)
        {
            Color32[] srcPixels = null;
            if (src.isReadable)
            {
                srcPixels = src.GetPixels32();
            }
            else
            {
                // GPU readback fallback for non-readable textures
                var rt = RenderTexture.GetTemporary(w, h, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Default);
                var prev = RenderTexture.active;
                try
                {
                    Graphics.Blit(src, rt);
                    RenderTexture.active = rt;
                    var tmp = new Texture2D(w, h, TextureFormat.RGBA32, false);
                    tmp.ReadPixels(new Rect(0, 0, w, h), 0, 0, false);
                    tmp.Apply(false, false);
                    srcPixels = tmp.GetPixels32();
                    UnityEngine.Object.DestroyImmediate(tmp);
                }
                finally
                {
                    RenderTexture.active = prev;
                    RenderTexture.ReleaseTemporary(rt);
                }
            }

            if (srcPixels == null)
                return;

            for (int y = 0; y < h; y++)
            {
                int srcRow = y * w;
                int dstRow = (py + y) * dstW + px;
                for (int x = 0; x < w; x++)
                {
                    dst[dstRow + x] = srcPixels[srcRow + x];
                }
            }
        }

        public static void FillUVs(IEnumerable<Geometry> geoms, TextureAtlas texAtlas)
        {
            if (geoms == null)
                return;

            Dictionary<IFill, int> entryLookup = null;
            if (texAtlas != null && texAtlas.Entries != null && texAtlas.Entries.Count > 1)
            {
                entryLookup = new Dictionary<IFill, int>(texAtlas.Entries.Count, AtlasFillComparer.Instance);
                for (int e = 1; e < texAtlas.Entries.Count; e++)
                {
                    IFill ef = texAtlas.Entries[e].Fill;
                    if (ef != null && !entryLookup.ContainsKey(ef))
                        entryLookup[ef] = e;
                }
            }

            foreach (Geometry g in geoms)
            {
                if (g == null || g.Vertices == null)
                    continue;

                int settingIndex = 0;
                if (entryLookup != null && g.Fill != null &&
                    (g.Fill is GradientFill || g.Fill is TextureFill) &&
                    entryLookup.TryGetValue(g.Fill, out int foundIdx))
                {
                    settingIndex = foundIdx;
                }

                g.SettingIndex = settingIndex;
                int vCount = g.Vertices.Length;
                if (g.UVs == null || g.UVs.Length != vCount)
                    g.UVs = new Vector2[vCount];

                if (settingIndex == 0)
                {
                    for (int i = 0; i < vCount; i++)
                        g.UVs[i] = Vector2.zero;
                    continue;
                }

                Rect bounds = g.UnclippedBounds;
                if (bounds.width <= Epsilon || bounds.height <= Epsilon)
                    bounds = Bounds(g.Vertices);

                float invW = bounds.width > Epsilon ? 1f / bounds.width : 0f;
                float invH = bounds.height > Epsilon ? 1f / bounds.height : 0f;
                Matrix2D fillTransform = g.FillTransform;

                for (int i = 0; i < vCount; i++)
                {
                    Vector2 v = g.Vertices[i];
                    var norm = new Vector2((v.x - bounds.xMin) * invW, (v.y - bounds.yMin) * invH);
                    g.UVs[i] = fillTransform.MultiplyPoint(norm);
                }
            }
        }

        public static TextureAtlas GenerateAtlasAndFillUVs(IEnumerable<Geometry> geoms, uint rasterSize)
        {
            TextureAtlas atlas = GenerateAtlas(geoms, rasterSize, generatePOTTexture: true, encodeSettings: true, linear: true);
            FillUVs(geoms, atlas);
            return atlas;
        }

        public static void FillMesh(Mesh mesh, List<Geometry> geoms, float svgPixelsPerUnit, bool flipYAxis = false)
        {
            if (mesh == null)
                return;

            mesh.Clear();
            if (geoms == null || geoms.Count == 0)
                return;

            float invPpu = svgPixelsPerUnit > 0f ? 1f / svgPixelsPerUnit : 1f;
            int totalVerts = 0;
            int totalIndices = 0;
            bool hasAtlasUVs = false;

            for (int g = 0; g < geoms.Count; g++)
            {
                Geometry geom = geoms[g];
                if (geom == null || geom.Vertices == null || geom.Indices == null)
                    continue;
                totalVerts += geom.Vertices.Length;
                totalIndices += geom.Indices.Length;
                if (geom.UVs != null && geom.UVs.Length == geom.Vertices.Length)
                    hasAtlasUVs = true;
            }

            if (totalVerts == 0 || totalIndices == 0)
                return;

            Rect bounds = ComputeGeometriesWorldBounds(geoms);
            float ySum = bounds.yMin + bounds.yMax;

            var vertices = new Vector3[totalVerts];
            var colors = new Color32[totalVerts];
            var uv0 = new Vector2[totalVerts];
            var uv2 = hasAtlasUVs ? new Vector2[totalVerts] : null;
            var triangles = new int[totalIndices];

            int vCursor = 0;
            int iCursor = 0;

            for (int g = 0; g < geoms.Count; g++)
            {
                Geometry geom = geoms[g];
                if (geom == null || geom.Vertices == null || geom.Indices == null)
                    continue;

                Matrix2D xform = geom.WorldTransform;
                Color32 c32 = geom.Color;
                Vector2[] gUVs = geom.UVs;
                bool gHasUV = gUVs != null && gUVs.Length == geom.Vertices.Length;
                Vector2 settingVec = new Vector2(geom.SettingIndex, 0f);
                int baseV = vCursor;

                for (int v = 0; v < geom.Vertices.Length; v++)
                {
                    Vector2 wp = xform.MultiplyPoint(geom.Vertices[v]);
                    if (flipYAxis)
                        wp.y = ySum - wp.y;
                    vertices[vCursor] = new Vector3(wp.x * invPpu, wp.y * invPpu, 0f);
                    colors[vCursor] = c32;
                    uv0[vCursor] = gHasUV ? gUVs[v] : Vector2.zero;
                    if (uv2 != null)
                        uv2[vCursor] = settingVec;
                    vCursor++;
                }

                for (int i = 0; i < geom.Indices.Length; i++)
                {
                    triangles[iCursor++] = baseV + geom.Indices[i];
                }
            }

            if (totalVerts > 65535)
                mesh.indexFormat = IndexFormat.UInt32;

            mesh.vertices = vertices;
            mesh.colors32 = colors;
            mesh.uv = uv0;
            if (uv2 != null)
                mesh.uv3 = uv2;
            mesh.triangles = triangles;
            mesh.RecalculateBounds();
        }

        public static Sprite BuildSprite(
            List<Geometry> geoms,
            float svgPixelsPerUnit,
            Alignment alignment,
            Vector2 customPivot,
            ushort gradientResolution,
            bool flipYAxis = false)
        {
            Rect bounds = ComputeGeometriesWorldBounds(geoms);
            return BuildSprite(geoms, bounds, svgPixelsPerUnit, alignment, customPivot, gradientResolution, flipYAxis);
        }

        public static Sprite BuildSprite(
            List<Geometry> geoms,
            Rect rect,
            float svgPixelsPerUnit,
            Alignment alignment,
            Vector2 customPivot,
            ushort gradientResolution,
            bool flipYAxis = false)
        {
            float ppu = svgPixelsPerUnit > 0f ? svgPixelsPerUnit : 100f;
            float w = Mathf.Max(0f, rect.width);
            float h = Mathf.Max(0f, rect.height);
            Vector2 pivotNorm = ComputeAlignmentPivot(alignment, customPivot, rect, flipYAxis);
            Rect spriteRect = new Rect(0f, 0f, w, h);

            if (geoms == null || geoms.Count == 0)
            {
                return InternalBridge.CreateSprite(spriteRect, pivotNorm, ppu, null);
            }

            TextureAtlas atlas = GenerateAtlasAndFillUVs(geoms, gradientResolution);
            Texture2D atlasTex = atlas != null ? atlas.Texture : null;

            int totalVerts = 0;
            int totalIndices = 0;
            for (int g = 0; g < geoms.Count; g++)
            {
                Geometry geom = geoms[g];
                if (geom == null || geom.Vertices == null || geom.Indices == null)
                    continue;
                if (totalVerts + geom.Vertices.Length > 65535)
                    break;
                totalVerts += geom.Vertices.Length;
                totalIndices += geom.Indices.Length;
            }

            Sprite sprite = InternalBridge.CreateSprite(spriteRect, pivotNorm, ppu, atlasTex);
            if (totalVerts == 0 || totalIndices == 0)
                return sprite;

            float invPpu = 1f / ppu;
            Vector2 pivotPx = new Vector2(pivotNorm.x * w, pivotNorm.y * h);

            var posArr = new NativeArray<Vector3>(totalVerts, Allocator.Temp);
            var colArr = new NativeArray<Color32>(totalVerts, Allocator.Temp);
            var idxArr = new NativeArray<ushort>(totalIndices, Allocator.Temp);
            NativeArray<Vector2> uv0Arr = default;
            NativeArray<Vector2> uv2Arr = default;
            if (atlasTex != null)
            {
                uv0Arr = new NativeArray<Vector2>(totalVerts, Allocator.Temp);
                uv2Arr = new NativeArray<Vector2>(totalVerts, Allocator.Temp);
            }

            try
            {
                int vCursor = 0;
                int iCursor = 0;

                for (int g = 0; g < geoms.Count; g++)
                {
                    Geometry geom = geoms[g];
                    if (geom == null || geom.Vertices == null || geom.Indices == null)
                        continue;
                    if (vCursor + geom.Vertices.Length > totalVerts)
                        break;

                    Matrix2D xform = geom.WorldTransform;
                    Color32 c32 = geom.Color;
                    Vector2[] gUVs = geom.UVs;
                    bool gHasUV = gUVs != null && gUVs.Length == geom.Vertices.Length;
                    Vector2 settingVec = new Vector2(geom.SettingIndex, 0f);
                    int baseV = vCursor;

                    for (int v = 0; v < geom.Vertices.Length; v++)
                    {
                        Vector2 wp = xform.MultiplyPoint(geom.Vertices[v]);
                        float rx = wp.x - rect.xMin;
                        float ry = flipYAxis ? (h - (wp.y - rect.yMin)) : (wp.y - rect.yMin);
                        posArr[vCursor] = new Vector3((rx - pivotPx.x) * invPpu, (ry - pivotPx.y) * invPpu, 0f);
                        colArr[vCursor] = c32;
                        if (atlasTex != null)
                        {
                            uv0Arr[vCursor] = gHasUV ? gUVs[v] : Vector2.zero;
                            uv2Arr[vCursor] = settingVec;
                        }
                        vCursor++;
                    }

                    for (int i = 0; i < geom.Indices.Length; i++)
                    {
                        idxArr[iCursor++] = (ushort)(baseV + geom.Indices[i]);
                    }
                }

                sprite.SetVertexCount(totalVerts);
                sprite.SetVertexAttribute(VertexAttribute.Position, posArr);
                sprite.SetVertexAttribute(VertexAttribute.Color, colArr);
                if (atlasTex != null)
                {
                    sprite.SetVertexAttribute(VertexAttribute.TexCoord0, uv0Arr);
                    sprite.SetVertexAttribute(VertexAttribute.TexCoord2, uv2Arr);
                }
                sprite.SetIndices(idxArr);
            }
            finally
            {
                if (posArr.IsCreated) posArr.Dispose();
                if (colArr.IsCreated) colArr.Dispose();
                if (idxArr.IsCreated) idxArr.Dispose();
                if (uv0Arr.IsCreated) uv0Arr.Dispose();
                if (uv2Arr.IsCreated) uv2Arr.Dispose();
            }

            return sprite;
        }

        internal static Rect ComputeGeometriesWorldBounds(List<Geometry> geoms)
        {
            if (geoms == null || geoms.Count == 0)
                return Rect.zero;

            float minX = float.PositiveInfinity;
            float minY = float.PositiveInfinity;
            float maxX = float.NegativeInfinity;
            float maxY = float.NegativeInfinity;
            bool any = false;

            for (int g = 0; g < geoms.Count; g++)
            {
                Geometry geom = geoms[g];
                if (geom == null || geom.Vertices == null || geom.Vertices.Length == 0)
                    continue;
                Matrix2D xform = geom.WorldTransform;
                for (int v = 0; v < geom.Vertices.Length; v++)
                {
                    Vector2 p = xform.MultiplyPoint(geom.Vertices[v]);
                    if (p.x < minX) minX = p.x;
                    if (p.y < minY) minY = p.y;
                    if (p.x > maxX) maxX = p.x;
                    if (p.y > maxY) maxY = p.y;
                    any = true;
                }
            }

            return any ? Rect.MinMaxRect(minX, minY, maxX, maxY) : Rect.zero;
        }

        private static Vector2 ComputeAlignmentPivot(Alignment alignment, Vector2 customPivot, Rect rect, bool flipYAxis)
        {
            switch (alignment)
            {
                case Alignment.Center: return new Vector2(0.5f, 0.5f);
                case Alignment.TopLeft: return new Vector2(0f, 1f);
                case Alignment.TopCenter: return new Vector2(0.5f, 1f);
                case Alignment.TopRight: return new Vector2(1f, 1f);
                case Alignment.LeftCenter: return new Vector2(0f, 0.5f);
                case Alignment.RightCenter: return new Vector2(1f, 0.5f);
                case Alignment.BottomLeft: return new Vector2(0f, 0f);
                case Alignment.BottomCenter: return new Vector2(0.5f, 0f);
                case Alignment.BottomRight: return new Vector2(1f, 0f);
                case Alignment.Custom: return customPivot;
                case Alignment.SVGOrigin:
                    {
                        float px = rect.width > Epsilon ? -rect.xMin / rect.width : 0f;
                        float py = rect.height > Epsilon
                            ? (flipYAxis ? (rect.yMax / rect.height) : (-rect.yMin / rect.height))
                            : 0f;
                        return new Vector2(px, py);
                    }
                default:
                    return new Vector2(0.5f, 0.5f);
            }
        }
    }
}
