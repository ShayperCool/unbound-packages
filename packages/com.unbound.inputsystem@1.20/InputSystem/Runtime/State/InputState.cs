// Clean-room Unbound Input System implementation.
using System;
using Unity.Collections.LowLevel.Unsafe;
using UnityEngine.InputSystem.Utilities;
using UnityEngineInternal.Input;

namespace UnityEngine.InputSystem.LowLevel
{
    public static unsafe partial class InputState
    {
        internal static InputUpdateType s_CurrentUpdateType = InputUpdateType.Dynamic;
        internal static uint s_UpdateCount;
        internal static uint s_DynamicUpdateCount;
        internal static int s_LastDynamicFrameCount = -1;
        internal static double s_CurrentTime;

        internal static uint CurrentDynamicUpdateCount()
        {
            if (Application.isPlaying)
            {
                int fc = Time.frameCount;
                if (fc != s_LastDynamicFrameCount)
                {
                    s_LastDynamicFrameCount = fc;
                    s_DynamicUpdateCount++;
                }
            }
            if (s_DynamicUpdateCount == 0)
                s_DynamicUpdateCount = 1;
            return s_DynamicUpdateCount;
        }

        private static Action<InputDevice, InputEventPtr> s_OnChange;

        public static event Action<InputDevice, InputEventPtr> onChange
        {
            add => s_OnChange += value;
            remove => s_OnChange -= value;
        }

        public static InputUpdateType currentUpdateType => s_CurrentUpdateType;
        public static uint updateCount => s_UpdateCount;

        public static double currentTime
        {
            get
            {
                double t = NativeInputSystem.currentTime - NativeInputSystem.currentTimeOffsetToRealtimeSinceStartup;
                return t > s_CurrentTime ? t : (s_CurrentTime > 0 ? s_CurrentTime : t);
            }
        }

        internal static void NotifyChange(InputDevice device, InputEventPtr eventPtr)
        {
            s_OnChange?.Invoke(device, eventPtr);
        }

        public static void Change(InputDevice device, InputEventPtr eventPtr, InputUpdateType updateType = default)
        {
            if (device == null) throw new ArgumentNullException(nameof(device));
            InputSystem.s_Manager?.ProcessEventForDevice(device, eventPtr);
            s_OnChange?.Invoke(device, eventPtr);
        }

        public static void Change<TState>(InputControl control, TState state, InputUpdateType updateType = default, InputEventPtr eventPtr = default)
            where TState : struct
        {
            Change(control, ref state, updateType, eventPtr);
        }

