// Clean-room Unbound Input System implementation.
#pragma warning disable CS0108, CS0114, CS0169, CS0414, CS0618, CS0649, CS0660, CS0661, CS1591
using System;
using System.Collections.Generic;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.InputSystem.Utilities;

namespace UnityEngine.InputSystem.EnhancedTouch
{
    public unsafe partial struct Touch : IEquatable<Touch>
    {
        private static Action<Finger> s_OnFingerDown;
        private static Action<Finger> s_OnFingerMove;
        private static Action<Finger> s_OnFingerUp;

        public static event Action<Finger> onFingerDown
        {
            add => s_OnFingerDown += value;
            remove => s_OnFingerDown -= value;
        }

        public static event Action<Finger> onFingerMove
        {
            add => s_OnFingerMove += value;
            remove => s_OnFingerMove -= value;
        }

        public static event Action<Finger> onFingerUp
        {
            add => s_OnFingerUp += value;
            remove => s_OnFingerUp -= value;
        }

        private const int DefaultMaxHistory = 64;
        private static int s_MaxHistoryLengthPerFinger = DefaultMaxHistory;

        private static Touchscreen[] s_Screens = new Touchscreen[4];
        private static int s_ScreenCount;

        private static Finger[] s_Fingers = new Finger[TouchscreenState.MaxTouches];
        private static int s_FingerCount;

        private static Finger[] s_ActiveFingers = new Finger[TouchscreenState.MaxTouches];
        private static int s_ActiveFingerCount;

        private static Touch[] s_ActiveTouches = new Touch[TouchscreenState.MaxTouches];
        private static int s_ActiveTouchCount;

        private static bool s_TrackingEnabled;

        internal Finger m_Finger;
        internal TouchState m_State;
        internal double m_Time;
        internal bool m_Valid;

        public static ReadOnlyArray<Finger> activeFingers =>
            new ReadOnlyArray<Finger>(s_ActiveFingers, 0, s_ActiveFingerCount);

        public static ReadOnlyArray<Touch> activeTouches =>
            new ReadOnlyArray<Touch>(s_ActiveTouches, 0, s_ActiveTouchCount);

        public static ReadOnlyArray<Finger> fingers =>
            new ReadOnlyArray<Finger>(s_Fingers, 0, s_FingerCount);

        public static IEnumerable<Touchscreen> screens
        {
            get
            {
                for (int i = 0; i < s_ScreenCount; i++)
                {
                    if (s_Screens[i] != null)
                        yield return s_Screens[i];
                }
            }
        }

        public static int maxHistoryLengthPerFinger => s_MaxHistoryLengthPerFinger;

        public bool valid => m_Valid;
        public Finger finger => m_Finger;
        public TouchPhase phase => m_State.phase;
        public bool began => m_State.phase == TouchPhase.Began;
        public bool inProgress => m_State.isInProgress;
        public bool isInProgress => m_State.isInProgress;
        public bool ended => m_State.phase == TouchPhase.Ended || m_State.phase == TouchPhase.Canceled;
        public int touchId => m_State.touchId;
        public float pressure => m_State.pressure;
        public Vector2 radius => m_State.radius;
        public double startTime => m_State.startTime;
        public double time => m_Time;
        public Touchscreen screen => m_Finger?.screen;
        public Vector2 screenPosition => m_State.position;
        public Vector2 startScreenPosition => m_State.startPosition;
        public Vector2 delta => m_State.delta;
        public int tapCount => m_State.tapCount;
        public bool isTap => m_State.isTap;
        public int displayIndex => m_State.displayIndex;
        public TouchHistory history => m_Finger != null ? m_Finger.touchHistory : default;

        internal static void EnableTracking()
        {
            if (s_TrackingEnabled)
                return;
            s_TrackingEnabled = true;
            s_ScreenCount = 0;
            s_FingerCount = 0;
            s_ActiveFingerCount = 0;
            s_ActiveTouchCount = 0;

            var devices = InputSystem.devices;
            for (int i = 0; i < devices.Count; i++)
            {
                if (devices[i] is Touchscreen ts)
                    AddTouchscreen(ts);
            }
            InputSystem.onDeviceChange += OnDeviceChange;
        }

        internal static void DisableTracking()
        {
            if (!s_TrackingEnabled)
                return;
            s_TrackingEnabled = false;
            InputSystem.onDeviceChange -= OnDeviceChange;

            for (int i = 0; i < s_ScreenCount; i++) s_Screens[i] = null;
            s_ScreenCount = 0;
            for (int i = 0; i < s_FingerCount; i++) s_Fingers[i] = null;
            s_FingerCount = 0;
            for (int i = 0; i < s_ActiveFingerCount; i++) s_ActiveFingers[i] = null;
            s_ActiveFingerCount = 0;
            for (int i = 0; i < s_ActiveTouchCount; i++) s_ActiveTouches[i] = default;
            s_ActiveTouchCount = 0;
        }

