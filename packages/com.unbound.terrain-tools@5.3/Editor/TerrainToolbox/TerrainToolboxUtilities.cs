using UnityEngine;
using UnityEngine.TerrainTools;

namespace UnityEditor.TerrainTools
{
    internal class UtilitySettings : ScriptableObject
    {
        public enum ImageFormat
        {
            PNG = 0,
            TGA = 1,
        }

        public enum RotationAdjustment
        {
            None = 0,
            Rotate90 = 1,
            Rotate180 = 2,
            Rotate270 = 3,
        }

        public enum FlipAdjustment
        {
            None = 0,
            Horizontal = 1,
            Vertical = 2,
        }

        public int TileSplit = 2;
        public bool AutoUpdateSettings = true;
        public string TerrainAssetDir = "Assets/Terrain";
        public string PalettePath = string.Empty;
        public bool ApplyAllTerrains = true;
        public Terrain SplatmapTerrain;
        public Texture2D SplatmapOld0;
        public Texture2D SplatmapNew0;
        public Texture2D SplatmapOld1;
        public Texture2D SplatmapNew1;
        public ImageFormat SelectedFormat = ImageFormat.PNG;
        public RotationAdjustment RotationAdjust = RotationAdjustment.None;
        public FlipAdjustment FlipAdjust = FlipAdjustment.None;
        public string SplatFolderPath = "Assets/Splatmaps/";
        public bool AdjustAllSplats = false;
        public Texture2D HeightmapImport;
        public int HeightmapResolution = 0;
        public float ImportHeightRemapMin = 0f;
        public float ImportHeightRemapMax = 0f;
        public Heightmap.Flip HeightmapFlipMode = Heightmap.Flip.None;
        public string HeightmapFolderPath = "Assets/Heightmaps/";
        public Heightmap.Format HeightFormat = Heightmap.Format.RAW;
        public Heightmap.Depth HeightmapDepth = Heightmap.Depth.Bit16;
        public ToolboxHelper.ByteOrder HeightmapByteOrder = ToolboxHelper.ByteOrder.Windows;
        public float ExportHeightRemapMin = 0f;
        public float ExportHeightRemapMax = 1f;
        public bool FlipVertically = false;
        public int LowerBound = 0;
        public int UpperBound = 512;
        public float BottomPad = 0.05f;
        public float TopPad = 0.05f;
        public bool ShowTerrainEdit = false;
        public bool ShowTerrainLayers = false;
        public bool ShowReplaceSplatmaps = false;
        public bool ShowExportSplatmaps = false;
        public bool ShowExportHeightmaps = false;
        public bool ShowRemapHeightmaps = false;
    }
}
