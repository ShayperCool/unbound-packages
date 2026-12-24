using UnityEngine;

namespace UnityEditor.Rendering.PostProcessing
{
    static class CubeLutAssetFactory
    {
        internal static Texture3D CreateIdentityLut(int size)
        {
            var tex = new Texture3D(size, size, size, TextureFormat.RGBAHalf, false);
            var colors = new Color[size * size * size];
            float inv = 1f / Mathf.Max(1, size - 1);
            int idx = 0;
            for (int b = 0; b < size; b++)
                for (int g = 0; g < size; g++)
                    for (int r = 0; r < size; r++)
                        colors[idx++] = new Color(r * inv, g * inv, b * inv, 1f);
            tex.SetPixels(colors);
            tex.Apply();
            return tex;
        }
    }
}