        private static void OnDeviceChange(InputDevice device, InputDeviceChange change)
        {
            if (!(device is Touchscreen ts))
                return;
            if (change == InputDeviceChange.Added)
                AddTouchscreen(ts);
            else if (change == InputDeviceChange.Removed)
                RemoveTouchscreen(ts);
        }

        private static void AddTouchscreen(Touchscreen screen)
        {
            if (screen == null) return;
            for (int i = 0; i < s_ScreenCount; i++)
                if (s_Screens[i] == screen) return;

            if (s_ScreenCount >= s_Screens.Length)
                Array.Resize(ref s_Screens, s_Screens.Length * 2);
            s_Screens[s_ScreenCount++] = screen;

            int neededFingers = s_FingerCount + TouchscreenState.MaxTouches;
            if (neededFingers > s_Fingers.Length)
                Array.Resize(ref s_Fingers, Math.Max(neededFingers, s_Fingers.Length * 2));
            if (neededFingers > s_ActiveFingers.Length)
                Array.Resize(ref s_ActiveFingers, Math.Max(neededFingers, s_ActiveFingers.Length * 2));
            if (neededFingers > s_ActiveTouches.Length)
                Array.Resize(ref s_ActiveTouches, Math.Max(neededFingers, s_ActiveTouches.Length * 2));

            for (int i = 0; i < TouchscreenState.MaxTouches; i++)
            {
                s_Fingers[s_FingerCount++] = new Finger(screen, i, s_MaxHistoryLengthPerFinger);
            }
        }

        private static void RemoveTouchscreen(Touchscreen screen)
        {
            if (screen == null) return;
            for (int i = 0; i < s_ScreenCount; i++)
            {
                if (s_Screens[i] == screen)
                {
                    s_Screens[i] = s_Screens[--s_ScreenCount];
                    s_Screens[s_ScreenCount] = null;
                    break;
                }
            }

            // Compact fingers belonging to removed screen
            int dst = 0;
            for (int i = 0; i < s_FingerCount; i++)
            {
                if (s_Fingers[i] != null && s_Fingers[i].screen != screen)
                    s_Fingers[dst++] = s_Fingers[i];
            }
            for (int i = dst; i < s_FingerCount; i++) s_Fingers[i] = null;
            s_FingerCount = dst;

            int dstAf = 0;
            for (int i = 0; i < s_ActiveFingerCount; i++)
            {
                if (s_ActiveFingers[i] != null && s_ActiveFingers[i].screen != screen)
                    s_ActiveFingers[dstAf++] = s_ActiveFingers[i];
            }
            for (int i = dstAf; i < s_ActiveFingerCount; i++) s_ActiveFingers[i] = null;
            s_ActiveFingerCount = dstAf;

            int dstAt = 0;
            for (int i = 0; i < s_ActiveTouchCount; i++)
            {
                if (s_ActiveTouches[i].screen != screen)
                    s_ActiveTouches[dstAt++] = s_ActiveTouches[i];
            }
            for (int i = dstAt; i < s_ActiveTouchCount; i++) s_ActiveTouches[i] = default;
            s_ActiveTouchCount = dstAt;
        }

        private static Finger FindFinger(Touchscreen screen, int slot)
        {
            for (int i = 0; i < s_FingerCount; i++)
            {
                var f = s_Fingers[i];
                if (f != null && f.screen == screen && f.index == slot)
                    return f;
            }
            AddTouchscreen(screen);
            for (int i = 0; i < s_FingerCount; i++)
            {
                var f = s_Fingers[i];
                if (f != null && f.screen == screen && f.index == slot)
                    return f;
            }
            return null;
        }

        internal static void OnBeforeUpdate()
        {
            if (!s_TrackingEnabled || (s_ActiveTouchCount == 0 && s_ActiveFingerCount == 0))
                return;

            // Remove ended/canceled touches from previous frame; transition Began/Moved to Stationary with 0 delta
            int writeTouch = 0;
            for (int i = 0; i < s_ActiveTouchCount; i++)
            {
                var t = s_ActiveTouches[i];
                if (!t.m_Valid || t.m_State.phase == TouchPhase.Ended || t.m_State.phase == TouchPhase.Canceled || t.m_State.phase == TouchPhase.None)
                {
                    if (t.m_Finger != null)
                    {
                        t.m_Finger.m_IsActive = false;
                        t.m_Finger.m_CurrentTouch = default;
                    }
                    continue;
                }

                if (t.m_State.phase == TouchPhase.Began || t.m_State.phase == TouchPhase.Moved)
                {
                    t.m_State.phase = TouchPhase.Stationary;
                    t.m_State.delta = Vector2.zero;
                    if (t.m_Finger != null)
                        t.m_Finger.m_CurrentTouch = t;
                }
                s_ActiveTouches[writeTouch++] = t;
            }
            for (int i = writeTouch; i < s_ActiveTouchCount; i++)
                s_ActiveTouches[i] = default;
            s_ActiveTouchCount = writeTouch;

            int writeFinger = 0;
            for (int i = 0; i < s_ActiveFingerCount; i++)
            {
                var f = s_ActiveFingers[i];
                if (f != null && f.m_IsActive)
                    s_ActiveFingers[writeFinger++] = f;
            }
            for (int i = writeFinger; i < s_ActiveFingerCount; i++)
                s_ActiveFingers[i] = null;
            s_ActiveFingerCount = writeFinger;
        }

