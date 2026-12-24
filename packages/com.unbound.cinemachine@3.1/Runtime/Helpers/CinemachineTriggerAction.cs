// Clean-room Unbound Cinemachine implementation.
#pragma warning disable 0108, 0109, 0114, 0649, 0067
namespace Unity.Cinemachine
{
    public partial class CinemachineTriggerAction : UnityEngine.MonoBehaviour
    {
        [UnityEngine.Serialization.FormerlySerializedAs("m_LayerMask")]
        public UnityEngine.LayerMask LayerMask;
        [UnityEngine.Serialization.FormerlySerializedAs("m_OnObjectEnter")]
        public Unity.Cinemachine.CinemachineTriggerAction.ActionSettings OnObjectEnter;
        [UnityEngine.Serialization.FormerlySerializedAs("m_OnObjectExit")]
        public Unity.Cinemachine.CinemachineTriggerAction.ActionSettings OnObjectExit;
        [UnityEngine.Serialization.FormerlySerializedAs("m_Repeating")]
        public bool Repeating;
        [UnityEngine.Serialization.FormerlySerializedAs("m_SkipFirst")]
        public int SkipFirst;
        [UnityEngine.Serialization.FormerlySerializedAs("m_WithTag")]
        public string WithTag;
        [UnityEngine.Serialization.FormerlySerializedAs("m_WithoutTag")]
        public string WithoutTag;
        public CinemachineTriggerAction() { }

        [System.Serializable]
        public partial struct ActionSettings
        {
            [UnityEngine.Serialization.FormerlySerializedAs("m_Action")]
            public Unity.Cinemachine.CinemachineTriggerAction.ActionSettings.ActionModes Action;
            [UnityEngine.Serialization.FormerlySerializedAs("m_BoostAmount")]
            public int BoostAmount;
            [UnityEngine.Serialization.FormerlySerializedAs("m_Event")]
            public Unity.Cinemachine.CinemachineTriggerAction.ActionSettings.TriggerEvent Event;
            [UnityEngine.Serialization.FormerlySerializedAs("m_Mode")]
            public Unity.Cinemachine.CinemachineTriggerAction.ActionSettings.TimeModes Mode;
            [UnityEngine.Serialization.FormerlySerializedAs("m_StartTime")]
            public float StartTime;
            [UnityEngine.Serialization.FormerlySerializedAs("m_Target")]
            public UnityEngine.Object Target;
            public ActionSettings(Unity.Cinemachine.CinemachineTriggerAction.ActionSettings.ActionModes action) { this = default; }
      public void Invoke() { }

            public enum ActionModes
            {
                EventOnly = 0,
                PriorityBoost = 1,
                Activate = 2,
                Deactivate = 3,
                Enable = 4,
                Disable = 5,
                Play = 6,
                Stop = 7,
            }

            public enum TimeModes
            {
                FromStart = 0,
                FromEnd = 1,
                BeforeNow = 2,
                AfterNow = 3,
            }

            [System.Serializable]
            public partial class TriggerEvent : UnityEngine.Events.UnityEvent
            {
                public TriggerEvent() { }
            }
        }
    }
}
