using UnityEngine;
using UnityEngine.Experimental.Rendering;

namespace UnityEditor.TerrainTools
{
    internal static class HeightmapUnpack
    {
        private static Material s_UnpackMaterial;

        public static GraphicsFormat unpackedFormat
        {
            get
            {
                if (SystemInfo.IsFormatSupported(GraphicsFormat.R16_UNorm, FormatUsage.Render))
                    return GraphicsFormat.R16_UNorm;
                if (SystemInfo.IsFormatSupported(GraphicsFormat.R32_SFloat, FormatUsage.Render))
                    return GraphicsFormat.R32_SFloat;
                if (SystemInfo.IsFormatSupported(GraphicsFormat.R16_SFloat, FormatUsage.Render))
                    return GraphicsFormat.R16_SFloat;
                return Terrain.heightmapFormat;
            }
        }

        public static Material material
        {
            get
            {
                if (s_UnpackMaterial == null)
                {
                    Shader shader = Shader.Find("Hidden/TerrainTools/HeightmapUnpack");
                    if (shader != null)
                    {
                        s_UnpackMaterial = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
                    }
                }
                return s_UnpackMaterial;
            }
        }

        public static void Blit(Texture source, RenderTexture dest)
        {
            if (source == null || dest == null)
                return;

            Material mat = material;
            if (mat != null)
                Graphics.Blit(source, dest, mat, 0);
            else
                Graphics.Blit(source, dest);
        }

        public static void PackBlit(Texture source, RenderTexture dest)
        {
            if (source == null || dest == null)
                return;

            Material mat = material;
            if (mat != null)
                Graphics.Blit(source, dest, mat, 1);
            else
                Graphics.Blit(source, dest);
        }
    }
}