        public static void Change<TState>(InputControl control, ref TState state, InputUpdateType updateType = default, InputEventPtr eventPtr = default)
            where TState : struct
        {
            if (control == null) throw new ArgumentNullException(nameof(control));
            var device = control.device;
            if (device == null || device.m_CurrentStatePtr == null || device.m_StateSizeInBytes <= 0)
                return;

            // Route TouchState changes on Touchscreen through ApplyTouchStateEvent
            if (control is Touchscreen ts && typeof(TState) == typeof(TouchState))
            {
                var touchPtr = (TouchState*)UnsafeUtility.AddressOf(ref state);
                bool hasTsFloatBtns = device.m_FloatButtonControls != null && device.m_FloatButtonControls.Length > 0;
                byte* tsPrevSnap = null;
                bool tsHeap = false;
                if (hasTsFloatBtns)
                {
                    if (device.m_StateSizeInBytes <= 1024)
                    {
                        byte* stackBuf = stackalloc byte[device.m_StateSizeInBytes];
                        tsPrevSnap = stackBuf;
                    }
                    else
                    {
                        tsPrevSnap = (byte*)System.Runtime.InteropServices.Marshal.AllocHGlobal(device.m_StateSizeInBytes);
                        tsHeap = true;
                    }
                    UnsafeUtility.MemCpy(tsPrevSnap, device.m_CurrentStatePtr, device.m_StateSizeInBytes);
                }
                try
                {
                    ts.ApplyTouchStateEvent(touchPtr, currentTime);
                    if (tsPrevSnap != null)
                        device.RecordFloatButtonTransitions(tsPrevSnap);
                }
                finally
                {
                    if (tsHeap && tsPrevSnap != null)
                        System.Runtime.InteropServices.Marshal.FreeHGlobal((IntPtr)tsPrevSnap);
                }
                device.m_CurrentUpdateStepCount = s_UpdateCount;
                device.MakeCurrent();
                InputSystem.s_Manager?.NotifyDeviceStateChanged(device, currentTime);
                return;
            }

            uint sizeInBits = control.m_StateBlock.sizeInBits;
            if (sizeInBits == 0)
                return;

            uint relByteOffset = (control.m_StateBlock.byteOffset - device.m_StateBlock.byteOffset)
                + (control.m_StateBlock.bitOffset >> 3);
            uint localBitOffset = control.m_StateBlock.bitOffset & 7u;
            uint byteSpan = (localBitOffset + sizeInBits + 7u) >> 3;
            bool hasFloatButtons = device.m_FloatButtonControls != null && device.m_FloatButtonControls.Length > 0;
            bool hasStateMonitors = InputSystem.s_Manager != null && InputSystem.s_Manager.HasStateMonitorsForDevice(device);

            byte* prevSnap = null;
            bool prevHeap = false;
            if (hasFloatButtons || hasStateMonitors)
            {
                if (device.m_StateSizeInBytes <= 1024)
                {
                    byte* stackBuf = stackalloc byte[device.m_StateSizeInBytes];
                    prevSnap = stackBuf;
                }
                else
                {
                    prevSnap = (byte*)System.Runtime.InteropServices.Marshal.AllocHGlobal(device.m_StateSizeInBytes);
                    prevHeap = true;
                }
                UnsafeUtility.MemCpy(prevSnap, device.m_CurrentStatePtr, device.m_StateSizeInBytes);
            }

            try
            {
                if (control is InputControl<TState> typedCtrl)
                {
                    if (relByteOffset + byteSpan > (uint)device.m_StateSizeInBytes)
                        return;
                    byte* oldSlice = stackalloc byte[(int)byteSpan];
                    UnsafeUtility.MemCpy(oldSlice, (byte*)device.m_CurrentStatePtr + relByteOffset, byteSpan);

                    typedCtrl.WriteValueIntoState(state, device.m_CurrentStatePtr);

                    byte* cur = (byte*)device.m_CurrentStatePtr + relByteOffset;
                    byte* pr = device.m_PressedThisFrameMask != null ? (byte*)device.m_PressedThisFrameMask + relByteOffset : null;
                    byte* rl = device.m_ReleasedThisFrameMask != null ? (byte*)device.m_ReleasedThisFrameMask + relByteOffset : null;
                    if (pr != null && rl != null)
                    {
                        for (uint i = 0; i < byteSpan; i++)
                        {
                            byte oldB = oldSlice[i];
                            byte newB = cur[i];
                            pr[i] |= (byte)((~oldB) & newB);
                            rl[i] |= (byte)(oldB & (~newB));
                        }
                    }
                }
                else
                {
                    bool isSubByteBitfield = localBitOffset != 0u || (sizeInBits & 7u) != 0u
                        || control.m_StateBlock.format == InputStateBlock.FormatBit
                        || control.m_StateBlock.format == InputStateBlock.FormatSBit;
                    if (isSubByteBitfield)
                    {
                        if (relByteOffset + byteSpan > (uint)device.m_StateSizeInBytes)
                            return;
                        uint uval;
                        if (typeof(TState) == typeof(bool)) uval = UnsafeUtility.As<TState, bool>(ref state) ? 1u : 0u;
                        else if (typeof(TState) == typeof(byte)) uval = UnsafeUtility.As<TState, byte>(ref state);
                        else if (typeof(TState) == typeof(sbyte)) uval = (uint)UnsafeUtility.As<TState, sbyte>(ref state);
                        else if (typeof(TState) == typeof(short)) uval = (uint)UnsafeUtility.As<TState, short>(ref state);
                        else if (typeof(TState) == typeof(ushort)) uval = UnsafeUtility.As<TState, ushort>(ref state);
                        else if (typeof(TState) == typeof(int)) uval = (uint)UnsafeUtility.As<TState, int>(ref state);
                        else if (typeof(TState) == typeof(uint)) uval = UnsafeUtility.As<TState, uint>(ref state);
                        else throw new ArgumentException($"State type '{typeof(TState).Name}' is not compatible with bitfield control '{control}'.", nameof(state));

                        byte* oldSlice = stackalloc byte[(int)byteSpan];
                        UnsafeUtility.MemCpy(oldSlice, (byte*)device.m_CurrentStatePtr + relByteOffset, byteSpan);
                        InputStateBlock.WriteUIntBits((byte*)device.m_CurrentStatePtr + relByteOffset, localBitOffset, sizeInBits, uval);

                        byte* cur = (byte*)device.m_CurrentStatePtr + relByteOffset;
                        byte* pr = device.m_PressedThisFrameMask != null ? (byte*)device.m_PressedThisFrameMask + relByteOffset : null;
                        byte* rl = device.m_ReleasedThisFrameMask != null ? (byte*)device.m_ReleasedThisFrameMask + relByteOffset : null;
                        if (pr != null && rl != null)
                        {
                            for (uint i = 0; i < byteSpan; i++)
                            {
                                byte oldB = oldSlice[i];
                                byte newB = cur[i];
                                pr[i] |= (byte)((~oldB) & newB);
                                rl[i] |= (byte)(oldB & (~newB));
                            }
                        }
                    }
                    else
                    {
                        int sz = UnsafeUtility.SizeOf<TState>();
                        if (!(control is InputDevice) && sz > (int)byteSpan)
                            throw new ArgumentException($"State type '{typeof(TState).Name}' ({sz} bytes) exceeds control '{control}' state size ({byteSpan} bytes).", nameof(state));
                        if (relByteOffset + (uint)sz > (uint)device.m_StateSizeInBytes)
                            return;
                        void* srcPtr = UnsafeUtility.AddressOf(ref state);
                        device.RecordBitTransitions(srcPtr, (int)relByteOffset, sz);
                        UnsafeUtility.MemCpy((byte*)device.m_CurrentStatePtr + relByteOffset, srcPtr, sz);
                    }
                }

                if (hasFloatButtons && prevSnap != null)
                    device.RecordFloatButtonTransitions(prevSnap);

                device.m_CurrentUpdateStepCount = s_UpdateCount;
                device.MakeCurrent();
                InputSystem.s_Manager?.NotifyDeviceStateChanged(device, currentTime, prevSnap);
            }
            finally
            {
                if (prevHeap && prevSnap != null)
                    System.Runtime.InteropServices.Marshal.FreeHGlobal((IntPtr)prevSnap);
            }
        }

