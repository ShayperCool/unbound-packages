using UnityEngine;
using UnityEngine.Serialization;

namespace Unity.Cinemachine
{
    [DisallowMultipleComponent]
    public partial class CinemachineBasicMultiChannelPerlin : CinemachineComponentBase,
        CinemachineFreeLookModifier.IModifiableNoise
    {
        [FormerlySerializedAs("m_Definition")]
        [FormerlySerializedAs("m_NoiseProfile")]
        public NoiseSettings NoiseProfile;

        [FormerlySerializedAs("m_PivotOffset")]
        public Vector3 PivotOffset = Vector3.zero;

        [FormerlySerializedAs("m_AmplitudeGain")]
        public float AmplitudeGain = 1f;

        [FormerlySerializedAs("m_FrequencyGain")]
        public float FrequencyGain = 1f;

        [SerializeField]
        [HideInInspector]
        [FormerlySerializedAs("mNoiseOffsets")]
        private Vector3 m_NoiseOffsets = Vector3.zero;

        private bool m_Initialized;
        private float m_NoiseTime;

        public CinemachineBasicMultiChannelPerlin() { }

        public override bool IsValid => m_IsEnabled && NoiseProfile != null;
        public override CinemachineCore.Stage Stage => CinemachineCore.Stage.Noise;

        (float, float) CinemachineFreeLookModifier.IModifiableNoise.NoiseAmplitudeFrequency
        {
            get => (AmplitudeGain, FrequencyGain);
            set
            {
                AmplitudeGain = value.Item1;
                FrequencyGain = value.Item2;
            }
        }

        public void ReSeed()
        {
            m_NoiseOffsets = new Vector3(
                Random.Range(-1000f, 1000f),
                Random.Range(-1000f, 1000f),
                Random.Range(-1000f, 1000f));
        }

        public override void MutateCameraState(ref CameraState curState, float deltaTime)
        {
            if (!IsValid)
                return;

            if (!m_Initialized)
            {
                m_Initialized = true;
                m_NoiseTime = 0f;
            }

            if (deltaTime >= 0f)
                m_NoiseTime += deltaTime * FrequencyGain;

            if (Mathf.Abs(AmplitudeGain) < 1e-6f)
                return;

            Vector3 posNoise = NoiseSettings.GetCombinedFilterResults(
                NoiseProfile.PositionNoise, m_NoiseTime, m_NoiseOffsets) * AmplitudeGain;

            bool hasOriNoise = NoiseProfile.OrientationNoise != null && NoiseProfile.OrientationNoise.Length > 0;
            if (hasOriNoise)
            {
                Vector3 rotNoiseEuler = NoiseSettings.GetCombinedFilterResults(
                    NoiseProfile.OrientationNoise, m_NoiseTime, m_NoiseOffsets) * AmplitudeGain;
                Quaternion rotNoise = Quaternion.Euler(rotNoiseEuler);
                if (PivotOffset.sqrMagnitude > Epsilon * Epsilon)
                    posNoise += rotNoise * (-PivotOffset) + PivotOffset;
                curState.PositionCorrection += curState.GetCorrectedOrientation() * posNoise;
                curState.OrientationCorrection = curState.OrientationCorrection * rotNoise;
            }
            else if (posNoise.sqrMagnitude > 0f)
            {
                curState.PositionCorrection += curState.GetCorrectedOrientation() * posNoise;
            }
        }
    }
}
