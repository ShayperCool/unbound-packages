// Clean-room Unbound Input System core runtime manager (zero-alloc hot paths).
using System;
using System.Collections.Generic;
using Unity.Collections.LowLevel.Unsafe;
using UnityEngine.InputSystem.Composites;
using UnityEngine.InputSystem.Interactions;
using UnityEngine.InputSystem.Layouts;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.InputSystem.Processors;
using UnityEngine.InputSystem.Utilities;
using UnityEngineInternal.Input;

namespace UnityEngine.InputSystem
{
    internal sealed unsafe partial class InputManager
    {
        private InputDevice[] m_Devices = new InputDevice[16];
        private int m_DeviceCount;
        private InputDevice[] m_DevicesById = new InputDevice[64];
        private InputDevice[] m_DisconnectedDevices = Array.Empty<InputDevice>();
        private int m_DisconnectedDeviceCount;

        // Per-device action subscriber table for O(bound actions on dirty device) dispatch with 0 B GC!
        private List<InputAction>[] m_DeviceActionSubscribers = new List<InputAction>[64];
        private readonly List<InputAction> m_EnabledActions = new List<InputAction>(64);
        private readonly List<InputAction> m_RebindScratch = new List<InputAction>(64);
        private readonly List<InputAction> m_EvalActionScratch = new List<InputAction>(32);
        private readonly List<StateMonitorEntry> m_MonitorScratch = new List<StateMonitorEntry>(16);
        private readonly List<InputAction> m_TimedActions = new List<InputAction>(16);

        // Dirty device tracking per update (reusable flat arrays, 0 B GC)
        private InputDevice[] m_DirtyDevices = new InputDevice[16];
        private int m_DirtyDeviceCount;
        private uint m_CurrentDirtyEpoch;

        // State change monitors
        private struct StateMonitorEntry
        {
            public InputControl control;
            public IInputStateChangeMonitor monitor;
            public long monitorIndex;
        }
        private readonly List<StateMonitorEntry> m_StateMonitors = new List<StateMonitorEntry>();

