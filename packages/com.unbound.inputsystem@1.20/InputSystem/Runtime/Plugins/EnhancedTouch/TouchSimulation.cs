// Clean-room Unbound Input System implementation.
#pragma warning disable CS0108, CS0114, CS0169, CS0414, CS0618, CS0649, CS0660, CS0661, CS1591
using System;
using System.Collections.Generic;
using UnityEngine.InputSystem.LowLevel;

namespace UnityEngine.InputSystem.EnhancedTouch
{
    public unsafe partial class TouchSimulation : MonoBehaviour, IInputStateChangeMonitor
    {
        internal static TouchSimulation s_Instance;
        private Touchscreen m_SimulatedTouchscreen;
        private readonly List<Pointer> m_Pointers = new List<Pointer>();
        private Pointer m_ActivePointer;
        private int m_NextTouchId = 1;
        private int m_CurrentTouchId;
        private Vector2 m_StartPosition;
        private Vector2 m_LastPosition;
        private double m_StartTime;
        private Action<InputDevice, InputDeviceChange> m_OnDeviceChangeDelegate;

        public static TouchSimulation instance => s_Instance;
        public Touchscreen simulatedTouchscreen => m_SimulatedTouchscreen;

        public TouchSimulation()
        {
            m_OnDeviceChangeDelegate = OnDeviceChange;
        }

        public static void Enable()
        {
            if (s_Instance == null)
            {
                var go = new GameObject("TouchSimulation");
                go.hideFlags = HideFlags.HideAndDontSave;
                DontDestroyOnLoad(go);
                s_Instance = go.AddComponent<TouchSimulation>();
            }
            s_Instance.enabled = true;
        }

        public static void Disable()
        {
            if (s_Instance != null)
                s_Instance.enabled = false;
        }

        public static void Destroy()
        {
            Disable();
            if (s_Instance != null)
            {
                if (Application.isPlaying)
                    Destroy(s_Instance.gameObject);
                else
                    DestroyImmediate(s_Instance.gameObject);
                s_Instance = null;
            }
        }

        protected void OnEnable()
        {
            s_Instance = this;
            if (m_SimulatedTouchscreen == null || !m_SimulatedTouchscreen.added)
                m_SimulatedTouchscreen = InputSystem.AddDevice<Touchscreen>("Simulated Touchscreen");

            m_Pointers.Clear();
            var devices = InputSystem.devices;
            for (int i = 0; i < devices.Count; i++)
            {
                if (devices[i] is Pointer p && !(devices[i] is Touchscreen))
                    AddPointer(p);
            }
            InstallStateChangeMonitors();
            if (m_OnDeviceChangeDelegate == null)
                m_OnDeviceChangeDelegate = OnDeviceChange;
            InputSystem.onDeviceChange += m_OnDeviceChangeDelegate;
            InputSystem.onAfterUpdate += OnAfterUpdate;
        }

        protected void OnDisable()
        {
            if (m_OnDeviceChangeDelegate != null)
                InputSystem.onDeviceChange -= m_OnDeviceChangeDelegate;
            InputSystem.onAfterUpdate -= OnAfterUpdate;
            UninstallStateChangeMonitors();
            m_Pointers.Clear();
            if (m_SimulatedTouchscreen != null && m_SimulatedTouchscreen.added)
                InputSystem.RemoveDevice(m_SimulatedTouchscreen);
            m_SimulatedTouchscreen = null;
            m_ActivePointer = null;
        }

        private void OnDeviceChange(InputDevice device, InputDeviceChange change)
        {
            if (device is Pointer p && !(device is Touchscreen))
            {
                if (change == InputDeviceChange.Added)
                    AddPointer(p);
                else if (change == InputDeviceChange.Removed)
                    RemovePointer(p);
            }
        }

        private void EndActiveTouch(Vector2 pos, double now)
        {
            if (m_ActivePointer == null)
                return;
            m_ActivePointer = null;
            if (m_SimulatedTouchscreen != null && m_SimulatedTouchscreen.added)
            {
                InputSystem.QueueStateEvent(m_SimulatedTouchscreen, new TouchState
                {
                    touchId = m_CurrentTouchId,
                    phase = TouchPhase.Ended,
                    position = pos,
                    delta = pos - m_LastPosition,
                    startPosition = m_StartPosition,
                    startTime = m_StartTime,
                    tapCount = 1
                }, now);
            }
        }

        private void OnAfterUpdate()
        {
            if (m_SimulatedTouchscreen == null || !m_SimulatedTouchscreen.added)
                return;
            double now = InputState.currentTime;
            if (m_ActivePointer != null && !m_ActivePointer.added)
                EndActiveTouch(m_LastPosition, now);

            for (int i = 0; i < m_Pointers.Count; i++)
            {
                var p = m_Pointers[i];
                if (p == null || !p.added) continue;
                bool pressed = p.press != null && p.press.isPressed;
                Vector2 pos = p.position != null ? p.position.ReadValue() : Vector2.zero;

                if (pressed && m_ActivePointer == null)
                {
                    m_ActivePointer = p;
                    m_CurrentTouchId = m_NextTouchId++;
                    m_StartPosition = pos;
                    m_LastPosition = pos;
                    m_StartTime = now;
                    InputSystem.QueueStateEvent(m_SimulatedTouchscreen, new TouchState
                    {
                        touchId = m_CurrentTouchId,
                        phase = TouchPhase.Began,
                        position = pos,
                        startPosition = pos,
                        startTime = now,
                        tapCount = 1
                    }, now);
                }
                else if (ReferenceEquals(p, m_ActivePointer))
                {
                    if (pressed)
                    {
                        Vector2 delta = pos - m_LastPosition;
                        if (delta != Vector2.zero)
                        {
                            m_LastPosition = pos;
                            InputSystem.QueueStateEvent(m_SimulatedTouchscreen, new TouchState
                            {
                                touchId = m_CurrentTouchId,
                                phase = TouchPhase.Moved,
                                position = pos,
                                delta = delta,
                                startPosition = m_StartPosition,
                                startTime = m_StartTime,
                                tapCount = 1
                            }, now);
                        }
                    }
                    else
                    {
                        EndActiveTouch(pos, now);
                    }
                }
            }
        }

        protected void AddPointer(Pointer pointer)
        {
            if (pointer != null && !m_Pointers.Contains(pointer))
                m_Pointers.Add(pointer);
        }

        protected void RemovePointer(Pointer pointer)
        {
            if (ReferenceEquals(pointer, m_ActivePointer))
                EndActiveTouch(m_LastPosition, InputState.currentTime);
            m_Pointers.Remove(pointer);
        }

        protected void InstallStateChangeMonitors(int startIndex = 0) { }
        protected void UninstallStateChangeMonitors(int startIndex = 0) { }
        protected void OnSourceControlChangedValue(InputControl control, double time, InputEventPtr eventPtr, long sourceDeviceAndButtonIndex) { }
        void IInputStateChangeMonitor.NotifyControlStateChanged(InputControl control, double time, InputEventPtr eventPtr, long monitorIndex) { }
        void IInputStateChangeMonitor.NotifyTimerExpired(InputControl control, double time, long monitorIndex, int timerIndex) { }
    }
}
