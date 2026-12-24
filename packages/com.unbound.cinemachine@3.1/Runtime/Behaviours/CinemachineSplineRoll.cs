using System;
using UnityEngine;
using UnityEngine.Splines;

namespace Unity.Cinemachine
{
    [DisallowMultipleComponent]
    [ExecuteInEditMode]
    public partial class CinemachineSplineRoll : MonoBehaviour, ISerializationCallbackReceiver
    {
        public SplineData<RollData> Roll = new SplineData<RollData>();
        public bool Easing = true;

        [HideInInspector]
        [SerializeField]
        private int m_StreamingVersion = 20241001;

        [Serializable]
        public partial struct RollData
        {
            public float Value;

            public static implicit operator RollData(float roll) => new RollData { Value = roll };
            public static implicit operator float(RollData roll) => roll.Value;
        }

        public partial struct LerpRollData : IInterpolator<RollData>
        {
            public RollData Interpolate(RollData a, RollData b, float t)
            {
                return new RollData { Value = Mathf.Lerp(a.Value, b.Value, t) };
            }
        }

        public partial struct LerpRollDataWithEasing : IInterpolator<RollData>
        {
            public RollData Interpolate(RollData a, RollData b, float t)
            {
                float s = t * t * (3f - 2f * t);
                return new RollData { Value = Mathf.Lerp(a.Value, b.Value, s) };
            }
        }

        private static readonly IInterpolator<RollData> s_LinearInterpolator = new LerpRollData();
        private static readonly IInterpolator<RollData> s_EasedInterpolator = new LerpRollDataWithEasing();

        public CinemachineSplineRoll() { }

        public IInterpolator<RollData> GetInterpolator()
        {
            return Easing ? s_EasedInterpolator : s_LinearInterpolator;
        }

        public void OnBeforeSerialize() { }
        public void OnAfterDeserialize() { }
    }
}