        internal static void OnTouchStateReceived(Touchscreen screen, int slot, ref TouchState state, double time)
        {
            if (!s_TrackingEnabled || screen == null)
                return;

            var finger = FindFinger(screen, slot);
            if (finger == null)
                return;

            var ts = state;
            if (ts.phase == TouchPhase.Began)
            {
                if (ts.startPosition == Vector2.zero && ts.position != Vector2.zero)
                    ts.startPosition = ts.position;
                if (ts.startTime == 0.0)
                    ts.startTime = time;
            }
            else if (finger.m_CurrentTouch.m_Valid)
            {
                if (ts.startPosition == Vector2.zero)
                    ts.startPosition = finger.m_CurrentTouch.m_State.startPosition;
                if (ts.startTime == 0.0)
                    ts.startTime = finger.m_CurrentTouch.m_State.startTime;
                if (ts.delta == Vector2.zero && ts.phase == TouchPhase.Moved)
                    ts.delta = ts.position - finger.m_CurrentTouch.m_State.position;
            }

            var touch = new Touch
            {
                m_Finger = finger,
                m_State = ts,
                m_Time = time,
                m_Valid = ts.phase != TouchPhase.None
            };

            finger.m_CurrentTouch = touch;
            finger.m_LastTouch = touch;
            finger.RecordHistory(touch);

            if (ts.phase == TouchPhase.Began)
            {
                finger.m_IsActive = true;
                AddOrUpdateActiveFinger(finger);
                AddOrUpdateActiveTouch(touch);
                s_OnFingerDown?.Invoke(finger);
            }
            else if (ts.phase == TouchPhase.Moved || ts.phase == TouchPhase.Stationary)
            {
                finger.m_IsActive = true;
                AddOrUpdateActiveFinger(finger);
                AddOrUpdateActiveTouch(touch);
                if (ts.phase == TouchPhase.Moved)
                    s_OnFingerMove?.Invoke(finger);
            }
            else if (ts.phase == TouchPhase.Ended || ts.phase == TouchPhase.Canceled)
            {
                // Keep ended touch visible in activeTouches for the remainder of this frame;
                // cleared on the next OnBeforeUpdate().
                AddOrUpdateActiveTouch(touch);
                s_OnFingerUp?.Invoke(finger);
            }
        }

        private static void AddOrUpdateActiveFinger(Finger finger)
        {
            for (int i = 0; i < s_ActiveFingerCount; i++)
            {
                if (s_ActiveFingers[i] == finger)
                    return;
            }
            if (s_ActiveFingerCount >= s_ActiveFingers.Length)
                Array.Resize(ref s_ActiveFingers, s_ActiveFingers.Length * 2);
            s_ActiveFingers[s_ActiveFingerCount++] = finger;
        }

        private static void AddOrUpdateActiveTouch(Touch touch)
        {
            for (int i = 0; i < s_ActiveTouchCount; i++)
            {
                if (s_ActiveTouches[i].m_Finger == touch.m_Finger)
                {
                    s_ActiveTouches[i] = touch;
                    return;
                }
            }
            if (s_ActiveTouchCount >= s_ActiveTouches.Length)
                Array.Resize(ref s_ActiveTouches, s_ActiveTouches.Length * 2);
            s_ActiveTouches[s_ActiveTouchCount++] = touch;
        }

        public bool Equals(Touch other) =>
            m_Valid == other.m_Valid &&
            ReferenceEquals(m_Finger, other.m_Finger) &&
            m_State.touchId == other.m_State.touchId &&
            m_State.phase == other.m_State.phase &&
            m_Time == other.m_Time;

        public override bool Equals(object obj) => obj is Touch other && Equals(other);

        public override int GetHashCode()
        {
            unchecked
            {
                int hash = m_State.touchId;
                hash = (hash * 397) ^ (int)m_State.phase;
                hash = (hash * 397) ^ m_Time.GetHashCode();
                return hash;
            }
        }

        public override string ToString()
        {
            if (!m_Valid) return "<None>";
            return $"{{id={touchId},phase={phase},pos={screenPosition},delta={delta}}}";
        }
    }
}
