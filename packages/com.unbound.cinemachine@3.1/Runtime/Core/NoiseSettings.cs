using System;
using UnityEngine;
using UnityEngine.Serialization;

namespace Unity.Cinemachine
{
    public sealed partial class NoiseSettings : SignalSourceAsset
    {
        [Serializable]
        public partial struct NoiseParams
        {
            public float Frequency;
            public float Amplitude;
            public bool Constant;

            public float GetValueAt(float time, float timeOffset)
            {
                if (Mathf.Abs(Amplitude) < 1e-6f)
                    return 0f;
                float t = Frequency * time + timeOffset;
                if (Constant)
                    return Mathf.Cos(t * 2f * Mathf.PI) * Amplitude * 0.5f;
                return (Mathf.PerlinNoise(t, 0f) - 0.5f) * Amplitude;
            }
        }

        [Serializable]
        public partial struct TransformNoiseParams
        {
            public NoiseParams X;
            public NoiseParams Y;
            public NoiseParams Z;

            public Vector3 GetValueAt(float time, Vector3 timeOffsets)
            {
                return new Vector3(
                    X.GetValueAt(time, timeOffsets.x),
                    Y.GetValueAt(time, timeOffsets.y),
                    Z.GetValueAt(time, timeOffsets.z));
            }
        }

        [FormerlySerializedAs("m_Position")]
        public TransformNoiseParams[] PositionNoise = Array.Empty<TransformNoiseParams>();

        [FormerlySerializedAs("m_Orientation")]
        public TransformNoiseParams[] OrientationNoise = Array.Empty<TransformNoiseParams>();

        public NoiseSettings() { }

        public override float SignalDuration => 0f;

        public static Vector3 GetCombinedFilterResults(
            TransformNoiseParams[] noiseParams, float time, Vector3 timeOffsets)
        {
            Vector3 pos = Vector3.zero;
            if (noiseParams != null)
            {
                for (int i = 0; i < noiseParams.Length; i++)
                    pos += noiseParams[i].GetValueAt(time, timeOffsets);
            }
            return pos;
        }

        public override void GetSignal(float timeSinceSignalStart, out Vector3 pos, out Quaternion rot)
        {
            pos = GetCombinedFilterResults(PositionNoise, timeSinceSignalStart, Vector3.zero);
            Vector3 euler = GetCombinedFilterResults(OrientationNoise, timeSinceSignalStart, Vector3.zero);
            rot = Quaternion.Euler(euler);
        }
    }
}
