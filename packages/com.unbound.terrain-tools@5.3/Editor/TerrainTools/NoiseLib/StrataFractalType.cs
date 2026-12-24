using System;
using UnityEngine;

namespace UnityEditor.TerrainTools
{
    internal class StrataFractalType : FractalType<StrataFractalType>
    {
        [Serializable]
        public struct StrataFractalInput
        {
            public Vector4 warpOffsets;
            public Vector2 octavesMinMax;
            public Vector2 amplitudeMinMax;
            public Vector2 frequencyMinMax;
            public Vector2 lacunarityMinMax;
            public Vector2 persistenceMinMax;
            public Vector2 warpIterationsMinMax;
            public Vector2 warpStrengthMinMax;
            public float strataOffset;
            public float strataScale;
            public float octaves;
            public float amplitude;
            public float frequency;
            public float persistence;
            public float lacunarity;
            public float warpIterations;
            public float warpStrength;
            public bool warpEnabled;
            public bool warpExpanded;

            public static StrataFractalInput Default => new StrataFractalInput
            {
                warpOffsets = new Vector4(2.5f, 1.4f, 3.2f, 2.7f),
                octavesMinMax = new Vector2(0f, 16f),
                amplitudeMinMax = new Vector2(0f, 1f),
                frequencyMinMax = new Vector2(0f, 2f),
                lacunarityMinMax = new Vector2(0f, 4f),
                persistenceMinMax = new Vector2(0f, 1f),
                warpIterationsMinMax = new Vector2(0f, 8f),
                warpStrengthMinMax = new Vector2(-2f, 2f),
                strataOffset = 0f,
                strataScale = 4f,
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
        private StrataFractalInput m_input = StrataFractalInput.Default;

        private string m_LastSerializedParams;
        private StrataFractalInput m_CachedInput = StrataFractalInput.Default;
        private bool m_HasCachedInput;

        private static readonly int s_OctavesId = Shader.PropertyToID("_StrataOctaves");
        private static readonly int s_AmplitudeId = Shader.PropertyToID("_StrataAmplitude");
        private static readonly int s_FrequencyId = Shader.PropertyToID("_StrataFrequency");
        private static readonly int s_PersistenceId = Shader.PropertyToID("_StrataPersistence");
        private static readonly int s_LacunarityId = Shader.PropertyToID("_StrataLacunarity");
        private static readonly int s_WarpIterationsId = Shader.PropertyToID("_StrataWarpIterations");
        private static readonly int s_WarpStrengthId = Shader.PropertyToID("_StrataWarpStrength");
        private static readonly int s_WarpOffsetsId = Shader.PropertyToID("_StrataWarpOffsets");
        private static readonly int s_StrataOffsetId = Shader.PropertyToID("_StrataStrataOffset");
        private static readonly int s_StrataScaleId = Shader.PropertyToID("_StrataStrataScale");

        public override string GetName() => "Strata";

        public override void SetupMaterial(Material mat, string serializedParams)
        {
            if (mat == null) return;
            StrataFractalInput inp;
            if (string.IsNullOrEmpty(serializedParams))
            {
                inp = StrataFractalInput.Default;
            }
            else if (m_HasCachedInput && string.Equals(m_LastSerializedParams, serializedParams, StringComparison.Ordinal))
            {
                inp = m_CachedInput;
            }
            else
            {
                try { inp = JsonUtility.FromJson<StrataFractalInput>(serializedParams); }
                catch { inp = StrataFractalInput.Default; }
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
            mat.SetFloat(s_StrataOffsetId, inp.strataOffset);
            mat.SetFloat(s_StrataScaleId, inp.strataScale);
        }
    }
}
