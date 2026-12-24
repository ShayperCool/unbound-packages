using UnityEngine;
using UnityEngine.Rendering;

namespace UnityEditor.TerrainTools
{
    internal class TerrainSettings : ScriptableObject
    {
        public int GroupingID = 0;
        public bool AutoConnect = true;
        public bool DrawHeightmap = true;
        public bool DrawInstanced = true;
        public float PixelError = 5f;
        public float BaseMapDistance = 1000f;
        public ShadowCastingMode ShadowCastingMode = ShadowCastingMode.TwoSided;
        public Material MaterialTemplate;
        public ReflectionProbeUsage ReflectionProbeUsage = ReflectionProbeUsage.BlendProbes;
        public float TerrainWidth = 500f;
        public float TerrainHeight = 600f;
        public float TerrainLength = 500f;
        public int DetailResolutaion = 1024;
        public int DetailResolutionPerPatch = 32;
        public int BaseTextureResolution = 1024;
        public int AlphaMapResolution = 512;
        public int HeightMapResolution = 513;
        public bool DrawTreesAndFoliage = true;
        public bool BakeLightProbesForTrees = true;
        public bool DeringLightProbesForTrees = false;
        public bool PreserveTreePrototypeLayers = false;
        public float DetailObjectDistance = 80f;
        public bool CollectDetailPatches = true;
        public float DetailObjectDensity = 1f;
        public float TreeDistance = 2000f;
        public float TreeBillboardDistance = 50f;
        public float TreeCrossFadeLength = 5f;
        public int TreeMaximumFullLODCount = 50;
        public float WavingGrassStrength = 0.5f;
        public float WavingGrassSpeed = 0.5f;
        public float WavingGrassAmount = 0.5f;
        public Color WavingGrassTint = new Color(0.7f, 0.6f, 0.5f, 1f);
        public bool ShowBasicTerrainSettings = false;
        public bool ShowMeshResolutionSettings = false;
        public bool ShowTextureResolutionSettings = false;
        public bool ShowTreeAndDetailSettings = false;
        public bool ShowGrassWindSettings = false;
        public bool EnableBasicSettings = false;
        public bool EnableMeshResSettings = false;
        public bool EnableTextureResSettings = false;
        public bool EnableTreeSettings = false;
        public bool EnableWindSettings = false;
        public string PresetPath = string.Empty;
        public int PresetMode = 0;
    }
}
