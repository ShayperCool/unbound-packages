using System;
using UnityEngine;

namespace UnityEditor.TerrainTools
{
    internal class FbmFractalType : FractalType<FbmFractalType>
    {
        [Serializable]
        public struct FbmFractalInput
        {
            public Vector4 warpOffsets;
            public Vector2 octavesMinMax;
            public Vector2 amplitudeMinMax;
            public Vector2 frequencyMinMax;
            public Vector2 lacunarityMinMax;
            public Vector2 persistenceMinMax;
            public Vector2 warpIterationsMinMax;
            public Vector2 warpStrengthMinMax;
            public float octaves;
            public float amplitude;
            public float frequency;
            public float persistence;
            public float lacunarity;
            public float warpIterations;
            public float warpStrength;
            public bool warpEnabled;
            public bool warpExpanded;

            public static FbmFractalInput Default => new FbmFractalInput
            {
                warpOffsets = new Vector4(2.5f, 1.4f, 3.2f, 2.7f),
                octavesMinMax = new Vector2(0f, 16f),
                amplitudeMinMax = new Vector2(0f, 1f),
                frequencyMinMax = new Vector2(0f, 2f),
                lacunarityMinMax = new Vector2(0f, 4f),
                persistenceMinMax = new Vector2(0f, 1f),
                warpIterationsMinMax = new Vector2(0f, 8f),
                warpStrengthMinMax = new Vector2(-2f, 2f),
                octaves = 6f,
                amplitude = 0.5f,
                frequency = 1f,
                persistence = 0.5f,
                lacunarity = 2f,
                warpIterations = 1f,
                warpStrength = 0.25f,
                warpEnabled = false,
                warpExpanded = false,
            };
        }

        [SerializeField]
        private FbmFractalInput m_input = FbmFractalInput.Default;

        private string m_LastSerializedParams;
        private FbmFractalInput m_CachedInput = FbmFractalInput.Default;
        private bool m_HasCachedInput;

        private static readonly int s_OctavesId = Shader.PropertyToID("_FbmOctaves");
        private static readonly int s_AmplitudeId = Shader.PropertyToID("_FbmAmplitude");
        private static readonly int s_FrequencyId = Shader.PropertyToID("_FbmFrequency");
        private static readonly int s_PersistenceId = Shader.PropertyToID("_FbmPersistence");
        private static readonly int s_LacunarityId = Shader.PropertyToID("_FbmLacunarity");
        private static readonly int s_WarpIterationsId = Shader.PropertyToID("_FbmWarpIterations");
        private static readonly int s_WarpStrengthId = Shader.PropertyToID("_FbmWarpStrength");
        private static readonly int s_WarpOffsetsId = Shader.PropertyToID("_FbmWarpOffsets");

        public override string GetName() => "Fbm";

        public override void SetupMaterial(Material mat, string serializedParams)
        {
            if (mat == null) return;
            FbmFractalInput inp;
            if (string.IsNullOrEmpty(serializedParams))
            {
                inp = FbmFractalInput.Default;
            }
            else if (m_HasCachedInput && string.Equals(m_LastSerializedParams, serializedParams, StringComparison.Ordinal))
            {
                inp = m_CachedInput;
            }
            else
            {
                try { inp = JsonUtility.FromJson<FbmFractalInput>(serializedParams); }
                catch { inp = FbmFractalInput.Default; }
                m_LastSerializedParams = serializedParams;
                m_CachedInput = inp;
                m_HasCachedInput = true;
            }

            mat.SetFloat(s_OctavesId, inp.octaves);
            mat.SetFloat(s_AmplitudeId, inp.amplitude);
            mat.SetFloat(s_FrequencyId, inp.frequency);
            mat.SetFloat(s_PersistenceId, inp.persistence);
            mat.SetFloat(s_LacunarityId, inp.lacunarity);
            mat.SetFloat(s_WarpIterationsId, inp.warpEnabled ? inp.warpIterations : 0f);
            mat.SetFloat(s_WarpStrengthId, inp.warpEnabled ? inp.warpStrength : 0f);
            mat.SetVector(s_WarpOffsetsId, inp.warpOffsets);
        }
    }
}
