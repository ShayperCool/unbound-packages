// Clean-room Unbound Cinemachine implementation.
#pragma warning disable 0108, 0109, 0114, 0649, 0067
namespace Unity.Cinemachine
{
    [System.Serializable]
    public partial struct AxisState
    {
        public float Value;
        public float m_AccelTime;
        public float m_DecelTime;
        [UnityEngine.Serialization.FormerlySerializedAs("m_AxisName")]
        public string m_InputAxisName;
        public float m_InputAxisValue;
        [UnityEngine.Serialization.FormerlySerializedAs("m_InvertAxis")]
        public bool m_InvertInput;
        public float m_MaxSpeed;
        public float m_MaxValue;
        public float m_MinValue;
        public Unity.Cinemachine.AxisState.Recentering m_Recentering;
        public Unity.Cinemachine.AxisState.SpeedMode m_SpeedMode;
        public bool m_Wrap;
        public bool HasInputProvider { get => default; }
        public bool HasRecentering { get => default; set { } }
        public bool ValueRangeLocked { get => default; set { } }
        public AxisState(float minValue, float maxValue, bool wrap, bool rangeLocked, float maxSpeed, float accelTime, float decelTime, string name, bool invert) { this = default; }
    public void Reset() { }
    public void SetInputAxisProvider(int axis, Unity.Cinemachine.AxisState.IInputAxisProvider provider) { }
    public bool Update(float deltaTime) { return default; }
    public void Validate() { }

        public partial interface IInputAxisProvider
        {
       float GetAxisValue(int axis);
        }

        public partial interface IRequiresInput
        {
       bool RequiresInput();
        }

        [System.Serializable]
        public partial struct Recentering
        {
            public float m_RecenteringTime;
            public float m_WaitTime;
            public bool m_enabled;
            [UnityEngine.SerializeField]
            [UnityEngine.HideInInspector]
            [UnityEngine.Serialization.FormerlySerializedAs("m_HeadingDefinition")]
            private int m_LegacyHeadingDefinition;
            [UnityEngine.SerializeField]
            [UnityEngine.HideInInspector]
            [UnityEngine.Serialization.FormerlySerializedAs("m_VelocityFilterStrength")]
            private int m_LegacyVelocityFilterStrength;
            public Recentering(bool enabled, float waitTime, float recenteringTime) { this = default; }
      public void CancelRecentering() { }
      public void CopyStateFrom(ref Unity.Cinemachine.AxisState.Recentering other) { }
      public void DoRecentering(ref Unity.Cinemachine.AxisState axis, float deltaTime, float recenterTarget) { }
      public void RecenterNow() { }
      public void Validate() { }
        }

        public enum SpeedMode
        {
            MaxSpeed = 0,
            InputValueGain = 1,
        }
    }
}
