// Clean-room Unbound Input System implementation.
#pragma warning disable CS0108, CS0114, CS0169, CS0414, CS0618, CS0649, CS0660, CS0661, CS1591
using System;
using System.Collections.Generic;
using UnityEngine.InputSystem.LowLevel;

namespace UnityEngine.InputSystem.OnScreen
{
#if UNITY_INPUT_SYSTEM_ENABLE_UI
    public abstract unsafe partial class OnScreenControl : MonoBehaviour
    {
        private InputControl m_Control;
        private InputDevice m_OwnedVirtualDevice;

        public InputControl control => m_Control;

        public string controlPath
        {
            get => controlPathInternal;
            set
            {
                controlPathInternal = value;
                if (isActiveAndEnabled)
                    SetupInputControl();
            }
        }

        protected abstract string controlPathInternal { get; set; }

        protected virtual void OnEnable()
        {
            SetupInputControl();
        }

        protected virtual void OnDisable()
        {
            CleanupControl();
        }

        private void CleanupControl()
        {
            SentDefaultValueToControl();
            m_Control = null;
            if (m_OwnedVirtualDevice != null)
            {
                if (m_OwnedVirtualDevice.added)
                    InputSystem.RemoveDevice(m_OwnedVirtualDevice);
                m_OwnedVirtualDevice = null;
            }
        }

        private void SetupInputControl()
        {
            CleanupControl();

            string path = controlPathInternal;
            if (string.IsNullOrEmpty(path))
                return;

            string layout = InputControlPath.TryGetDeviceLayout(path);
            if (string.IsNullOrEmpty(layout))
                return;

            // Reuse existing device of matching layout if present; otherwise create a virtual one
            InputDevice device = InputSystem.GetDevice(layout);
            if (device == null)
            {
                device = InputSystem.AddDevice(layout);
                m_OwnedVirtualDevice = device;
            }

            if (device != null)
            {
                device.MakeCurrent();
                m_Control = InputControlPath.TryFindControl(device, path);
            }
        }

        protected void SendValueToControl<TValue>(TValue value) where TValue : struct
        {
            if (m_Control == null || m_Control.device == null || !m_Control.device.added)
                SetupInputControl();
            if (m_Control == null || m_Control.device == null || !m_Control.device.added)
                return;

            InputSystem.QueueDeltaStateEvent(m_Control, value);
        }

        protected void SentDefaultValueToControl()
        {
            if (m_Control == null || m_Control.device == null || !m_Control.device.added)
                return;

            if (m_Control is InputControl<float> fCtrl)
                InputSystem.QueueDeltaStateEvent(fCtrl, 0f);
            else if (m_Control is InputControl<Vector2> v2Ctrl)
                InputSystem.QueueDeltaStateEvent(v2Ctrl, Vector2.zero);
            else if (m_Control is InputControl<Vector3> v3Ctrl)
                InputSystem.QueueDeltaStateEvent(v3Ctrl, Vector3.zero);
        }
    }
#endif
}