        public static bool IsIntegerFormat(this FourCC format)
        {
            return format == InputStateBlock.FormatBit
                || format == InputStateBlock.FormatSBit
                || format == InputStateBlock.FormatByte
                || format == InputStateBlock.FormatSByte
                || format == InputStateBlock.FormatShort
                || format == InputStateBlock.FormatUShort
                || format == InputStateBlock.FormatInt
                || format == InputStateBlock.FormatUInt
                || format == InputStateBlock.FormatLong
                || format == InputStateBlock.FormatULong;
        }

        public static void AddChangeMonitor(InputControl control, IInputStateChangeMonitor monitor, long monitorIndex = -1L, uint groupIndex = 0u)
        {
            InputSystem.s_Manager?.AddStateChangeMonitor(control, monitor, monitorIndex, groupIndex);
        }

        public static IInputStateChangeMonitor AddChangeMonitor(InputControl control, Action<InputControl, double, InputEventPtr, long> valueChangeCallback, int monitorIndex = -1, Action<InputControl, double, long, int> timerExpiredCallback = null)
        {
            var mon = new DelegateStateChangeMonitor(valueChangeCallback, timerExpiredCallback);
            AddChangeMonitor(control, mon, monitorIndex);
            return mon;
        }

        public static void RemoveChangeMonitor(InputControl control, IInputStateChangeMonitor monitor, long monitorIndex = -1L)
        {
            InputSystem.s_Manager?.RemoveStateChangeMonitor(control, monitor, monitorIndex);
        }

        public static void AddChangeMonitorTimeout(InputControl control, IInputStateChangeMonitor monitor, double time, long monitorIndex = -1L, int timerIndex = -1)
        {
        }

        public static void RemoveChangeMonitorTimeout(IInputStateChangeMonitor monitor, long monitorIndex = -1L, int timerIndex = -1)
        {
        }

        private sealed class DelegateStateChangeMonitor : IInputStateChangeMonitor
        {
            private readonly Action<InputControl, double, InputEventPtr, long> m_OnChange;
            private readonly Action<InputControl, double, long, int> m_OnTimeout;

            public DelegateStateChangeMonitor(Action<InputControl, double, InputEventPtr, long> onChange, Action<InputControl, double, long, int> onTimeout)
            {
                m_OnChange = onChange;
                m_OnTimeout = onTimeout;
            }

            public void NotifyControlStateChanged(InputControl control, double time, InputEventPtr eventPtr, long monitorIndex)
                => m_OnChange?.Invoke(control, time, eventPtr, monitorIndex);

            public void NotifyTimerExpired(InputControl control, double time, long monitorIndex, int timerIndex)
                => m_OnTimeout?.Invoke(control, time, monitorIndex, timerIndex);
        }
    }
}
