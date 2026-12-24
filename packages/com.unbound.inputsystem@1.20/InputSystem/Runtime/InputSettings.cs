// Clean-room Unbound Input System implementation.
using System;
using UnityEngine.InputSystem.Utilities;

namespace UnityEngine.InputSystem
{
    public unsafe partial class InputSettings : ScriptableObject
    {
        [SerializeField] internal string[] m_SupportedDevices;
        [SerializeField] internal UpdateMode m_UpdateMode = UpdateMode.ProcessEventsInDynamicUpdate;
        [SerializeField] internal ScrollDeltaBehavior m_ScrollDeltaBehavior = ScrollDeltaBehavior.UniformAcrossAllPlatforms;
        [SerializeField] internal int m_MaxEventBytesPerUpdate = 5 * 1024 * 1024;
        [SerializeField] internal int m_MaxQueuedEventsPerUpdate = 1000;
        [SerializeField] internal bool m_CompensateForScreenOrientation = true;
        [SerializeField] internal BackgroundBehavior m_BackgroundBehavior = BackgroundBehavior.ResetAndDisableNonBackgroundDevices;
        [SerializeField] internal EditorInputBehaviorInPlayMode m_EditorInputBehaviorInPlayMode = EditorInputBehaviorInPlayMode.PointersAndKeyboardsRespectGameViewFocus;
        [SerializeField] internal InputActionPropertyDrawerMode m_InputActionPropertyDrawerMode = InputActionPropertyDrawerMode.Compact;
        [SerializeField] internal float m_DefaultDeadzoneMin = 0.125f;
        [SerializeField] internal float m_DefaultDeadzoneMax = 0.925f;
        [SerializeField] internal float m_DefaultButtonPressPoint = 0.5f;
        [SerializeField] internal float m_ButtonReleaseThreshold = 0.75f;
        [SerializeField] internal float m_DefaultTapTime = 0.2f;
        [SerializeField] internal float m_DefaultSlowTapTime = 0.5f;
        [SerializeField] internal float m_DefaultHoldTime = 0.4f;
        [SerializeField] internal float m_TapRadius = 5f;
        [SerializeField] internal float m_MultiTapDelayTime = 0.75f;
        [SerializeField] internal bool m_DisableRedundantEventsMerging = false;
        [SerializeField] internal bool m_ShortcutKeysConsumeInputs = false;
        [SerializeField] internal bool m_ShortcutKeysUseActionPriority = false;
        [SerializeField] internal iOSSettings m_iOSSettings = new iOSSettings();

        private bool m_FilterNoiseOnCurrent;
        private bool m_UseIMGUIEditorForAssets;

        public UpdateMode updateMode
        {
            get => m_UpdateMode;
            set => m_UpdateMode = value;
        }

        public ScrollDeltaBehavior scrollDeltaBehavior
        {
            get => m_ScrollDeltaBehavior;
            set => m_ScrollDeltaBehavior = value;
        }

        public bool compensateForScreenOrientation
        {
            get => m_CompensateForScreenOrientation;
            set => m_CompensateForScreenOrientation = value;
        }

        public bool filterNoiseOnCurrent
        {
            get => m_FilterNoiseOnCurrent;
            set => m_FilterNoiseOnCurrent = value;
        }

        public float defaultDeadzoneMin
        {
            get => m_DefaultDeadzoneMin;
            set => m_DefaultDeadzoneMin = value;
        }

        public float defaultDeadzoneMax
        {
            get => m_DefaultDeadzoneMax;
            set => m_DefaultDeadzoneMax = value;
        }

        public float defaultButtonPressPoint
        {
            get => m_DefaultButtonPressPoint;
            set => m_DefaultButtonPressPoint = Mathf.Clamp(value, 0.0001f, float.MaxValue);
        }

        public float buttonReleaseThreshold
        {
            get => m_ButtonReleaseThreshold;
            set => m_ButtonReleaseThreshold = value;
        }

        public float defaultTapTime
        {
            get => m_DefaultTapTime;
            set => m_DefaultTapTime = value;
        }

