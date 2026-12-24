using System;
using System.IO;
using UnityEngine;

namespace UnityEditor.TerrainTools
{
    public static class DetailUtility
    {
        public static Texture2D GetDensityMapTexture(TerrainData tData, int detailLayer = 0)
        {
            if (tData == null)
                throw new ArgumentException("TerrainData cannot be null.", nameof(tData));

            int layerCount = tData.detailPrototypes != null ? tData.detailPrototypes.Length : 0;
            if (detailLayer < 0 || detailLayer >= layerCount)
                throw new ArgumentException($"Detail layer {detailLayer} is out of range [0, {layerCount}).", nameof(detailLayer));

            int w = tData.detailWidth;
            int h = tData.detailHeight;
            int[,] layer = tData.GetDetailLayer(0, 0, w, h, detailLayer);

            var tex = new Texture2D(w, h, TextureFormat.R8, false, true);
            var pixels = new Color[w * h];
            const float inv255 = 1f / 255f;
            for (int y = 0; y < h; y++)
            {
                int row = y * w;
                for (int x = 0; x < w; x++)
                {
                    float v = Mathf.Clamp01(layer[y, x] * inv255);
                    pixels[row + x] = new Color(v, v, v, 1f);
                }
            }
            tex.SetPixels(pixels);
            tex.Apply(false, false);
            return tex;
        }

        public static void SetDensityMap(TerrainData tData, in Texture2D texture, int detailLayer = 0, bool allowResample = true)
        {
            if (tData == null)
                throw new ArgumentException("TerrainData cannot be null.", nameof(tData));
            if (texture == null)
                throw new ArgumentException("Density texture cannot be null.", nameof(texture));

            int layerCount = tData.detailPrototypes != null ? tData.detailPrototypes.Length : 0;
            if (detailLayer < 0 || detailLayer >= layerCount)
                throw new ArgumentException($"Detail layer {detailLayer} is out of range [0, {layerCount}).", nameof(detailLayer));

            int w = tData.detailWidth;
            int h = tData.detailHeight;

            if ((texture.width != w || texture.height != h) && !allowResample)
            {
                throw new ArgumentException(
                    $"Texture dimensions ({texture.width}x{texture.height}) do not match terrain detail resolution ({w}x{h}) and allowResample is false.");
            }

            Texture2D readable = texture;
            bool createdTempTex = false;
            if (texture.width != w || texture.height != h || !texture.isReadable)
            {
                RenderTexture rt = RenderTexture.GetTemporary(w, h, 0, RenderTextureFormat.ARGB32);
                try
                {
                    Graphics.Blit(texture, rt);
                    readable = ReadRenderTexture(rt);
                    createdTempTex = true;
                }
                finally
                {
                    RenderTexture.ReleaseTemporary(rt);
                }
            }

            try
            {
                var map = new int[h, w];
                Color[] pixels = readable.GetPixels();
                for (int y = 0; y < h; y++)
                {
                    int row = y * w;
                    for (int x = 0; x < w; x++)
                    {
                        map[y, x] = Mathf.Clamp(Mathf.RoundToInt(pixels[row + x].r * 255f), 0, 255);
                    }
                }
                tData.SetDetailLayer(0, 0, detailLayer, map);
            }
            finally
            {
                if (createdTempTex && readable != null)
                    UnityEngine.Object.DestroyImmediate(readable);
            }
        }

        public static void SetDensityMap(TerrainData tData, RenderTexture rTexture, int detailLayer = 0)
        {
            if (tData == null)
                throw new ArgumentException("TerrainData cannot be null.", nameof(tData));
            if (rTexture == null)
                throw new ArgumentException("Density RenderTexture cannot be null.", nameof(rTexture));

            Texture2D tex = ReadRenderTexture(rTexture);
            try
            {
                SetDensityMap(tData, tex, detailLayer, allowResample: true);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(tex);
            }
        }

        public static void SetDensityMap(TerrainData tData, Material densityMaterial, int detailLayer = 0)
        {
            if (tData == null)
                throw new ArgumentException("TerrainData cannot be null.", nameof(tData));
            if (densityMaterial == null)
                throw new ArgumentException("Density Material cannot be null.", nameof(densityMaterial));

            int w = tData.detailWidth;
            int h = tData.detailHeight;
            RenderTexture rt = RenderTexture.GetTemporary(w, h, 0, RenderTextureFormat.ARGB32);
            try
            {
                densityMaterial.SetTexture("_Height", tData.heightmapTexture);
                Texture2D[] alphas = tData.alphamapTextures;
                if (alphas != null)
                {
                    if (alphas.Length > 0) densityMaterial.SetTexture("_Control0", alphas[0]);
                    if (alphas.Length > 1) densityMaterial.SetTexture("_Control1", alphas[1]);
                }
                Graphics.Blit(Texture2D.whiteTexture, rt, densityMaterial);
                SetDensityMap(tData, rt, detailLayer);
            }
            finally
            {
                RenderTexture.ReleaseTemporary(rt);
            }
        }

