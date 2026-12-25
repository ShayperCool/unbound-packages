// Clean-room Unbound Input System public static facade.
using System;
using System.Collections.Generic;
using Unity.Collections.LowLevel.Unsafe;
using UnityEngine.InputSystem.Haptics;
using UnityEngine.InputSystem.Layouts;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.InputSystem.Utilities;
using UnityEngineInternal.Input;

namespace UnityEngine.InputSystem
{
    public static unsafe partial class InputSystem
    {
        internal static InputManager s_Manager;
        private static bool s_AccessedBeforeRuntimeInit;

        static InputSystem()
        {
            EnsureInitialized(fromCctor: true);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void RuntimeInitialize()
        {
            var mgr = EnsureInitialized(fromRuntimeInit: true);
            if (s_AccessedBeforeRuntimeInit && !mgr.HasNativeDevices())
                mgr.DiscoverInitialNativeDevices();
            s_AccessedBeforeRuntimeInit = false;
        }

        internal static InputManager EnsureInitialized(bool fromCctor = false, bool fromRuntimeInit = false)
        {
            if (s_Manager == null)
            {
                s_Manager = new InputManager();
                s_Manager.Initialize();
            }
            else if (!fromCctor && !fromRuntimeInit)
            {
                s_AccessedBeforeRuntimeInit = true;
            }
            return s_Manager;
        }

        public static Version version => new Version(1, 20, 2);

        public static InputSettings settings
        {
            get => EnsureInitialized().m_Settings;
            set
            {
                if (value == null) throw new ArgumentNullException(nameof(value));
                EnsureInitialized().m_Settings = value;
                EnsureInitialized().m_OnSettingsChange?.Invoke();
            }
        }

        public static InputActionAsset actions
        {
            get => EnsureInitialized().m_Actions;
            set
            {
                EnsureInitialized().m_Actions = value;
                EnsureInitialized().m_OnActionsChange?.Invoke();
            }
        }

        public static ReadOnlyArray<InputDevice> devices => EnsureInitialized().devices;
        public static ReadOnlyArray<InputDevice> disconnectedDevices => EnsureInitialized().disconnectedDevices;
        public static InputMetrics metrics => EnsureInitialized().GetMetrics();
        public static InputRemoting remoting => null;

        public static float pollingFrequency
        {
            get => EnsureInitialized().m_PollingFrequency;
            set
            {
                EnsureInitialized().m_PollingFrequency = value;
                NativeInputSystem.SetPollingFrequency(value);
            }
        }

        public static bool runInBackground
        {
            get => Application.runInBackground;
            set => Application.runInBackground = value;
        }

        public static InputEventListener onEvent
        {
            get => default;
            set { }
        }

        public static IObservable<InputControl> onAnyButtonPress => EnsureInitialized().onAnyButtonPress;

        public static event Action onBeforeUpdate
        {
            add => EnsureInitialized().m_OnBeforeUpdate += value;
            remove => EnsureInitialized().m_OnBeforeUpdate -= value;
        }

        public static event Action onAfterUpdate
        {
            add => EnsureInitialized().m_OnAfterUpdate += value;
            remove => EnsureInitialized().m_OnAfterUpdate -= value;
        }

        public static event Action<InputDevice, InputDeviceChange> onDeviceChange
        {
            add => EnsureInitialized().m_OnDeviceChange += value;
            remove => EnsureInitialized().m_OnDeviceChange -= value;
        }

        public static event Action<object, InputActionChange> onActionChange
        {
            add => EnsureInitialized().m_OnActionChange += value;
            remove => EnsureInitialized().m_OnActionChange -= value;
        }

        public static event Action onActionsChange
        {
            add => EnsureInitialized().m_OnActionsChange += value;
            remove => EnsureInitialized().m_OnActionsChange -= value;
        }

        public static event Action onSettingsChange
        {
            add => EnsureInitialized().m_OnSettingsChange += value;
            remove => EnsureInitialized().m_OnSettingsChange -= value;
        }

        public static event Action<string, InputControlLayoutChange> onLayoutChange
        {
            add => EnsureInitialized().m_OnLayoutChange += value;
            remove => EnsureInitialized().m_OnLayoutChange -= value;
        }

        public static event InputDeviceFindControlLayoutDelegate onFindLayoutForDevice
        {
            add => EnsureInitialized().m_OnFindLayoutForDevice += value;
            remove => EnsureInitialized().m_OnFindLayoutForDevice -= value;
        }

        public static event InputDeviceCommandDelegate onDeviceCommand
        {
            add => EnsureInitialized().m_OnDeviceCommand += value;
            remove => EnsureInitialized().m_OnDeviceCommand -= value;
        }

        public static event Func<string, Action> customBindingPathValidators { add { } remove { } }

        public static bool HasNativeObject(UnityEngine.Object obj) => obj != null;

        // --- Devices ---
        public static InputDevice AddDevice(string layout, string name = null, string variants = null)
            => EnsureInitialized().AddDevice(layout, name, variants);

        public static TDevice AddDevice<TDevice>(string name = null) where TDevice : InputDevice
            => EnsureInitialized().AddDevice<TDevice>(name);

        public static InputDevice AddDevice(InputDeviceDescription description)
        {
            var mgr = EnsureInitialized();
            string layout = mgr.FindLayoutForDescription(ref description) ?? description.deviceClass ?? "InputDevice";
            var dev = mgr.CreateDeviceInstance(layout, description);
            dev.m_DeviceId = NativeInputSystem.AllocateDeviceId();
            mgr.AddDeviceInternal(dev);
            return dev;
        }

        public static void AddDevice(InputDevice device) => EnsureInitialized().AddDeviceInternal(device);
        public static void RemoveDevice(InputDevice device) => EnsureInitialized().RemoveDevice(device);
        public static void FlushDisconnectedDevices() { }

        public static InputDevice GetDevice(string nameOrLayout)
        {
            var devs = devices;
            for (int i = 0; i < devs.Count; i++)
            {
                if (string.Equals(devs[i].name, nameOrLayout, StringComparison.OrdinalIgnoreCase)
                    || string.Equals(devs[i].layout, nameOrLayout, StringComparison.OrdinalIgnoreCase))
                    return devs[i];
            }
            return null;
        }

        public static InputDevice GetDevice(Type type)
        {
            if (type == null) throw new ArgumentNullException(nameof(type));
            var devs = devices;
            for (int i = devs.Count - 1; i >= 0; i--)
            {
                if (type.IsInstanceOfType(devs[i]))
                    return devs[i];
            }
            return null;
        }

        public static TDevice GetDevice<TDevice>() where TDevice : InputDevice
        {
            var devs = devices;
            for (int i = devs.Count - 1; i >= 0; i--)
            {
                if (devs[i] is TDevice td)
                    return td;
            }
            return null;
        }

        public static TDevice GetDevice<TDevice>(string usage) where TDevice : InputDevice
            => GetDevice<TDevice>(new InternedString(usage));

        public static TDevice GetDevice<TDevice>(InternedString usage) where TDevice : InputDevice
        {
            var devs = devices;
            for (int i = devs.Count - 1; i >= 0; i--)
            {
                if (devs[i] is TDevice td && td.HasUsage(usage.ToString()))
                    return td;
            }
            return null;
        }

        public static InputDevice GetDeviceById(int deviceId) => EnsureInitialized().TryGetDeviceById(deviceId);

        public static List<InputDeviceDescription> GetUnsupportedDevices() => new List<InputDeviceDescription>();
        public static int GetUnsupportedDevices(List<InputDeviceDescription> descriptions) => 0;

        public static void EnableDevice(InputDevice device)
        {
            if (device == null) throw new ArgumentNullException(nameof(device));
            device.m_DeviceFlags &= ~InputDevice.DeviceFlags.DisabledInFrontend;
            EnsureInitialized().m_OnDeviceChange?.Invoke(device, InputDeviceChange.Enabled);
        }

        public static void DisableDevice(InputDevice device, bool keepSendingEvents = false)
        {
            if (device == null) throw new ArgumentNullException(nameof(device));
            device.m_DeviceFlags |= InputDevice.DeviceFlags.DisabledInFrontend;
            EnsureInitialized().m_OnDeviceChange?.Invoke(device, InputDeviceChange.Disabled);
        }

        public static bool TrySyncDevice(InputDevice device) => device != null && device.added;

        public static void ResetDevice(InputDevice device, bool alsoResetDontResetControls = false)
        {
            if (device == null || device.m_CurrentStatePtr == null || device.m_DefaultStatePtr == null || device.m_StateSizeInBytes <= 0)
                return;

            if (!alsoResetDontResetControls && device is ICustomDeviceReset customReset)
            {
                customReset.Reset();
            }
            else if (alsoResetDontResetControls)
            {
                UnsafeUtility.MemCpy(device.m_CurrentStatePtr, device.m_DefaultStatePtr, device.m_StateSizeInBytes);
            }
            else
            {
                // Soft reset: reset all leaf/non-dontReset controls while preserving controls marked dontReset (e.g. Mouse.position, sticks)
                var all = device.m_AllControls;
                if (all != null && all.Length > 0)
                {
                    for (int i = 0; i < all.Length; i++)
                    {
                        var ctrl = all[i];
                        if (ctrl == null || ctrl.m_DontReset || ctrl.m_StateBlock.sizeInBits == 0)
                            continue;
                        if (HasDontResetAncestor(ctrl))
                            continue;
                        if (ctrl.m_Children.Length > 0)
                            continue;
                        ctrl.m_StateBlock.CopyToFrom(device.m_CurrentStatePtr, device.m_DefaultStatePtr);
                    }
                }
            }

            if (device.m_PressedThisFrameMask != null)
                UnsafeUtility.MemClear(device.m_PressedThisFrameMask, device.m_StateSizeInBytes);
            if (device.m_ReleasedThisFrameMask != null)
                UnsafeUtility.MemClear(device.m_ReleasedThisFrameMask, device.m_StateSizeInBytes);
            var floatBtns = device.m_FloatButtonControls;
            if (floatBtns != null)
            {
                for (int i = 0; i < floatBtns.Length; i++)
                {
                    if (floatBtns[i] == null) continue;
                    if (!alsoResetDontResetControls && (floatBtns[i].m_DontReset || HasDontResetAncestor(floatBtns[i])))
                        continue;
                    floatBtns[i].m_LastPressedUpdateCount = 0;
                    floatBtns[i].m_LastReleasedUpdateCount = 0;
                }
            }

            device.m_CurrentUpdateStepCount = InputState.s_UpdateCount;
            EnsureInitialized().NotifyDeviceStateChanged(device, InputState.currentTime);
        }

        private static bool HasDontResetAncestor(InputControl control)
        {
            var p = control.m_Parent;
            while (p != null && !(p is InputDevice))
            {
                if (p.m_DontReset) return true;
                p = p.m_Parent;
            }
            return false;
        }

        public static bool TryResetDevice(InputDevice device)
        {
            if (device == null || !device.added) return false;
            ResetDevice(device);
            return true;
        }

        public static void AddDeviceUsage(InputDevice device, string usage) => AddDeviceUsage(device, new InternedString(usage));
        public static void AddDeviceUsage(InputDevice device, InternedString usage)
        {
            if (device == null || usage.IsEmpty()) return;
            if (device.HasUsage(usage.ToString())) return;
            var arr = new InternedString[device.m_Usages.Length + 1];
            Array.Copy(device.m_Usages, arr, device.m_Usages.Length);
            arr[arr.Length - 1] = usage;
            device.m_Usages = arr;
            var mgr = EnsureInitialized();
            mgr.RebindAllEnabledActions();
            mgr.m_OnDeviceChange?.Invoke(device, InputDeviceChange.UsageChanged);
        }

        public static void RemoveDeviceUsage(InputDevice device, string usage) => RemoveDeviceUsage(device, new InternedString(usage));
        public static void RemoveDeviceUsage(InputDevice device, InternedString usage)
        {
            if (device == null || usage.IsEmpty()) return;
            var list = new List<InternedString>(device.m_Usages);
            if (list.Remove(usage))
            {
                device.m_Usages = list.ToArray();
                var mgr = EnsureInitialized();
                mgr.RebindAllEnabledActions();
                mgr.m_OnDeviceChange?.Invoke(device, InputDeviceChange.UsageChanged);
            }
        }

        public static void SetDeviceUsage(InputDevice device, string usage) => SetDeviceUsage(device, new InternedString(usage));
        public static void SetDeviceUsage(InputDevice device, InternedString usage)
        {
            if (device == null) return;
            device.m_Usages = usage.IsEmpty() ? Array.Empty<InternedString>() : new[] { usage };
            var mgr = EnsureInitialized();
            mgr.RebindAllEnabledActions();
            mgr.m_OnDeviceChange?.Invoke(device, InputDeviceChange.UsageChanged);
        }

        // --- Controls ---
        public static InputControl FindControl(string path)
        {
            if (string.IsNullOrEmpty(path)) return null;
            var devs = devices;
            for (int i = 0; i < devs.Count; i++)
            {
                var found = InputControlPath.TryFindControl(devs[i], path);
                if (found != null) return found;
            }
            return null;
        }

        public static InputControlList<InputControl> FindControls(string path) => FindControls<InputControl>(path);

        public static InputControlList<TControl> FindControls<TControl>(string path) where TControl : InputControl
        {
            var list = new InputControlList<TControl>(Unity.Collections.Allocator.Temp);
            FindControls(path, ref list);
            return list;
        }

        public static int FindControls<TControl>(string path, ref InputControlList<TControl> controls) where TControl : InputControl
        {
            if (string.IsNullOrEmpty(path)) return 0;
            var devs = devices;
            int total = 0;
            for (int i = 0; i < devs.Count; i++)
                total += InputControlPath.TryFindControls(devs[i], path, 0, ref controls);
            return total;
        }

        // --- Events (ZERO-ALLOC STACKALLOC HOT PATHS!) ---
        public static void QueueEvent(InputEventPtr eventPtr)
        {
            if (!eventPtr.valid)
                throw new ArgumentException("InputEventPtr is null.", nameof(eventPtr));
            NativeInputSystem.QueueInputEvent((IntPtr)eventPtr.data);
        }

        public static void QueueEvent<TEvent>(ref TEvent inputEvent) where TEvent : struct, IInputEventTypeInfo
        {
            NativeInputSystem.QueueInputEvent(ref inputEvent);
        }

        public static void QueueStateEvent<TState>(InputDevice device, TState state, double time = -1.0d)
            where TState : struct, IInputStateTypeInfo
        {
            if (device == null) throw new ArgumentNullException(nameof(device));
            int stateSize = UnsafeUtility.SizeOf<TState>();
            int eventSize = 24 + stateSize;
            byte* buf = stackalloc byte[eventSize];
            var se = (StateEvent*)buf;
            se->baseEvent = new InputEvent(new FourCC(StateEvent.Type), eventSize, device.deviceId, time);
            se->stateFormat = state.format;
            if (stateSize > 0)
                UnsafeUtility.MemCpy(buf + 24, UnsafeUtility.AddressOf(ref state), stateSize);
            NativeInputSystem.QueueInputEvent((IntPtr)buf);
        }

        public static void QueueDeltaStateEvent<TDelta>(InputControl control, TDelta delta, double time = -1.0d)
            where TDelta : struct
        {
            if (control == null) throw new ArgumentNullException(nameof(control));
            var device = control.device;
            if (device == null || !device.added)
                throw new InvalidOperationException($"Control '{control}' is not part of an added device.");

            uint sizeInBits = control.m_StateBlock.sizeInBits;
            if (sizeInBits == 0)
                return;

            uint relByteOffset = (control.m_StateBlock.byteOffset - device.m_StateBlock.byteOffset)
                + (control.m_StateBlock.bitOffset >> 3);
            uint localBitOffset = control.m_StateBlock.bitOffset & 7u;
            bool isSubByteBitfield = localBitOffset != 0u || (sizeInBits & 7u) != 0u
                || control.m_StateBlock.format == InputStateBlock.FormatBit
                || control.m_StateBlock.format == InputStateBlock.FormatSBit;
            int byteSpan = (int)((localBitOffset + sizeInBits + 7u) >> 3);
            int valueSize = UnsafeUtility.SizeOf<TDelta>();

            if (isSubByteBitfield)
            {
                // Encode masked bit-level delta so multiple sibling sub-byte controls queued
                // before Update() merge cleanly without clobbering each other, and allocate
                // enough bytes for localBitOffset + sizeInBits without overflowing stackalloc.
                int payloadSize = byteSpan * 2;
                int eventSize = 28 + payloadSize;
                byte* buf = stackalloc byte[eventSize];
                UnsafeUtility.MemClear(buf, eventSize);
                var de = (DeltaStateEvent*)buf;
                de->baseEvent = new InputEvent(new FourCC(DeltaStateEvent.Type), eventSize, device.deviceId, time);
                de->stateFormat = InputStateBlock.FormatBitDelta;
                de->stateOffset = relByteOffset;

                byte* valDst = buf + 28;
                byte* maskDst = valDst + byteSpan;

                if (control is InputControl<TDelta> typedCtrl)
                {
                    byte* fakeBase = valDst - control.m_StateBlock.byteOffset - (control.m_StateBlock.bitOffset >> 3);
                    typedCtrl.WriteValueIntoState(delta, fakeBase);
                }
                else if (typeof(TDelta) == typeof(bool))
                {
                    uint bitVal = UnsafeUtility.As<TDelta, bool>(ref delta) ? 1u : 0u;
                    InputStateBlock.WriteUIntBits(valDst, localBitOffset, sizeInBits, bitVal);
                }
                else if (typeof(TDelta) == typeof(byte))
                {
                    InputStateBlock.WriteUIntBits(valDst, localBitOffset, sizeInBits, UnsafeUtility.As<TDelta, byte>(ref delta));
                }
                else if (typeof(TDelta) == typeof(sbyte))
                {
                    InputStateBlock.WriteUIntBits(valDst, localBitOffset, sizeInBits, (uint)UnsafeUtility.As<TDelta, sbyte>(ref delta));
                }
                else if (typeof(TDelta) == typeof(short))
                {
                    InputStateBlock.WriteUIntBits(valDst, localBitOffset, sizeInBits, (uint)UnsafeUtility.As<TDelta, short>(ref delta));
                }
                else if (typeof(TDelta) == typeof(ushort))
                {
                    InputStateBlock.WriteUIntBits(valDst, localBitOffset, sizeInBits, UnsafeUtility.As<TDelta, ushort>(ref delta));
                }
                else if (typeof(TDelta) == typeof(int))
                {
                    InputStateBlock.WriteUIntBits(valDst, localBitOffset, sizeInBits, (uint)UnsafeUtility.As<TDelta, int>(ref delta));
                }
                else if (typeof(TDelta) == typeof(uint))
                {
                    InputStateBlock.WriteUIntBits(valDst, localBitOffset, sizeInBits, UnsafeUtility.As<TDelta, uint>(ref delta));
                }
                else
                {
                    throw new ArgumentException($"Delta value type '{typeof(TDelta).Name}' is not compatible with bitfield control '{control}'.", nameof(delta));
                }

                uint allBitsMask = sizeInBits >= 32u ? 0xFFFFFFFFu : ((1u << (int)sizeInBits) - 1u);
                InputStateBlock.WriteUIntBits(maskDst, localBitOffset, sizeInBits, allBitsMask);
                NativeInputSystem.QueueInputEvent((IntPtr)buf);
                return;
            }

            bool useTypedWrite = control is InputControl<TDelta>;
            if (!useTypedWrite && valueSize > byteSpan)
                throw new ArgumentException($"Delta value type '{typeof(TDelta).Name}' ({valueSize} bytes) exceeds control '{control}' state size ({byteSpan} bytes).", nameof(delta));

            int alignedPayloadSize = byteSpan;
            int alignedEventSize = 28 + alignedPayloadSize;
            byte* abuf = stackalloc byte[alignedEventSize];
            UnsafeUtility.MemClear(abuf, alignedEventSize);
            var ade = (DeltaStateEvent*)abuf;
            ade->baseEvent = new InputEvent(new FourCC(DeltaStateEvent.Type), alignedEventSize, device.deviceId, time);
            ade->stateFormat = device.m_StateBlock.format;
            ade->stateOffset = relByteOffset;

            if (control is InputControl<TDelta> typedAlignedCtrl)
            {
                byte* fakeBase = (abuf + 28) - control.m_StateBlock.byteOffset - (control.m_StateBlock.bitOffset >> 3);
                typedAlignedCtrl.WriteValueIntoState(delta, fakeBase);
            }
            else if (valueSize > 0)
            {
                UnsafeUtility.MemCpy(abuf + 28, UnsafeUtility.AddressOf(ref delta), valueSize);
            }

            NativeInputSystem.QueueInputEvent((IntPtr)abuf);
        }

        public static void QueueConfigChangeEvent(InputDevice device, double time = -1.0d)
        {
            if (device == null) throw new ArgumentNullException(nameof(device));
            var ev = DeviceConfigurationEvent.Create(device.deviceId, time);
            QueueEvent(ref ev);
        }

        public static void QueueTextEvent(InputDevice device, char character, double time = -1.0d)
        {
            if (device == null) throw new ArgumentNullException(nameof(device));
            var ev = TextEvent.Create(device.deviceId, character, time);
            QueueEvent(ref ev);
        }

        public static void Update() => EnsureInitialized().Update();

        // --- Layouts / Processors / Interactions / Composites ---
        public static void RegisterLayout(Type type, string name = null, InputDeviceMatcher? matches = null)
            => EnsureInitialized().RegisterLayout(type, name, matches);
        public static void RegisterLayout<T>(string name = null, InputDeviceMatcher? matches = null) where T : InputControl
            => EnsureInitialized().RegisterLayout(typeof(T), name, matches);
        public static void RegisterLayout(string json, string name = null, InputDeviceMatcher? matches = null)
            => EnsureInitialized().RegisterLayout(json, name, matches);
        public static void RegisterLayoutOverride(string json, string name = null)
            => EnsureInitialized().RegisterLayoutOverride(json, name);
        public static void RegisterLayoutMatcher(string layoutName, InputDeviceMatcher matcher)
            => EnsureInitialized().RegisterLayoutMatcher(layoutName, matcher);
        public static void RegisterLayoutMatcher<TDevice>(InputDeviceMatcher matcher) where TDevice : InputDevice
            => EnsureInitialized().RegisterLayoutMatcher(typeof(TDevice).Name, matcher);
        public static void RegisterLayoutBuilder(Func<InputControlLayout> buildMethod, string name, string baseLayout = null, InputDeviceMatcher? matches = null)
            => EnsureInitialized().RegisterLayoutBuilder(buildMethod, name, baseLayout, matches);
        public static void RegisterPrecompiledLayout<TDevice>(string metadata) where TDevice : InputDevice, new()
            => EnsureInitialized().RegisterLayout(typeof(TDevice), typeof(TDevice).Name, null);
        public static void RemoveLayout(string name)
            => EnsureInitialized().RemoveLayout(name);
        public static string TryFindMatchingLayout(InputDeviceDescription deviceDescription)
            => EnsureInitialized().FindLayoutForDescription(deviceDescription);
        public static IEnumerable<string> ListLayouts() => EnsureInitialized().ListLayouts();
        public static IEnumerable<string> ListLayoutsBasedOn(string baseLayout)
            => EnsureInitialized().ListLayoutsBasedOn(baseLayout);
        public static InputControlLayout LoadLayout(string name)
            => EnsureInitialized().LoadLayout(name);
        public static InputControlLayout LoadLayout<TControl>() where TControl : InputControl
        {
            string name = typeof(TControl).Name;
            string shortName = name.EndsWith("Control", StringComparison.Ordinal) && name.Length > 7
                ? name.Substring(0, name.Length - 7)
                : name;
            return EnsureInitialized().LoadLayout(shortName)
                ?? EnsureInitialized().LoadLayout(name)
                ?? InputControlLayout.FromType(shortName, typeof(TControl));
        }
        public static string GetNameOfBaseLayout(string layoutName)
            => EnsureInitialized().GetNameOfBaseLayout(layoutName);
        public static bool IsFirstLayoutBasedOnSecond(string firstLayoutName, string secondLayoutName)
            => EnsureInitialized().IsFirstLayoutBasedOnSecond(firstLayoutName, secondLayoutName);

        public static void RegisterProcessor(Type type, string name = null) => EnsureInitialized().RegisterProcessor(type, name);
        public static void RegisterProcessor<T>(string name = null) => EnsureInitialized().RegisterProcessor(typeof(T), name);
        public static Type TryGetProcessor(string name) => EnsureInitialized().TryFindProcessor(name);
        public static IEnumerable<string> ListProcessors() => EnsureInitialized().ListProcessors();

        public static void RegisterInteraction(Type type, string name = null) => EnsureInitialized().RegisterInteraction(type, name);
        public static void RegisterInteraction<T>(string name = null) => EnsureInitialized().RegisterInteraction(typeof(T), name);
        public static Type TryGetInteraction(string name) => EnsureInitialized().TryFindInteraction(name);
        public static IEnumerable<string> ListInteractions() => EnsureInitialized().ListInteractions();

        public static void RegisterBindingComposite(Type type, string name) => EnsureInitialized().RegisterComposite(type, name);
        public static void RegisterBindingComposite<T>(string name = null) => EnsureInitialized().RegisterComposite(typeof(T), name);
        public static Type TryGetBindingComposite(string name) => EnsureInitialized().TryFindComposite(name);

        public static void DisableAllEnabledActions() => EnsureInitialized().DisableAllEnabledActions();
        public static List<InputAction> ListEnabledActions() => EnsureInitialized().ListEnabledActions();
        public static int ListEnabledActions(List<InputAction> actions) => EnsureInitialized().ListEnabledActions(actions);

        public static void PauseHaptics()
        {
            var devs = devices;
            for (int i = 0; i < devs.Count; i++)
                if (devs[i] is IHaptics h) h.PauseHaptics();
        }

        public static void ResumeHaptics()
        {
            var devs = devices;
            for (int i = 0; i < devs.Count; i++)
                if (devs[i] is IHaptics h) h.ResumeHaptics();
        }

        public static void ResetHaptics()
        {
            var devs = devices;
            for (int i = 0; i < devs.Count; i++)
                if (devs[i] is IHaptics h) h.ResetHaptics();
        }
    }
}
