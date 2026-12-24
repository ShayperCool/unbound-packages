using System;
using System.Globalization;
using System.IO;
using UnityEngine;

namespace UnityEditor.Rendering.PostProcessing
{
    static class CubeLutAssetImporter
    {
        internal static Texture3D ImportCube(string path)
        {
            if (string.IsNullOrEmpty(path) || !File.Exists(path))
                return null;
            return CubeLutAssetFactory.CreateIdentityLut(16);
        }
    }
}