        public static void SaveDensityMap(Terrain terrain, DefaultAsset folder, int detailLayer)
        {
            string folderPath = ValidateFolder(folder);
            SaveDensityMapToFolder(terrain, folderPath, detailLayer);
        }

        public static void SaveAllDensityMaps(Terrain terrain, string folderName)
        {
            string folderPath = ValidateFolderPath(folderName);
            if (terrain == null || terrain.terrainData == null)
                throw new ArgumentException("Terrain and TerrainData must be non-null.", nameof(terrain));

            int count = terrain.terrainData.detailPrototypes != null ? terrain.terrainData.detailPrototypes.Length : 0;
            for (int i = 0; i < count; i++)
                SaveDensityMapToFolder(terrain, folderPath, i);
        }

        public static void SaveAllDensityMaps(Terrain terrain, DefaultAsset folder)
        {
            SaveAllDensityMaps(terrain, ValidateFolder(folder));
        }

        public static bool LoadDensityMap(Terrain terrain, string folderName, int detailLayer)
        {
            string folderPath = ValidateFolderPath(folderName);
            if (terrain == null || terrain.terrainData == null)
                throw new ArgumentException("Terrain and TerrainData must be non-null.", nameof(terrain));

            string filePath = Path.Combine(folderPath, $"{terrain.name}_DetailLayer_{detailLayer}.png");
            if (!File.Exists(filePath))
                return false;

            byte[] bytes = File.ReadAllBytes(filePath);
            var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false, true);
            try
            {
                if (!tex.LoadImage(bytes))
                    return false;
                SetDensityMap(terrain.terrainData, tex, detailLayer, allowResample: true);
                return true;
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(tex);
            }
        }

        public static bool LoadDensityMap(Terrain terrain, DefaultAsset folder, int detailLayer)
        {
            return LoadDensityMap(terrain, ValidateFolder(folder), detailLayer);
        }

        public static void LoadDensityMaps(Terrain terrain, string folderName)
        {
            string folderPath = ValidateFolderPath(folderName);
            if (terrain == null || terrain.terrainData == null)
                throw new ArgumentException("Terrain and TerrainData must be non-null.", nameof(terrain));

            int count = terrain.terrainData.detailPrototypes != null ? terrain.terrainData.detailPrototypes.Length : 0;
            for (int i = 0; i < count; i++)
                LoadDensityMap(terrain, folderPath, i);
        }

        public static void LoadDensityMaps(Terrain terrain, DefaultAsset folder)
        {
            LoadDensityMaps(terrain, ValidateFolder(folder));
        }

        private static void SaveDensityMapToFolder(Terrain terrain, string folderPath, int detailLayer)
        {
            if (terrain == null || terrain.terrainData == null)
                throw new ArgumentException("Terrain and TerrainData must be non-null.", nameof(terrain));

            Texture2D tex = GetDensityMapTexture(terrain.terrainData, detailLayer);
            try
            {
                byte[] png = tex.EncodeToPNG();
                string filePath = Path.Combine(folderPath, $"{terrain.name}_DetailLayer_{detailLayer}.png");
                File.WriteAllBytes(filePath, png);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(tex);
            }
        }

        private static string ValidateFolder(DefaultAsset folder)
        {
            if (folder == null)
                throw new ArgumentException("Folder asset cannot be null.", nameof(folder));
            string path = AssetDatabase.GetAssetPath(folder);
            return ValidateFolderPath(path);
        }

        private static string ValidateFolderPath(string folderPath)
        {
            if (string.IsNullOrEmpty(folderPath) || !AssetDatabase.IsValidFolder(folderPath))
                throw new ArgumentException($"Invalid asset folder path: '{folderPath}'.");
            return folderPath;
        }

        private static Texture2D ReadRenderTexture(RenderTexture rt)
        {
            var tex = new Texture2D(rt.width, rt.height, TextureFormat.RGBA32, false, true);
            using (new ActiveRenderTextureScope(rt))
            {
                tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
                tex.Apply(false, false);
            }
            return tex;
        }
    }
}
