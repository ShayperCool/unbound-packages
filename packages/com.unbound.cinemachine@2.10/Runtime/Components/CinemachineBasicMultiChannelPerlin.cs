// MIT License - Copyright (c) 2026 Unbound Contributors
using UnityEngine;
using UnityEngine.Serialization;

namespace Cinemachine
{
    [DocumentationSorting(DocumentationSortingAttribute.Level.UserRef)]
    [AddComponentMenu("")]
    [SaveDuringPlay]
    public class CinemachineBasicMultiChannelPerlin : CinemachineComponentBase
    {
        [Tooltip("The asset containing the Noise Profile. Define the frequencies and amplitudes there to make a characteristic noise profile. Make your own or just use one of the many presets.")]
        [FormerlySerializedAs("m_Definition")]
        [NoiseSettingsProperty]
        public NoiseSettings m_NoiseProfile;

        [Tooltip("When rotating the camera, offset the camera's pivot position by this much (camera space)")]
        public Vector3 m_PivotOffset = Vector3.zero;

        [Tooltip("Gain to apply to the amplitudes defined in the NoiseSettings asset. 1 is normal. Setting this to 0 completely mutes the noise.")]
        public float m_AmplitudeGain = 1f;

        [Tooltip("Scale factor to apply to the frequencies defined in the NoiseSettings asset. 1 is normal. Larger magnitudes will make the noise shake more rapidly.")]
        public float m_FrequencyGain = 1f;

        private bool mInitialized = false;
        private float mNoiseTime = 0f;

        [SerializeField]
        [HideInInspector]
        private Vector3 mNoiseOffsets = Vector3.zero;

        public override bool IsValid => enabled && m_NoiseProfile != null;

        public override CinemachineCore.Stage Stage => CinemachineCore.Stage.Noise;

        public override void MutateCameraState(ref CameraState curState, float deltaTime)
        {
            if (!IsValid || deltaTime < 0f)
                return;

            if (!mInitialized)
                Initialize();

            if (TargetPositionCache.CacheMode == TargetPositionCache.Mode.Playback && TargetPositionCache.HasHurrentTimeWindow)
                mNoiseTime = TargetPositionCache.CurrentTime * m_FrequencyGain;
            else
                mNoiseTime += deltaTime * m_FrequencyGain;

            if (Mathf.Abs(m_AmplitudeGain) < Epsilon)
                return;

            Vector3 posNoise = NoiseSettings.GetCombinedFilterResults(m_NoiseProfile.PositionNoise, mNoiseTime, mNoiseOffsets) * m_AmplitudeGain;
            curState.PositionCorrection += curState.CorrectedOrientation * posNoise;

            Quaternion rotNoise = Quaternion.Euler(
                NoiseSettings.GetCombinedFilterResults(m_NoiseProfile.OrientationNoise, mNoiseTime, mNoiseOffsets) * m_AmplitudeGain);

            if (m_PivotOffset != Vector3.zero)
            {
                Matrix4x4 m = Matrix4x4.Translate(-m_PivotOffset);
                m = Matrix4x4.Rotate(rotNoise) * m;
                m = Matrix4x4.Translate(m_PivotOffset) * m;
                curState.PositionCorrection += curState.CorrectedOrientation * m.MultiplyPoint(Vector3.zero);
            }

            curState.OrientationCorrection = curState.OrientationCorrection * rotNoise;
        }

        public void ReSeed()
        {
            mNoiseOffsets = new Vector3(
                Random.Range(-1000f, 1000f),
                Random.Range(-1000f, 1000f),
                Random.Range(-1000f, 1000f));
        }

        private void Initialize()
        {
            mInitialized = true;
            mNoiseTime = CinemachineCore.CurrentTime * m_FrequencyGain;
            if (mNoiseOffsets == Vector3.zero)
                ReSeed();
        }
    }
}