        // Registries
        private readonly Dictionary<string, Type> m_Layouts = new Dictionary<string, Type>(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, string> m_LayoutJson = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, Func<InputControlLayout>> m_LayoutBuilders = new Dictionary<string, Func<InputControlLayout>>(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, string> m_LayoutBaseNames = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, List<string>> m_LayoutOverrides = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, Type> m_Processors = new Dictionary<string, Type>(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, Type> m_Interactions = new Dictionary<string, Type>(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, Type> m_Composites = new Dictionary<string, Type>(StringComparer.OrdinalIgnoreCase);
        private readonly List<(string layout, InputDeviceMatcher matcher)> m_Matchers = new List<(string, InputDeviceMatcher)>();
        private AnyButtonPressObservable m_AnyButtonPressObservable;

        internal InputSettings m_Settings;
        internal InputActionAsset m_Actions;
        internal InputMetrics m_Metrics;
        internal float m_PollingFrequency = 60f;
        internal bool m_Initialized;
        private bool m_IsUpdating;

        // Reusable unmanaged scratch buffer for large (>1024 B) pre-event device state snapshots (0 B GC, re-entrancy safe)
        private byte* m_SnapshotScratch;
        private int m_SnapshotScratchCapacity;
        private bool m_SnapshotScratchInUse;

        ~InputManager()
        {
            if (m_SnapshotScratch != null)
            {
                System.Runtime.InteropServices.Marshal.FreeHGlobal((IntPtr)m_SnapshotScratch);
                m_SnapshotScratch = null;
                m_SnapshotScratchCapacity = 0;
            }
        }

        private byte* EnsureSnapshotScratch(int requiredBytes)
        {
            if (requiredBytes <= 0) return null;
            if (m_SnapshotScratch == null || m_SnapshotScratchCapacity < requiredBytes)
            {
                if (m_SnapshotScratch != null)
                    System.Runtime.InteropServices.Marshal.FreeHGlobal((IntPtr)m_SnapshotScratch);
                int newCap = Math.Max(requiredBytes, Math.Max(256, m_SnapshotScratchCapacity * 2));
                m_SnapshotScratch = (byte*)System.Runtime.InteropServices.Marshal.AllocHGlobal(newCap);
                m_SnapshotScratchCapacity = newCap;
            }
            return m_SnapshotScratch;
        }

        private bool HasUpdateBeforeRenderDevices()
        {
            for (int i = 0; i < m_DeviceCount; i++)
            {
                var dev = m_Devices[i];
                if (dev != null && dev.updateBeforeRender)
                    return true;
            }
            return false;
        }

        // Events
        internal Action m_OnBeforeUpdate;
        internal Action m_OnAfterUpdate;
        internal Action<InputDevice, InputDeviceChange> m_OnDeviceChange;
        internal Action<object, InputActionChange> m_OnActionChange;
        internal Action<InputAction.CallbackContext> m_OnAnyActionTriggered;
        internal Action m_OnActionsChange;
        internal Action m_OnSettingsChange;
        internal Action<string, InputControlLayoutChange> m_OnLayoutChange;
        internal InputDeviceFindControlLayoutDelegate m_OnFindLayoutForDevice;
        internal InputDeviceCommandDelegate m_OnDeviceCommand;
        internal Action<InputEventPtr, InputDevice> m_OnEvent;

        internal ReadOnlyArray<InputDevice> devices => new ReadOnlyArray<InputDevice>(m_Devices, 0, m_DeviceCount);
        internal ReadOnlyArray<InputDevice> disconnectedDevices => new ReadOnlyArray<InputDevice>(m_DisconnectedDevices, 0, m_DisconnectedDeviceCount);

        internal void Initialize()
        {
            if (m_Initialized)
                return;
            m_Initialized = true;

            if (m_Settings == null)
            {
                m_Settings = ScriptableObject.CreateInstance<InputSettings>();
                m_Settings.hideFlags = HideFlags.HideAndDontSave;
            }

            RegisterBuiltInTypes();
            HookNativeBackend();
            DiscoverInitialNativeDevices();
        }

        internal void DiscoverInitialNativeDevices()
        {
            if (m_IsUpdating)
                return;
            NativeInputSystem.Update(Application.isPlaying ? NativeInputUpdateType.Dynamic : NativeInputUpdateType.Editor);
        }

        internal bool HasNativeDevices()
        {
            for (int i = 0; i < m_DeviceCount; i++)
            {
                var dev = m_Devices[i];
                if (dev != null && (dev.m_DeviceFlags & InputDevice.DeviceFlags.Native) != 0)
                    return true;
            }
            return false;
        }

        private void RegisterBuiltInTypes()
        {
            // Built-in device layouts
            m_Layouts["InputDevice"] = typeof(InputDevice);
            m_Layouts["Keyboard"] = typeof(Keyboard);
            m_Layouts["Mouse"] = typeof(Mouse); m_LayoutBaseNames["Mouse"] = "Pointer";
            m_Layouts["Pointer"] = typeof(Pointer);
            m_Layouts["Touchscreen"] = typeof(Touchscreen); m_LayoutBaseNames["Touchscreen"] = "Pointer";
            m_Layouts["Gamepad"] = typeof(Gamepad);
            m_Layouts["Joystick"] = typeof(Joystick);
            m_Layouts["Pen"] = typeof(Pen); m_LayoutBaseNames["Pen"] = "Pointer";
            m_Layouts["TrackedDevice"] = typeof(TrackedDevice);
            m_Layouts["Sensor"] = typeof(Sensor);
            m_Layouts["Accelerometer"] = typeof(Accelerometer); m_LayoutBaseNames["Accelerometer"] = "Sensor";
            m_Layouts["Gyroscope"] = typeof(Gyroscope); m_LayoutBaseNames["Gyroscope"] = "Sensor";
            m_Layouts["GravitySensor"] = typeof(GravitySensor); m_LayoutBaseNames["GravitySensor"] = "Sensor";
            m_Layouts["AttitudeSensor"] = typeof(AttitudeSensor); m_LayoutBaseNames["AttitudeSensor"] = "Sensor";
            m_Layouts["LinearAccelerationSensor"] = typeof(LinearAccelerationSensor); m_LayoutBaseNames["LinearAccelerationSensor"] = "Sensor";
            m_Layouts["MagneticFieldSensor"] = typeof(MagneticFieldSensor); m_LayoutBaseNames["MagneticFieldSensor"] = "Sensor";
            m_Layouts["LightSensor"] = typeof(LightSensor); m_LayoutBaseNames["LightSensor"] = "Sensor";
            m_Layouts["PressureSensor"] = typeof(PressureSensor); m_LayoutBaseNames["PressureSensor"] = "Sensor";
            m_Layouts["ProximitySensor"] = typeof(ProximitySensor); m_LayoutBaseNames["ProximitySensor"] = "Sensor";
            m_Layouts["HumiditySensor"] = typeof(HumiditySensor); m_LayoutBaseNames["HumiditySensor"] = "Sensor";
            m_Layouts["AmbientTemperatureSensor"] = typeof(AmbientTemperatureSensor); m_LayoutBaseNames["AmbientTemperatureSensor"] = "Sensor";
            m_Layouts["StepCounter"] = typeof(StepCounter); m_LayoutBaseNames["StepCounter"] = "Sensor";
            m_Layouts["HingeAngle"] = typeof(HingeAngle); m_LayoutBaseNames["HingeAngle"] = "Sensor";
            m_Layouts["XInputController"] = typeof(XInput.XInputController); m_LayoutBaseNames["XInputController"] = "Gamepad";
            m_Layouts["DualShockGamepad"] = typeof(DualShock.DualShockGamepad); m_LayoutBaseNames["DualShockGamepad"] = "Gamepad";
            m_Layouts["DualSenseGamepadHID"] = typeof(DualShock.DualSenseGamepadHID); m_LayoutBaseNames["DualSenseGamepadHID"] = "DualShockGamepad";
            m_Layouts["SwitchProControllerHID"] = typeof(Switch.SwitchProControllerHID); m_LayoutBaseNames["SwitchProControllerHID"] = "Gamepad";
            m_Layouts["XRHMD"] = typeof(XR.XRHMD); m_LayoutBaseNames["XRHMD"] = "TrackedDevice";
            m_Layouts["XRController"] = typeof(XR.XRController); m_LayoutBaseNames["XRController"] = "TrackedDevice";

            // Built-in control layouts & inheritance links
            m_Layouts["Axis"] = typeof(Controls.AxisControl);
            m_Layouts["Button"] = typeof(Controls.ButtonControl); m_LayoutBaseNames["Button"] = "Axis";
            m_Layouts["Digital"] = typeof(Controls.ButtonControl); m_LayoutBaseNames["Digital"] = "Button";
            m_Layouts["Key"] = typeof(Controls.KeyControl); m_LayoutBaseNames["Key"] = "Button";
            m_Layouts["DiscreteButton"] = typeof(Controls.DiscreteButtonControl); m_LayoutBaseNames["DiscreteButton"] = "Button";
            m_Layouts["AnyKey"] = typeof(Controls.AnyKeyControl); m_LayoutBaseNames["AnyKey"] = "Button";
            m_Layouts["TouchPress"] = typeof(Controls.TouchPressControl); m_LayoutBaseNames["TouchPress"] = "Button";
            m_Layouts["Integer"] = typeof(Controls.IntegerControl);
            m_Layouts["Double"] = typeof(Controls.DoubleControl);
            m_Layouts["Vector2"] = typeof(Controls.Vector2Control);
            m_Layouts["Stick"] = typeof(Controls.StickControl); m_LayoutBaseNames["Stick"] = "Vector2";
            m_Layouts["Dpad"] = typeof(Controls.DpadControl); m_LayoutBaseNames["Dpad"] = "Vector2";
            m_Layouts["Delta"] = typeof(Controls.DeltaControl); m_LayoutBaseNames["Delta"] = "Vector2";
            m_Layouts["Vector3"] = typeof(Controls.Vector3Control);
            m_Layouts["Quaternion"] = typeof(Controls.QuaternionControl);
            m_Layouts["Touch"] = typeof(Controls.TouchControl);
            m_Layouts["TouchPhase"] = typeof(Controls.TouchPhaseControl);
            m_Layouts["Pose"] = typeof(XR.PoseControl);

            // Built-in processors
            RegisterProcessor(typeof(InvertProcessor), "Invert");
            RegisterProcessor(typeof(InvertVector2Processor), "InvertVector2");
            RegisterProcessor(typeof(InvertVector3Processor), "InvertVector3");
            RegisterProcessor(typeof(ScaleProcessor), "Scale");
            RegisterProcessor(typeof(ScaleVector2Processor), "ScaleVector2");
            RegisterProcessor(typeof(ScaleVector3Processor), "ScaleVector3");
            RegisterProcessor(typeof(ClampProcessor), "Clamp");
            RegisterProcessor(typeof(NormalizeProcessor), "Normalize");
            RegisterProcessor(typeof(NormalizeVector2Processor), "NormalizeVector2");
            RegisterProcessor(typeof(NormalizeVector3Processor), "NormalizeVector3");
            RegisterProcessor(typeof(AxisDeadzoneProcessor), "AxisDeadzone");
            RegisterProcessor(typeof(StickDeadzoneProcessor), "StickDeadzone");
            RegisterProcessor(typeof(EditorWindowSpaceProcessor), "EditorWindowSpace");
            RegisterProcessor(typeof(CompensateDirectionProcessor), "CompensateDirection");
            RegisterProcessor(typeof(CompensateRotationProcessor), "CompensateRotation");

            // Built-in interactions
            RegisterInteraction(typeof(PressInteraction), "Press");
            RegisterInteraction(typeof(TapInteraction), "Tap");
            RegisterInteraction(typeof(SlowTapInteraction), "SlowTap");
            RegisterInteraction(typeof(HoldInteraction), "Hold");
            RegisterInteraction(typeof(MultiTapInteraction), "MultiTap");

            // Built-in composites
            RegisterComposite(typeof(AxisComposite), "1DAxis");
            RegisterComposite(typeof(AxisComposite), "Axis");
            RegisterComposite(typeof(Vector2Composite), "2DVector");
            RegisterComposite(typeof(Vector2Composite), "Dpad");
            RegisterComposite(typeof(Vector3Composite), "3DVector");
            RegisterComposite(typeof(ButtonWithOneModifier), "ButtonWithOneModifier");
            RegisterComposite(typeof(ButtonWithTwoModifiers), "ButtonWithTwoModifiers");
            RegisterComposite(typeof(OneModifierComposite), "OneModifier");
            RegisterComposite(typeof(TwoModifiersComposite), "TwoModifiers");
        }

        private void HookNativeBackend()
        {
            NativeInputSystem.onShouldRunUpdate = OnShouldRunUpdate;
            NativeInputSystem.onBeforeUpdate = OnBeforeNativeUpdate;
            NativeInputSystem.onUpdate = OnNativeUpdate;
            NativeInputSystem.onDeviceDiscovered = OnNativeDeviceDiscovered;
        }

        private bool OnShouldRunUpdate(NativeInputUpdateType updateType)
        {
            var mode = m_Settings != null ? m_Settings.m_UpdateMode : InputSettings.UpdateMode.ProcessEventsInDynamicUpdate;
            if (mode == InputSettings.UpdateMode.ProcessEventsManually)
                return false;
            var baseType = updateType & ~NativeInputUpdateType.IgnoreFocus;
            if (baseType == NativeInputUpdateType.Dynamic)
                return mode == InputSettings.UpdateMode.ProcessEventsInDynamicUpdate;
            if (baseType == NativeInputUpdateType.Fixed)
                return mode == InputSettings.UpdateMode.ProcessEventsInFixedUpdate;
            if (baseType == NativeInputUpdateType.Editor)
                return !Application.isPlaying;
            if (baseType == NativeInputUpdateType.BeforeRender)
                return HasUpdateBeforeRenderDevices();
            return false;
        }

        private void OnNativeDeviceDiscovered(int deviceId, string descriptorJson)
        {
            if (TryGetDeviceById(deviceId) != null)
                return;

            var desc = InputDeviceDescription.FromJson(descriptorJson);
            string layout = FindLayoutForDescription(ref desc, deviceId);
            if (string.IsNullOrEmpty(layout))
                return;

            var dev = CreateDeviceInstance(layout, desc);
            if (dev == null)
                return;
            dev.m_DeviceId = deviceId;
            dev.m_DeviceFlags |= InputDevice.DeviceFlags.Native;
            AddDeviceInternal(dev);
        }

        internal string FindLayoutForDescription(InputDeviceDescription desc, int deviceId = InputDevice.InvalidDeviceId)
        {
            return FindLayoutForDescription(ref desc, deviceId);
        }

        internal string FindLayoutForDescription(ref InputDeviceDescription desc, int deviceId = InputDevice.InvalidDeviceId)
        {
            // Check explicit matchers first
            float bestScore = 0f;
            string matchedLayout = null;
            for (int i = 0; i < m_Matchers.Count; i++)
            {
                float score = m_Matchers[i].matcher.MatchPercentage(desc);
                if (score > bestScore)
                {
                    bestScore = score;
                    matchedLayout = m_Matchers[i].layout;
                }
            }

            if (matchedLayout == null)
            {
                // Built-in standard device class matching
                string dc = desc.deviceClass ?? "";
                if (dc.Equals("Keyboard", StringComparison.OrdinalIgnoreCase)) matchedLayout = "Keyboard";
                else if (dc.Equals("Mouse", StringComparison.OrdinalIgnoreCase)) matchedLayout = "Mouse";
                else if (dc.Equals("Pen", StringComparison.OrdinalIgnoreCase)) matchedLayout = "Pen";
                else if (dc.Equals("Touchscreen", StringComparison.OrdinalIgnoreCase)) matchedLayout = "Touchscreen";
                else if (dc.Equals("Gamepad", StringComparison.OrdinalIgnoreCase)) matchedLayout = "Gamepad";
                else if (dc.Equals("Joystick", StringComparison.OrdinalIgnoreCase)) matchedLayout = "Joystick";
                else if (!string.IsNullOrEmpty(dc) && m_Layouts.ContainsKey(dc)) matchedLayout = dc;
            }

            if (m_OnFindLayoutForDevice != null)
            {
                InputDeviceExecuteCommandDelegate execCmd = deviceId != InputDevice.InvalidDeviceId
                    ? (InputDeviceExecuteCommandDelegate)((ref InputDeviceCommand cmd) =>
                    {
                        var ptr = (InputDeviceCommand*)UnsafeUtility.AddressOf(ref cmd);
                        return NativeInputSystem.IOCTL(deviceId, ptr->type, (IntPtr)ptr->payloadPtr, ptr->payloadSizeInBytes);
                    })
                    : null;

                var delegates = m_OnFindLayoutForDevice.GetInvocationList();
                for (int i = 0; i < delegates.Length; i++)
                {
                    if (delegates[i] is InputDeviceFindControlLayoutDelegate cb)
                    {
                        string overrideLayout = cb(ref desc, matchedLayout, execCmd);
                        if (!string.IsNullOrEmpty(overrideLayout))
                            matchedLayout = overrideLayout;
                    }
                }
            }

            return matchedLayout;
        }

        private void OnBeforeNativeUpdate(NativeInputUpdateType updateType)
        {
            var baseType = (InputUpdateType)((int)updateType & 0x7FFFFFFF);
            InputState.s_CurrentUpdateType = baseType;

            double now = NativeInputSystem.currentTime - NativeInputSystem.currentTimeOffsetToRealtimeSinceStartup;
            if (now > InputState.s_CurrentTime)
                InputState.s_CurrentTime = now;

            if (baseType == InputUpdateType.BeforeRender)
            {
                // BeforeRender must NOT advance s_UpdateCount, flip non-BeforeRender devices,
                // or clear EnhancedTouch frame boundaries (otherwise Dynamic/Fixed updates lose presses/deltas!).
                for (int i = 0; i < m_DeviceCount; i++)
                {
                    var dev = m_Devices[i];
                    if (dev == null || !dev.updateBeforeRender) continue;
                    dev.FlipStateBuffers();
                    if (dev is IInputStateCallbackReceiver receiver)
                        receiver.OnNextUpdate();
                }
                m_OnBeforeUpdate?.Invoke();
                return;
            }

            InputState.s_UpdateCount++;
            if (Application.isPlaying)
                InputState.CurrentDynamicUpdateCount();
            else if (baseType == InputUpdateType.Editor || baseType == InputUpdateType.Dynamic)
                InputState.s_DynamicUpdateCount++;

            // Flip buffers & reset per-frame delta controls on all devices (0 B alloc)
            for (int i = 0; i < m_DeviceCount; i++)
            {
                var dev = m_Devices[i];
                if (dev == null) continue;
                dev.FlipStateBuffers();
                if (dev is IInputStateCallbackReceiver receiver)
                    receiver.OnNextUpdate();
            }

            // Advance EnhancedTouch frame boundary (clears previous-frame ended touches, 0 B alloc)
            EnhancedTouch.Touch.OnBeforeUpdate();

            m_OnBeforeUpdate?.Invoke();
        }

        private void OnNativeUpdate(NativeInputUpdateType updateType, NativeInputEventBuffer* buffer)
        {
            if (m_IsUpdating)
                return;
            m_IsUpdating = true;
            try
            {
                var baseType = (InputUpdateType)((int)updateType & 0x7FFFFFFF);
                bool isBeforeRender = baseType == InputUpdateType.BeforeRender;
                double now = InputState.currentTime;
                m_DirtyDeviceCount = 0;
                m_CurrentDirtyEpoch++;

                if (buffer != null && buffer->eventBuffer != null && buffer->eventCount > 0)
                {
                    if (isBeforeRender)
                    {
                        // Process only events targeting updateBeforeRender devices; compact all other
                        // events back to the front of buffer->eventBuffer for Dynamic/Fixed update.
                        var cur = (InputEvent*)buffer->eventBuffer;
                        byte* writePtr = (byte*)buffer->eventBuffer;
                        int count = buffer->eventCount;
                        int keptCount = 0;
                        for (int i = 0; i < count; i++)
                        {
                            uint alignedSize = InputEvent.AlignSizeInBytes(cur->sizeInBytes);
                            var next = (InputEvent*)((byte*)cur + alignedSize);
                            var dev = TryGetDeviceById(cur->deviceId);
                            if (dev != null && dev.updateBeforeRender)
                            {
                                ProcessSingleEvent(new InputEventPtr(cur));
                            }
                            else
                            {
                                if (writePtr != (byte*)cur)
                                    UnsafeUtility.MemMove(writePtr, cur, alignedSize);
                                writePtr += alignedSize;
                                keptCount++;
                            }
                            cur = next;
                        }
                        buffer->eventCount = keptCount;
                        buffer->sizeInBytes = (int)(writePtr - (byte*)buffer->eventBuffer);
                    }
                    else
                    {
                        var cur = (InputEvent*)buffer->eventBuffer;
                        int count = buffer->eventCount;
                        for (int i = 0; i < count; i++)
                        {
                            var evPtr = new InputEventPtr(cur);
                            ProcessSingleEvent(evPtr);
                            cur = InputEvent.GetNextInMemory(cur);
                        }
                        buffer->eventCount = 0;
                        buffer->sizeInBytes = 0;
                    }
                }

                // Clear dirty device scratch list (actions already evaluated per event in order!)
                for (int i = 0; i < m_DirtyDeviceCount; i++)
                    m_DirtyDevices[i] = null;
                m_DirtyDeviceCount = 0;

                // Evaluate any active interaction timeouts (Hold, Tap, MultiTap) — 0 B alloc!
                if (!isBeforeRender && m_TimedActions.Count > 0)
                {
                    EvaluateTimedActions(now);
                }

                m_Metrics.totalUpdateCount++;
                m_OnAfterUpdate?.Invoke();
            }
            finally
            {
                m_IsUpdating = false;
            }
        }

        private void ProcessSingleEvent(InputEventPtr evPtr)
        {
            m_Metrics.totalEventCount++;
            m_Metrics.totalEventBytes += (int)evPtr.sizeInBytes;

            var dev = TryGetDeviceById(evPtr.deviceId);
            if (m_OnEvent != null)
            {
                m_OnEvent(evPtr, dev);
                if (evPtr.handled)
                    return;
            }

            if (dev == null || !dev.enabled)
                return;

            FourCC type = evPtr.type;
            if (type == StateEvent.Type || type == DeltaStateEvent.Type)
            {
                ProcessEventForDevice(dev, evPtr);
            }
            else if (type == TextEvent.Type)
            {
                if (dev is ITextInputReceiver textRecv)
                {
                    var te = (TextEvent*)evPtr.data;
                    textRecv.OnTextInput((char)te->character);
                }
            }
            else if (type == IMECompositionEvent.Type)
            {
                if (dev is ITextInputReceiver textRecv)
                {
                    var ie = (IMECompositionEvent*)evPtr.data;
                    textRecv.OnIMECompositionChanged(ie->compositionString);
                }
            }
            else if (type == DeviceRemoveEvent.Type)
            {
                RemoveDevice(dev);
            }
            else if (type == DeviceConfigurationEvent.Type)
            {
                dev.NotifyConfigurationChanged();
                m_OnDeviceChange?.Invoke(dev, InputDeviceChange.ConfigurationChanged);
            }
            else if (type == DeviceResetEvent.Type)
            {
                var re = (DeviceResetEvent*)evPtr.data;
                InputSystem.ResetDevice(dev, re->hardReset);
            }
        }

        internal void ProcessEventForDevice(InputDevice dev, InputEventPtr evPtr)
        {
            if (dev.m_CurrentStatePtr == null)
                return;

            double evTime = evPtr.internalTime > 0.0 ? evPtr.time : InputState.currentTime;
            bool sameUpdate = dev.m_CurrentUpdateStepCount == InputState.s_UpdateCount && InputState.s_UpdateCount > 0;
            bool hasFloatButtons = dev.m_FloatButtonControls != null && dev.m_FloatButtonControls.Length > 0;
            bool needAnyButtonSnap = m_AnyButtonPressObservable != null && m_AnyButtonPressObservable.HasObservers;
            bool hasStateMonitors = HasStateMonitorsForDevice(dev);

            // Pre-event snapshot only when float buttons, onAnyButtonPress, or state change monitors exist (0 B GC, re-entrancy safe)
            int snapSize = (hasFloatButtons || needAnyButtonSnap || hasStateMonitors) && dev.m_StateSizeInBytes > 0 ? dev.m_StateSizeInBytes : 0;
            byte* prevSnap = null;
            bool usedSharedScratch = false;
            bool usedTempHGlobal = false;
            if (snapSize > 0 && snapSize <= 1024)
            {
                byte* stackBuf = stackalloc byte[snapSize];
                prevSnap = stackBuf;
                UnsafeUtility.MemCpy(prevSnap, dev.m_CurrentStatePtr, snapSize);
            }
            else if (snapSize > 1024)
            {
                if (!m_SnapshotScratchInUse)
                {
                    prevSnap = EnsureSnapshotScratch(snapSize);
                    m_SnapshotScratchInUse = true;
                    usedSharedScratch = true;
                }
                else
                {
                    prevSnap = (byte*)System.Runtime.InteropServices.Marshal.AllocHGlobal(snapSize);
                    usedTempHGlobal = true;
                }
                UnsafeUtility.MemCpy(prevSnap, dev.m_CurrentStatePtr, snapSize);
            }

            try
            {
            FourCC type = evPtr.type;
            if (type == StateEvent.Type)
            {
                var se = (StateEvent*)evPtr.data;
                if (dev is Touchscreen ts && se->stateFormat == TouchState.Format)
                {
                    ts.ApplyTouchStateEvent((TouchState*)se->state, evTime);
                }
                else
                {
                    // Accumulate delta/scroll across multiple events in the same update!
                    Vector2 prevMouseDelta = Vector2.zero;
                    Vector2 prevMouseScroll = Vector2.zero;
                    bool accMouse = sameUpdate && dev is Mouse && dev.m_StateSizeInBytes >= 24;
                    bool accPen = !accMouse && sameUpdate && dev is Pen && dev.m_StateSizeInBytes >= 16;
                    bool accPtr = !accMouse && !accPen && sameUpdate && dev is Pointer && !(dev is Touchscreen) && dev.m_StateSizeInBytes >= 20;
                    if (accMouse)
                    {
                        prevMouseDelta = *(Vector2*)((byte*)dev.m_CurrentStatePtr + 8);
                        prevMouseScroll = *(Vector2*)((byte*)dev.m_CurrentStatePtr + 16);
                    }
                    else if (accPen)
                    {
                        prevMouseDelta = *(Vector2*)((byte*)dev.m_CurrentStatePtr + 8);
                    }
                    else if (accPtr)
                    {
                        prevMouseDelta = *(Vector2*)((byte*)dev.m_CurrentStatePtr + 12);
                    }

                    int copySize = (int)Math.Min(se->stateSizeInBytes, (uint)dev.m_StateSizeInBytes);
                    if (copySize > 0)
                    {
                        dev.RecordBitTransitions(se->state, 0, copySize);
                        UnsafeUtility.MemCpy(dev.m_CurrentStatePtr, se->state, copySize);
                    }

                    if (accMouse)
                    {
                        *(Vector2*)((byte*)dev.m_CurrentStatePtr + 8) += prevMouseDelta;
                        *(Vector2*)((byte*)dev.m_CurrentStatePtr + 16) += prevMouseScroll;
                    }
                    else if (accPen)
                    {
                        *(Vector2*)((byte*)dev.m_CurrentStatePtr + 8) += prevMouseDelta;
                    }
                    else if (accPtr)
                    {
                        *(Vector2*)((byte*)dev.m_CurrentStatePtr + 12) += prevMouseDelta;
                    }
                }
            }
            else if (type == DeltaStateEvent.Type)
            {
                var de = (DeltaStateEvent*)evPtr.data;
                ApplyDeltaStateEvent(dev.m_CurrentStatePtr, dev.m_StateSizeInBytes, de, dev, sameUpdate);
            }

            if (prevSnap != null)
                dev.RecordFloatButtonTransitions(prevSnap);

            dev.m_LastUpdateTimeInternal = evPtr.internalTime;
            dev.m_CurrentUpdateStepCount = InputState.s_UpdateCount;
            dev.MakeCurrent();
            MarkDeviceDirty(dev);

            // Notify any active onAnyButtonPress subscribers (0 B alloc when unused)
            if (m_AnyButtonPressObservable != null && m_AnyButtonPressObservable.HasObservers)
                m_AnyButtonPressObservable.NotifyFromDevice(dev, prevSnap);

            // Notify any registered IInputStateChangeMonitor entries whose control actually changed (0 B GC steady-state)
            if (hasStateMonitors)
                NotifyStateMonitors(dev, prevSnap, evTime, evPtr);
            }
            finally
            {
                if (usedSharedScratch)
                    m_SnapshotScratchInUse = false;
                if (usedTempHGlobal && prevSnap != null)
                    System.Runtime.InteropServices.Marshal.FreeHGlobal((IntPtr)prevSnap);
            }

            // Evaluate subscribed actions immediately per event using the event's timestamp (0 B alloc!)
            EvaluateActionsForDevice(dev, evTime);
        }

        internal static void ApplyDeltaStateEvent(void* dstStatePtr, int dstStateSize, DeltaStateEvent* de, InputDevice transitionDevice, bool sameUpdate)
        {
            if (dstStatePtr == null || dstStateSize <= 0 || de == null)
                return;

            uint off = de->stateOffset;
            uint sz = de->deltaStateSizeInBytes;
            if (off >= (uint)dstStateSize || sz == 0)
                return;

            if (de->stateFormat == InputStateBlock.FormatBitDelta)
            {
                uint halfSz = sz >> 1;
                if (halfSz == 0)
                    return;
                uint copySize = Math.Min(halfSz, (uint)dstStateSize - off);
                byte* vals = (byte*)de->deltaState;
                byte* masks = vals + halfSz;
                byte* cur = (byte*)dstStatePtr + off;
                byte* pr = transitionDevice != null && transitionDevice.m_PressedThisFrameMask != null
                    ? (byte*)transitionDevice.m_PressedThisFrameMask + off : null;
                byte* rl = transitionDevice != null && transitionDevice.m_ReleasedThisFrameMask != null
                    ? (byte*)transitionDevice.m_ReleasedThisFrameMask + off : null;

                for (uint i = 0; i < copySize; i++)
                {
                    byte m = masks[i];
                    if (m == 0) continue;
                    byte oldB = cur[i];
                    byte newB = (byte)((oldB & ~m) | (vals[i] & m));
                    if (pr != null) pr[i] |= (byte)((~oldB) & newB);
                    if (rl != null) rl[i] |= (byte)(oldB & (~newB));
                    cur[i] = newB;
                }
                return;
            }

            uint byteCopySize = Math.Min(sz, (uint)dstStateSize - off);
            bool accDeltaVec2 = transitionDevice != null && sameUpdate && byteCopySize == 8 && (
                (transitionDevice is Mouse && (off == 8 || off == 16)) ||
                (transitionDevice is Pen && off == 8) ||
                (transitionDevice is Pointer && !(transitionDevice is Mouse) && !(transitionDevice is Pen) && !(transitionDevice is Touchscreen) && off == 12));
            Vector2 prevVec = accDeltaVec2 ? *(Vector2*)((byte*)dstStatePtr + off) : Vector2.zero;

            if (transitionDevice != null)
                transitionDevice.RecordBitTransitions(de->deltaState, (int)off, (int)byteCopySize);
            UnsafeUtility.MemCpy((byte*)dstStatePtr + off, de->deltaState, byteCopySize);

            if (accDeltaVec2)
                *(Vector2*)((byte*)dstStatePtr + off) += prevVec;
        }

        private void MarkDeviceDirty(InputDevice dev)
        {
            // Avoid duplicates in m_DirtyDevices using linear check (usually 1-4 dirty devices per frame)
            for (int i = 0; i < m_DirtyDeviceCount; i++)
            {
                if (ReferenceEquals(m_DirtyDevices[i], dev))
                    return;
            }
            if (m_DirtyDeviceCount >= m_DirtyDevices.Length)
                Array.Resize(ref m_DirtyDevices, m_DirtyDevices.Length * 2);
            m_DirtyDevices[m_DirtyDeviceCount++] = dev;
        }

        internal bool HasStateMonitorsForDevice(InputDevice dev)
        {
            if (dev == null) return false;
            int monCount = m_StateMonitors.Count;
            for (int i = 0; i < monCount; i++)
            {
                if (m_StateMonitors[i].control != null && m_StateMonitors[i].control.device == dev)
                    return true;
            }
            return false;
        }

        internal void NotifyDeviceStateChanged(InputDevice dev, double time, byte* prevStateSnap = null)
        {
            if (HasStateMonitorsForDevice(dev))
                NotifyStateMonitors(dev, prevStateSnap, time, default);
            EvaluateActionsForDevice(dev, time);
        }

        private static bool HasControlStateChanged(InputControl control, byte* prevDeviceState, byte* curDeviceState, int deviceStateSize)
        {
            if (prevDeviceState == null || curDeviceState == null || deviceStateSize <= 0)
                return true;
            var dev = control.device;
            if (dev == null)
                return true;
            uint sizeInBits = control.m_StateBlock.sizeInBits;
            if (sizeInBits == 0)
                return false;

            uint relByteOffset = (control.m_StateBlock.byteOffset - dev.m_StateBlock.byteOffset)
                + (control.m_StateBlock.bitOffset >> 3);
            uint localBitOffset = control.m_StateBlock.bitOffset & 7u;
            uint byteSpan = (localBitOffset + sizeInBits + 7u) >> 3;
            if (relByteOffset + byteSpan > (uint)deviceStateSize)
                return false;

            if (localBitOffset == 0u && (sizeInBits & 7u) == 0u)
                return UnsafeUtility.MemCmp(prevDeviceState + relByteOffset, curDeviceState + relByteOffset, byteSpan) != 0;

            if (sizeInBits <= 32u)
            {
                uint oldBits = InputStateBlock.ReadUIntBits(prevDeviceState + relByteOffset, localBitOffset, sizeInBits);
                uint newBits = InputStateBlock.ReadUIntBits(curDeviceState + relByteOffset, localBitOffset, sizeInBits);
                return oldBits != newBits;
            }

            return UnsafeUtility.MemCmp(prevDeviceState + relByteOffset, curDeviceState + relByteOffset, byteSpan) != 0;
        }

        private void NotifyStateMonitors(InputDevice dev, byte* prevDeviceState, double time, InputEventPtr evPtr)
        {
            int monCount = m_StateMonitors.Count;
            if (monCount == 0 || dev == null)
                return;

            byte* curDeviceState = (byte*)dev.m_CurrentStatePtr;
            int deviceStateSize = dev.m_StateSizeInBytes;

            bool usingMonScratch = m_MonitorScratch.Count == 0;
            List<StateMonitorEntry> monSnap = usingMonScratch ? m_MonitorScratch : new List<StateMonitorEntry>(monCount);
            for (int i = 0; i < monCount; i++)
            {
                var entry = m_StateMonitors[i];
                if (entry.control != null && entry.control.device == dev
                    && HasControlStateChanged(entry.control, prevDeviceState, curDeviceState, deviceStateSize))
                {
                    monSnap.Add(entry);
                }
            }
            if (monSnap.Count == 0)
                return;
            try
            {
                for (int i = 0; i < monSnap.Count; i++)
                {
                    var entry = monSnap[i];
                    entry.monitor?.NotifyControlStateChanged(entry.control, time, evPtr, entry.monitorIndex);
                }
            }
            finally
            {
                if (usingMonScratch)
                    m_MonitorScratch.Clear();
            }
        }

        private void EvaluateActionsForDevice(InputDevice dev, double time)
        {
            int id = dev.m_DeviceId;
            if ((uint)id >= (uint)m_DeviceActionSubscribers.Length)
                return;
            var subs = m_DeviceActionSubscribers[id];
            if (subs == null || subs.Count == 0)
                return;

            // Snapshot into reusable scratch buffer (0 B GC steady-state; re-entrant fallback uses local copy)
            // so disabling/disposing an action inside a callback cannot shift indices and skip sibling actions.
            int subCount = subs.Count;
            bool usingScratch = m_EvalActionScratch.Count == 0;
            List<InputAction> snapshot = usingScratch ? m_EvalActionScratch : new List<InputAction>(subCount);
            for (int i = 0; i < subCount; i++)
                snapshot.Add(subs[i]);

            try
            {
                for (int i = 0; i < snapshot.Count; i++)
                {
                    var action = snapshot[i];
                    if (action != null && action.enabled)
                    {
                        action.EvaluateOnDeviceChange(dev, time);
                    }
                }
            }
            finally
            {
                if (usingScratch)
                    m_EvalActionScratch.Clear();
            }
        }

        private void EvaluateTimedActions(double now)
        {
            for (int i = m_TimedActions.Count - 1; i >= 0; i--)
            {
                if (i >= m_TimedActions.Count) continue;
                var action = m_TimedActions[i];
                if (action == null || !action.enabled || !action.HasActiveTimeout)
                {
                    m_TimedActions.RemoveAt(i);
                    continue;
                }
                action.CheckTimeouts(now);
            }
        }

        internal void RegisterTimedAction(InputAction action)
        {
            for (int i = 0; i < m_TimedActions.Count; i++)
            {
                if (ReferenceEquals(m_TimedActions[i], action))
                    return;
            }
            m_TimedActions.Add(action);
        }

        internal void UnregisterTimedAction(InputAction action)
        {
            for (int i = m_TimedActions.Count - 1; i >= 0; i--)
            {
                if (ReferenceEquals(m_TimedActions[i], action))
                {
                    m_TimedActions.RemoveAt(i);
                    return;
                }
            }
        }

        internal void RegisterActionSubscription(InputAction action, int deviceId)
        {
            if (deviceId <= 0) return;
            EnsureDeviceIdCapacity(deviceId);
            var list = m_DeviceActionSubscribers[deviceId];
            if (list == null)
            {
                list = new List<InputAction>(8);
                m_DeviceActionSubscribers[deviceId] = list;
            }
            for (int i = 0; i < list.Count; i++)
            {
                if (ReferenceEquals(list[i], action))
                    return;
            }
            list.Add(action);
        }

        internal void UnregisterActionSubscriptions(InputAction action)
        {
            for (int d = 0; d < m_DeviceActionSubscribers.Length; d++)
            {
                var list = m_DeviceActionSubscribers[d];
                if (list == null) continue;
                for (int i = list.Count - 1; i >= 0; i--)
                {
                    if (ReferenceEquals(list[i], action))
                        list.RemoveAt(i);
                }
            }
            UnregisterTimedAction(action);
        }

        internal void RegisterEnabledAction(InputAction action)
        {
            for (int i = 0; i < m_EnabledActions.Count; i++)
            {
                if (ReferenceEquals(m_EnabledActions[i], action)) return;
            }
            m_EnabledActions.Add(action);
        }

        internal void UnregisterEnabledAction(InputAction action)
        {
            for (int i = m_EnabledActions.Count - 1; i >= 0; i--)
            {
                if (ReferenceEquals(m_EnabledActions[i], action))
                {
                    m_EnabledActions.RemoveAt(i);
                    return;
                }
            }
        }

        internal void RebindAllEnabledActions()
        {
            int count = m_EnabledActions.Count;
            if (count == 0) return;

            // Snapshot into reusable scratch buffer (or local copy if re-entered) so a canceled callback
            // calling Disable()/Dispose() during ResolveBindings() cannot shift indices and skip sibling actions.
            List<InputAction> snapshot;
            bool usingScratch = m_RebindScratch.Count == 0;
            if (usingScratch)
            {
                snapshot = m_RebindScratch;
                for (int i = 0; i < count; i++)
                    snapshot.Add(m_EnabledActions[i]);
            }
            else
            {
                snapshot = new List<InputAction>(m_EnabledActions);
            }

            try
            {
                for (int i = 0; i < snapshot.Count; i++)
                {
                    var a = snapshot[i];
                    if (a != null && a.enabled)
                        a.ResolveBindings();
                }
            }
            finally
            {
                if (usingScratch)
                    m_RebindScratch.Clear();
            }
        }

        internal List<InputAction> ListEnabledActions()
        {
            return new List<InputAction>(m_EnabledActions);
        }

        internal int ListEnabledActions(List<InputAction> outList)
        {
            if (outList == null) throw new ArgumentNullException(nameof(outList));
            outList.AddRange(m_EnabledActions);
            return m_EnabledActions.Count;
        }

        internal void DisableAllEnabledActions()
        {
            for (int i = m_EnabledActions.Count - 1; i >= 0; i--)
            {
                if (i < m_EnabledActions.Count)
                    m_EnabledActions[i]?.Disable();
            }
        }

        internal void EnsureDeviceIdCapacity(int deviceId)
        {
            if (deviceId >= m_DevicesById.Length)
            {
                int newLen = Math.Max(deviceId + 16, m_DevicesById.Length * 2);
                Array.Resize(ref m_DevicesById, newLen);
                Array.Resize(ref m_DeviceActionSubscribers, newLen);
            }
        }

        internal InputDevice TryGetDeviceById(int deviceId)
        {
            if ((uint)deviceId < (uint)m_DevicesById.Length)
                return m_DevicesById[deviceId];
            return null;
        }

        internal InputDevice CreateDeviceInstance(string layout, InputDeviceDescription description)
        {
            InputControlLayout resolvedLayout = !string.IsNullOrEmpty(layout) ? LoadLayout(layout) : null;
            Type type = resolvedLayout?.type;
            if (type == null && !string.IsNullOrEmpty(layout))
                m_Layouts.TryGetValue(layout, out type);
            if (type == null && resolvedLayout != null)
            {
                string baseName = GetNameOfBaseLayout(layout);
                int guard = 0;
                while (!string.IsNullOrEmpty(baseName) && type == null && guard++ < 16)
                {
                    m_Layouts.TryGetValue(baseName, out type);
                    baseName = GetNameOfBaseLayout(baseName);
                }
            }
            if (type == null || !typeof(InputDevice).IsAssignableFrom(type) || type.IsAbstract)
                type = typeof(InputDevice);

            var dev = (InputDevice)Activator.CreateInstance(type);
            dev.m_Description = description;
            DeviceControlFactory.BuildDevice(dev, string.IsNullOrEmpty(layout) ? type.Name : layout, resolvedLayout);
            return dev;
        }

        internal InputDevice AddDevice(string layout, string name = null, string variants = null)
        {
            var desc = new InputDeviceDescription { deviceClass = layout, product = name ?? layout };
            var dev = CreateDeviceInstance(layout, desc);
            if (!string.IsNullOrEmpty(name)) dev.m_Name = new InternedString(name);
            if (!string.IsNullOrEmpty(variants)) dev.m_Variants = new InternedString(variants);
            dev.m_DeviceId = NativeInputSystem.AllocateDeviceId();
            AddDeviceInternal(dev);
            return dev;
        }

        internal TDevice AddDevice<TDevice>(string name = null) where TDevice : InputDevice
        {
            string layout = typeof(TDevice).Name;
            if (!m_Layouts.ContainsKey(layout))
                m_Layouts[layout] = typeof(TDevice);
            var dev = (TDevice)Activator.CreateInstance(typeof(TDevice));
            dev.m_Description = new InputDeviceDescription { deviceClass = layout, product = name ?? layout };
            var resolvedLayout = LoadLayout(layout);
            DeviceControlFactory.BuildDevice(dev, layout, resolvedLayout);
            if (!string.IsNullOrEmpty(name)) dev.m_Name = new InternedString(name);
            dev.m_DeviceId = NativeInputSystem.AllocateDeviceId();
            AddDeviceInternal(dev);
            return dev;
        }

        internal void AddDeviceInternal(InputDevice device)
        {
            if (device == null) throw new ArgumentNullException(nameof(device));
            if (device.added) return;
            if (device.m_DeviceId == InputDevice.InvalidDeviceId)
                device.m_DeviceId = NativeInputSystem.AllocateDeviceId();

            EnsureDeviceIdCapacity(device.m_DeviceId);
            if (m_DeviceCount >= m_Devices.Length)
                Array.Resize(ref m_Devices, m_Devices.Length * 2);

            device.m_DeviceIndex = m_DeviceCount;
            m_Devices[m_DeviceCount++] = device;
            m_DevicesById[device.m_DeviceId] = device;
            device.m_DeviceFlags |= InputDevice.DeviceFlags.Added;

            if (m_DeviceCount > m_Metrics.maxNumDevices)
                m_Metrics.maxNumDevices = m_DeviceCount;
            int totalStateBytes = 0;
            for (int i = 0; i < m_DeviceCount; i++)
                if (m_Devices[i] != null) totalStateBytes += m_Devices[i].m_StateSizeInBytes;
            if (totalStateBytes > m_Metrics.maxStateSizeInBytes)
                m_Metrics.maxStateSizeInBytes = totalStateBytes;

            device.NotifyAdded();
            device.MakeCurrent();
            RebindAllEnabledActions();
            m_OnDeviceChange?.Invoke(device, InputDeviceChange.Added);
        }

        internal InputMetrics GetMetrics()
        {
            var m = m_Metrics;
            m.currentNumDevices = m_DeviceCount;
            if (m_DeviceCount > m.maxNumDevices)
                m.maxNumDevices = m_DeviceCount;
            int controls = 0;
            int stateBytes = 0;
            for (int i = 0; i < m_DeviceCount; i++)
            {
                var dev = m_Devices[i];
                if (dev == null) continue;
                controls += dev.m_AllControls != null ? dev.m_AllControls.Length : 0;
                stateBytes += dev.m_StateSizeInBytes;
            }
            m.currentControlCount = controls;
            m.currentStateSizeInBytes = stateBytes;
            if (stateBytes > m.maxStateSizeInBytes)
                m.maxStateSizeInBytes = stateBytes;

            int layoutCount = m_Layouts.Count;
            foreach (var k in m_LayoutJson.Keys)
                if (!m_Layouts.ContainsKey(k)) layoutCount++;
            foreach (var k in m_LayoutBuilders.Keys)
                if (!m_Layouts.ContainsKey(k) && !m_LayoutJson.ContainsKey(k)) layoutCount++;
            m.currentLayoutCount = layoutCount;
            m_Metrics = m;
            return m;
        }

        internal void RemoveDevice(InputDevice device)
        {
            if (device == null || !device.added)
                return;

            int idx = device.m_DeviceIndex;
            if (idx >= 0 && idx < m_DeviceCount && ReferenceEquals(m_Devices[idx], device))
            {
                for (int i = idx; i < m_DeviceCount - 1; i++)
                {
                    m_Devices[i] = m_Devices[i + 1];
                    m_Devices[i].m_DeviceIndex = i;
                }
                m_Devices[--m_DeviceCount] = null;
            }
            else
            {
                for (int i = 0; i < m_DeviceCount; i++)
                {
                    if (ReferenceEquals(m_Devices[i], device))
                    {
                        for (int j = i; j < m_DeviceCount - 1; j++)
                        {
                            m_Devices[j] = m_Devices[j + 1];
                            m_Devices[j].m_DeviceIndex = j;
                        }
                        m_Devices[--m_DeviceCount] = null;
                        break;
                    }
                }
            }

            if ((uint)device.m_DeviceId < (uint)m_DevicesById.Length)
            {
                m_DevicesById[device.m_DeviceId] = null;
                var subs = m_DeviceActionSubscribers[device.m_DeviceId];
                subs?.Clear();
            }

            device.m_DeviceIndex = -1;
            device.m_DeviceFlags &= ~InputDevice.DeviceFlags.Added;

            // Remove state change monitors referencing this device
            for (int i = m_StateMonitors.Count - 1; i >= 0; i--)
            {
                if (m_StateMonitors[i].control?.device == device)
                    m_StateMonitors.RemoveAt(i);
            }

            device.NotifyRemoved();
            m_OnDeviceChange?.Invoke(device, InputDeviceChange.Removed);
            RebindAllEnabledActions();
            device.FreeStateBuffers();
        }

        internal void Update()
        {
            var updateType = Application.isPlaying
                ? (m_Settings != null && m_Settings.m_UpdateMode == InputSettings.UpdateMode.ProcessEventsInFixedUpdate
                    ? NativeInputUpdateType.Fixed
                    : NativeInputUpdateType.Dynamic)
                : NativeInputUpdateType.Editor;

            // Temporarily bypass ProcessEventsManually gate when user explicitly invokes InputSystem.Update()
            var prev = NativeInputSystem.onShouldRunUpdate;
            NativeInputSystem.onShouldRunUpdate = null;
            try
            {
                NativeInputSystem.Update(updateType);
            }
            finally
            {
                NativeInputSystem.onShouldRunUpdate = prev;
            }
        }

        internal IObservable<InputControl> onAnyButtonPress
        {
            get
            {
                if (m_AnyButtonPressObservable == null)
                    m_AnyButtonPressObservable = new AnyButtonPressObservable();
                return m_AnyButtonPressObservable;
            }
        }

        private sealed class AnyButtonPressObservable : IObservable<InputControl>
        {
            private readonly List<IObserver<InputControl>> m_Observers = new List<IObserver<InputControl>>(2);
            public bool HasObservers => m_Observers.Count > 0;

            public IDisposable Subscribe(IObserver<InputControl> observer)
            {
                if (observer == null) throw new ArgumentNullException(nameof(observer));
                m_Observers.Add(observer);
                return new Subscription(this, observer);
            }

            internal void NotifyFromDevice(InputDevice dev, void* prevSnap)
            {
                var btns = dev.m_ButtonControls;
                if (btns == null || btns.Length == 0 || m_Observers.Count == 0 || dev.m_CurrentStatePtr == null) return;

                void* prevPtr = prevSnap != null ? prevSnap : dev.m_PreviousStatePtr;
                for (int i = 0; i < btns.Length; i++)
                {
                    var btn = btns[i];
                    if (btn == null) continue;
                    bool pressedNow = false;
                    if (btn.m_StateBlock.format == InputStateBlock.FormatBit && btn.m_StateBlock.sizeInBits == 1)
                    {
                        uint byteIdx = btn.m_StateBlock.byteOffset + (btn.m_StateBlock.bitOffset >> 3);
                        int mask = 1 << (int)(btn.m_StateBlock.bitOffset & 7u);
                        if (byteIdx < (uint)dev.m_StateSizeInBytes)
                        {
                            bool curDown = (((byte*)dev.m_CurrentStatePtr)[byteIdx] & mask) != 0;
                            bool prevDown = prevPtr != null && ((((byte*)prevPtr)[byteIdx] & mask) != 0);
                            pressedNow = curDown && !prevDown;
                        }
                    }
                    else if (prevPtr != null)
                    {
                        pressedNow = btn.IsValueConsideredPressed(btn.ReadValueFromState(dev.m_CurrentStatePtr)) &&
                            !btn.IsValueConsideredPressed(btn.ReadValueFromState(prevPtr));
                    }

                    if (pressedNow)
                    {
                        for (int j = m_Observers.Count - 1; j >= 0; j--)
                        {
                            if (j < m_Observers.Count)
                                m_Observers[j]?.OnNext(btn);
                        }
                    }
                }
            }

            private sealed class Subscription : IDisposable
            {
                private AnyButtonPressObservable m_Owner;
                private IObserver<InputControl> m_Observer;
                public Subscription(AnyButtonPressObservable owner, IObserver<InputControl> obs) { m_Owner = owner; m_Observer = obs; }
                public void Dispose()
                {
                    if (m_Owner != null && m_Observer != null)
                        m_Owner.m_Observers.Remove(m_Observer);
                    m_Owner = null;
                    m_Observer = null;
                }
            }
        }

        internal void RegisterLayout(Type type, string name = null, InputDeviceMatcher? matches = null)
        {
            if (type == null) throw new ArgumentNullException(nameof(type));
            string key = string.IsNullOrEmpty(name) ? type.Name : name;
            m_Layouts[key] = type;
            if (type.BaseType != null && type.BaseType != typeof(object) && type.BaseType != typeof(InputControl) && type.BaseType != typeof(InputDevice))
                m_LayoutBaseNames[key] = type.BaseType.Name;
            if (matches.HasValue && !matches.Value.empty)
                m_Matchers.Add((key, matches.Value));
            m_OnLayoutChange?.Invoke(key, InputControlLayoutChange.Added);
        }

        internal void RegisterLayout(string json, string name = null, InputDeviceMatcher? matches = null)
        {
            if (string.IsNullOrEmpty(json)) throw new ArgumentNullException(nameof(json));
            var obj = InputSystemJson.ParseObject(json);
            string key = string.IsNullOrEmpty(name) ? InputSystemJson.GetString(obj, "name", "") : name;
            if (string.IsNullOrEmpty(key)) return;

            m_LayoutJson[key] = json;
            string ext = InputSystemJson.GetString(obj, "extend", null);
            if (!string.IsNullOrEmpty(ext))
                m_LayoutBaseNames[key] = ext;
            if (matches.HasValue && !matches.Value.empty)
                m_Matchers.Add((key, matches.Value));
            m_OnLayoutChange?.Invoke(key, InputControlLayoutChange.Added);
        }

        internal void RegisterLayoutOverride(string json, string name = null)
        {
            if (string.IsNullOrEmpty(json)) throw new ArgumentNullException(nameof(json));
            var obj = InputSystemJson.ParseObject(json);
            string ext = InputSystemJson.GetString(obj, "extend", null);
            string target = !string.IsNullOrEmpty(ext) ? ext : (name ?? InputSystemJson.GetString(obj, "name", ""));
            if (string.IsNullOrEmpty(target)) return;

            if (!m_LayoutOverrides.TryGetValue(target, out var list))
            {
                list = new List<string>();
                m_LayoutOverrides[target] = list;
            }
            list.Add(json);
            m_OnLayoutChange?.Invoke(target, InputControlLayoutChange.Replaced);
        }

        internal void RegisterLayoutMatcher(string layoutName, InputDeviceMatcher matcher)
        {
            if (string.IsNullOrEmpty(layoutName)) throw new ArgumentNullException(nameof(layoutName));
            if (!matcher.empty)
                m_Matchers.Add((layoutName, matcher));
        }

        internal void RegisterLayoutBuilder(Func<InputControlLayout> buildMethod, string name, string baseLayout = null, InputDeviceMatcher? matches = null)
        {
            if (buildMethod == null) throw new ArgumentNullException(nameof(buildMethod));
            if (string.IsNullOrEmpty(name)) throw new ArgumentNullException(nameof(name));
            m_LayoutBuilders[name] = buildMethod;
            if (!string.IsNullOrEmpty(baseLayout))
                m_LayoutBaseNames[name] = baseLayout;
            if (matches.HasValue && !matches.Value.empty)
                m_Matchers.Add((name, matches.Value));
            m_OnLayoutChange?.Invoke(name, InputControlLayoutChange.Added);
        }

        internal void RemoveLayout(string name)
        {
            if (string.IsNullOrEmpty(name)) return;
            bool removed = m_Layouts.Remove(name) | m_LayoutJson.Remove(name) | m_LayoutBuilders.Remove(name);
            m_LayoutBaseNames.Remove(name);
            m_LayoutOverrides.Remove(name);
            for (int i = m_Matchers.Count - 1; i >= 0; i--)
            {
                if (string.Equals(m_Matchers[i].layout, name, StringComparison.OrdinalIgnoreCase))
                    m_Matchers.RemoveAt(i);
            }
            if (removed)
                m_OnLayoutChange?.Invoke(name, InputControlLayoutChange.Removed);
        }

        internal InputControlLayout LoadLayout(string name)
        {
            if (string.IsNullOrEmpty(name)) return null;
            return LoadLayoutInternal(name, 0);
        }

        private InputControlLayout LoadLayoutInternal(string name, int depth)
        {
            if (depth > 16 || string.IsNullOrEmpty(name)) return null;

            InputControlLayout layout = null;
            if (m_LayoutBuilders.TryGetValue(name, out var builder))
                layout = builder();
            else if (m_LayoutJson.TryGetValue(name, out var json))
                layout = InputControlLayout.FromJson(json);
            else if (m_Layouts.TryGetValue(name, out var type))
                layout = InputControlLayout.FromType(name, type);

            if (layout == null) return null;

            // Merge base layout(s) first so child overrides win
            if (layout.m_BaseLayouts != null && layout.m_BaseLayouts.Length > 0)
            {
                var baseLayout = LoadLayoutInternal(layout.m_BaseLayouts[0].ToString(), depth + 1);
                if (baseLayout != null)
                {
                    baseLayout.MergeLayout(layout);
                    baseLayout.m_Name = layout.m_Name;
                    baseLayout.m_BaseLayouts = layout.m_BaseLayouts;
                    layout = baseLayout;
                }
            }

            // Apply registered overrides
            if (m_LayoutOverrides.TryGetValue(name, out var overrides))
            {
                for (int i = 0; i < overrides.Count; i++)
                {
                    var ov = InputControlLayout.FromJson(overrides[i]);
                    if (ov != null) layout.MergeLayout(ov);
                }
            }
            return layout;
        }

        internal string GetNameOfBaseLayout(string layoutName)
        {
            if (string.IsNullOrEmpty(layoutName)) return null;
            if (m_LayoutBaseNames.TryGetValue(layoutName, out var b)) return b;
            if (m_Layouts.TryGetValue(layoutName, out var t) && t.BaseType != null &&
                t.BaseType != typeof(object) && t.BaseType != typeof(InputControl) && t.BaseType != typeof(InputDevice))
                return t.BaseType.Name;
            return null;
        }

        internal bool IsFirstLayoutBasedOnSecond(string firstLayoutName, string secondLayoutName)
        {
            if (string.IsNullOrEmpty(firstLayoutName) || string.IsNullOrEmpty(secondLayoutName)) return false;
            string cur = firstLayoutName;
            for (int guard = 0; guard < 16 && !string.IsNullOrEmpty(cur); guard++)
            {
                if (string.Equals(cur, secondLayoutName, StringComparison.OrdinalIgnoreCase))
                    return true;
                cur = GetNameOfBaseLayout(cur);
            }
            return false;
        }

        internal IEnumerable<string> ListLayoutsBasedOn(string baseLayout)
        {
            if (string.IsNullOrEmpty(baseLayout)) return Array.Empty<string>();
            var result = new List<string>();
            foreach (var name in ListLayouts())
            {
                if (IsFirstLayoutBasedOnSecond(name, baseLayout))
                    result.Add(name);
            }
            return result;
        }

        internal void RegisterProcessor(Type type, string name = null)
        {
            if (type == null) throw new ArgumentNullException(nameof(type));
            string key = string.IsNullOrEmpty(name) ? StripSuffix(type.Name, "Processor") : name;
            m_Processors[key] = type;
            m_Processors[type.Name] = type;
        }

        internal Type TryFindLayoutType(string name)
        {
            if (string.IsNullOrEmpty(name)) return null;
            return m_Layouts.TryGetValue(name, out var t) ? t : null;
        }

        internal Type TryFindProcessor(string name)
        {
            if (string.IsNullOrEmpty(name)) return null;
            if (m_Processors.TryGetValue(name, out var t)) return t;
            if (m_Processors.TryGetValue(StripSuffix(name, "Processor"), out t)) return t;
            return null;
        }

        internal void RegisterInteraction(Type type, string name = null)
        {
            if (type == null) throw new ArgumentNullException(nameof(type));
            string key = string.IsNullOrEmpty(name) ? StripSuffix(type.Name, "Interaction") : name;
            m_Interactions[key] = type;
            m_Interactions[type.Name] = type;
        }

        internal Type TryFindInteraction(string name)
        {
            if (string.IsNullOrEmpty(name)) return null;
            if (m_Interactions.TryGetValue(name, out var t)) return t;
            if (m_Interactions.TryGetValue(StripSuffix(name, "Interaction"), out t)) return t;
            return null;
        }

        internal void RegisterComposite(Type type, string name = null)
        {
            if (type == null) throw new ArgumentNullException(nameof(type));
            string key = string.IsNullOrEmpty(name) ? StripSuffix(type.Name, "Composite") : name;
            m_Composites[key] = type;
            m_Composites[type.Name] = type;
        }

        internal Type TryFindComposite(string name)
        {
            if (string.IsNullOrEmpty(name)) return null;
            if (m_Composites.TryGetValue(name, out var t)) return t;
            if (m_Composites.TryGetValue(StripSuffix(name, "Composite"), out t)) return t;
            return null;
        }

        internal IEnumerable<string> ListLayouts()
        {
            var set = new HashSet<string>(m_Layouts.Keys, StringComparer.OrdinalIgnoreCase);
            foreach (var k in m_LayoutJson.Keys) set.Add(k);
            foreach (var k in m_LayoutBuilders.Keys) set.Add(k);
            return set;
        }
        internal IEnumerable<string> ListProcessors() => m_Processors.Keys;
        internal IEnumerable<string> ListInteractions() => m_Interactions.Keys;

        internal void AddStateChangeMonitor(InputControl control, IInputStateChangeMonitor monitor, long monitorIndex, uint groupIndex)
        {
            if (control == null || monitor == null) return;
            m_StateMonitors.Add(new StateMonitorEntry { control = control, monitor = monitor, monitorIndex = monitorIndex });
        }

        internal void RemoveStateChangeMonitor(InputControl control, IInputStateChangeMonitor monitor, long monitorIndex)
        {
            for (int i = m_StateMonitors.Count - 1; i >= 0; i--)
            {
                var e = m_StateMonitors[i];
                if (ReferenceEquals(e.monitor, monitor) && (control == null || ReferenceEquals(e.control, control)) && (monitorIndex == -1L || e.monitorIndex == monitorIndex))
                    m_StateMonitors.RemoveAt(i);
            }
        }

        private static string StripSuffix(string s, string suffix)
        {
            if (s.EndsWith(suffix, StringComparison.OrdinalIgnoreCase) && s.Length > suffix.Length)
                return s.Substring(0, s.Length - suffix.Length);
            return s;
        }

        [Serializable]
        internal struct AvailableDevice
        {
            public InputDeviceDescription description;
            public int deviceId;
            public bool isNative;
            public bool isRemoved;
        }

        [Serializable]
        internal struct DeviceState
        {
            public string name;
            public string layout;
            public string variants;
            public string[] usages;
            public int deviceId;
            public int participantId;
            public InputDevice.DeviceFlags flags;
            public InputDeviceDescription description;
        }

        [Serializable]
        internal struct SerializedState
        {
            public int layoutRegistrationVersion;
            public float pollingFrequency;
            public InputEventHandledPolicy inputEventHandledPolicy;
            public DeviceState[] devices;
            public AvailableDevice[] availableDevices;
            public InputStateBuffers buffers;
            public InputUpdate.SerializedState updateState;
            public InputUpdateType updateMask;
            public InputSettings.ScrollDeltaBehavior scrollDeltaBehavior;
            public InputMetrics metrics;
            public InputSettings settings;
            public InputActionAsset actions;
            public bool haveSentStartupAnalytics;
        }
    }
}
