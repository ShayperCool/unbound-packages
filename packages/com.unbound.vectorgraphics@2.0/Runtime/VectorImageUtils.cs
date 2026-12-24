// Clean-room Unbound VectorGraphics UIElements VectorImage Utilities (MIT License)
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace Unity.VectorGraphics
{
    internal static class VectorImageUtils
    {
        internal static VectorImage MakeVectorImageAsset(
            List<VectorUtils.Geometry> geoms,
            ushort gradientResolution,
            out Texture2D texAtlas)
        {
            texAtlas = null;
            if (geoms == null || geoms.Count == 0)
            {
                return InternalBridge.BuildVectorImage(null, null, null, null, Vector2.zero);
            }

            bool linear = QualitySettings.activeColorSpace == ColorSpace.Linear;
            VectorUtils.TextureAtlas atlas = VectorUtils.GenerateAtlas(
                geoms, gradientResolution, generatePOTTexture: true, encodeSettings: false, linear: linear);
            VectorUtils.FillUVs(geoms, atlas);
            texAtlas = atlas != null ? atlas.Texture : null;

            Rect bounds = VectorUtils.ComputeGeometriesWorldBounds(geoms);
            int totalVerts = 0;
            int totalIndices = 0;
            for (int g = 0; g < geoms.Count; g++)
            {
                var geom = geoms[g];
                if (geom == null || geom.Vertices == null || geom.Indices == null)
                    continue;
                if (totalVerts + geom.Vertices.Length > 65535)
                    break;
                totalVerts += geom.Vertices.Length;
                totalIndices += geom.Indices.Length;
            }

            var verts = new VectorImageVertexData[totalVerts];
            var indices = new ushort[totalIndices];
            int vCursor = 0;
            int iCursor = 0;

            for (int g = 0; g < geoms.Count; g++)
            {
                var geom = geoms[g];
                if (geom == null || geom.Vertices == null || geom.Indices == null)
                    continue;
                if (vCursor + geom.Vertices.Length > totalVerts)
                    break;

                Matrix2D xform = geom.WorldTransform;
                Color32 c32 = geom.Color;
                Vector2[] gUVs = geom.UVs;
                bool gHasUV = gUVs != null && gUVs.Length == geom.Vertices.Length;
                uint settingIndex = (uint)Mathf.Max(0, geom.SettingIndex);
                int baseV = vCursor;

                for (int v = 0; v < geom.Vertices.Length; v++)
                {
                    Vector2 wp = xform.MultiplyPoint(geom.Vertices[v]);
                    verts[vCursor++] = new VectorImageVertexData
                    {
                        Position = new Vector3(wp.x - bounds.xMin, wp.y - bounds.yMin, 0f),
                        Tint = c32,
                        UV = gHasUV ? gUVs[v] : Vector2.zero,
                        SettingIndex = settingIndex
                    };
                }

                for (int i = 0; i < geom.Indices.Length; i++)
                {
                    indices[iCursor++] = (ushort)(baseV + geom.Indices[i]);
                }
            }

            VectorImageGradientSettingData[] settings = null;
            if (atlas != null && atlas.Entries != null && atlas.Entries.Count > 0)
            {
                settings = new VectorImageGradientSettingData[atlas.Entries.Count];
                for (int i = 0; i < atlas.Entries.Count; i++)
                {
                    var item = atlas.Entries[i];
                    var s = new VectorImageGradientSettingData
                    {
                        Location = new RectInt(
                            Mathf.RoundToInt(item.Position.x),
                            Mathf.RoundToInt(item.Position.y),
                            Mathf.RoundToInt(item.Size.x),
                            Mathf.RoundToInt(item.Size.y))
                    };
                    if (item.Fill is GradientFill gf)
                    {
                        s.GradientType = gf.Type == GradientFillType.Radial ? 1 : 0;
                        s.AddressMode = (int)gf.Addressing;
                        s.RadialFocus = gf.RadialFocus;
                    }
                    else if (item.Fill is TextureFill tf)
                    {
                        s.GradientType = 0;
                        s.AddressMode = (int)tf.Addressing;
                    }
                    settings[i] = s;
                }
            }

            return InternalBridge.BuildVectorImage(texAtlas, verts, indices, settings, bounds.size);
        }
    }
}
