using System.Collections.Generic;
using UnityEngine;
using UnityEngine.TerrainTools;

namespace UnityEditor.TerrainTools
{
    internal class TerrainCreationSettings : ScriptableObject
    {
        public float TerrainWidth = 1000f;
        public float TerrainLength = 1000f;
        public float TerrainHeight = 600f;
        public Vector3 StartPosition = Vector3.zero;
        public int TilesX = 1;
        public int TilesZ = 1;
        public int GroupID = 0;
        public bool AutoConnect = true;
        public bool DrawInstanced = true;
        public int PixelError = 5;
        public int BaseMapDistance = 1000;
        public int BaseTextureResolution = 1024;
        public int ControlTextureResolution = 512;
        public int DetailResolution = 1024;
        public int DetailResolutionPerPatch = 32;
        public Material MaterialOverride;
        public int HeightmapResolution = 513;
        public bool EnableHeightmapImport = false;
        public bool UseGlobalHeightmap = false;
        public Heightmap.Mode HeightmapMode = Heightmap.Mode.Global;
        public bool UseRawFile = false;
        public int HeightmapWidth = 0;
        public int HeightmapHeight = 0;
        public float HeightmapRemapMax = 500f;
        public float HeightmapRemapMin = 0f;
        public Heightmap.Depth HeightmapDepth = Heightmap.Depth.Bit16;
        public Heightmap.Flip FlipMode = Heightmap.Flip.None;
        public string BatchHeightmapFolder = string.Empty;
        public string GlobalHeightmapPath = string.Empty;
        public List<string> TileHeightmapPaths = new List<string>();
        public bool EnableGizmo = false;
        public bool EditGizmoBounds = false;
        public string TerrainAssetDirectory = "Assets/Terrain/";
        public bool EnableGuid = true;
        public bool EnableClearExistingData = false;
        public bool EnableLightingAutoBake = false;
        public string PresetPath = string.Empty;
        public bool ShowGroupSettings = false;
        public bool ShowHeightmapSettings = false;
        public bool ShowGizmoSettings = false;
        public bool ShowOptions = true;
    }
}