        public float defaultSlowTapTime
        {
            get => m_DefaultSlowTapTime;
            set => m_DefaultSlowTapTime = value;
        }

        public float defaultHoldTime
        {
            get => m_DefaultHoldTime;
            set => m_DefaultHoldTime = value;
        }

        public float tapRadius
        {
            get => m_TapRadius;
            set => m_TapRadius = value;
        }

        public float multiTapDelayTime
        {
            get => m_MultiTapDelayTime;
            set => m_MultiTapDelayTime = value;
        }

        public BackgroundBehavior backgroundBehavior
        {
            get => m_BackgroundBehavior;
            set => m_BackgroundBehavior = value;
        }

        public EditorInputBehaviorInPlayMode editorInputBehaviorInPlayMode
        {
            get => m_EditorInputBehaviorInPlayMode;
            set => m_EditorInputBehaviorInPlayMode = value;
        }

        public InputActionPropertyDrawerMode inputActionPropertyDrawerMode
        {
            get => m_InputActionPropertyDrawerMode;
            set => m_InputActionPropertyDrawerMode = value;
        }

        public int maxEventBytesPerUpdate
        {
            get => m_MaxEventBytesPerUpdate;
            set => m_MaxEventBytesPerUpdate = value;
        }

        public int maxQueuedEventsPerUpdate
        {
            get => m_MaxQueuedEventsPerUpdate;
            set => m_MaxQueuedEventsPerUpdate = value;
        }

        public ReadOnlyArray<string> supportedDevices
        {
            get => new ReadOnlyArray<string>(m_SupportedDevices);
            set => m_SupportedDevices = value.ToArray();
        }

        public bool disableRedundantEventsMerging
        {
            get => m_DisableRedundantEventsMerging;
            set => m_DisableRedundantEventsMerging = value;
        }

        public bool shortcutKeysConsumeInput
        {
            get => m_ShortcutKeysConsumeInputs;
            set => m_ShortcutKeysConsumeInputs = value;
        }

        public bool shortcutKeysUseActionPriority
        {
            get => m_ShortcutKeysUseActionPriority;
            set => m_ShortcutKeysUseActionPriority = value;
        }

        public bool useIMGUIEditorForAssets => m_UseIMGUIEditorForAssets;

        public iOSSettings iOS => m_iOSSettings ?? (m_iOSSettings = new iOSSettings());

        public InputSettings() { }

        public void SetInternalFeatureFlag(string featureName, bool enabled)
        {
            if (string.Equals(featureName, "USE_IMGUI_EDITOR_FOR_ASSETS", StringComparison.OrdinalIgnoreCase))
                m_UseIMGUIEditorForAssets = enabled;
        }

        public enum UpdateMode
        {
            ProcessEventsInDynamicUpdate = 1,
            ProcessEventsInFixedUpdate = 2,
            ProcessEventsManually = 3,
        }

        public enum ScrollDeltaBehavior
        {
            UniformAcrossAllPlatforms = 0,
            KeepPlatformSpecificInputRange = 1,
        }

        public enum BackgroundBehavior
        {
            ResetAndDisableNonBackgroundDevices = 0,
            ResetAndDisableAllDevices = 1,
            IgnoreFocus = 2,
        }

        public enum EditorInputBehaviorInPlayMode
        {
            PointersAndKeyboardsRespectGameViewFocus = 0,
            AllDevicesRespectGameViewFocus = 1,
            AllDeviceInputAlwaysGoesToGameView = 2,
        }

        public enum InputActionPropertyDrawerMode
        {
            Compact = 0,
            MultilineEffective = 1,
            MultilineBoth = 2,
        }

        [Serializable]
        public unsafe partial class iOSSettings
        {
            [SerializeField] internal iOS.PrivacyDataUsage m_MotionUsage;
            public iOS.PrivacyDataUsage motionUsage
            {
                get => m_MotionUsage;
                set => m_MotionUsage = value;
            }
            public iOSSettings() { }
        }
    }
}
