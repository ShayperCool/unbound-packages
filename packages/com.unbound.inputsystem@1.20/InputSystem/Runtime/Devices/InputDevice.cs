// Clean-room Unbound Input System implementation.
using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using Unity.Collections.LowLevel.Unsafe;
using UnityEngine.InputSystem.Layouts;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.InputSystem.Utilities;
using UnityEngineInternal.Input;

namespace UnityEngine.InputSystem
{
    public unsafe partial class InputDevice : InputControl
    {
        public const int InvalidDeviceId = 0;

        internal int m_DeviceId = InvalidDeviceId;
        internal int m_DeviceIndex = -1;
        internal DeviceFlags m_DeviceFlags;
        internal InputDeviceDescription m_Description;
        internal double m_LastUpdateTimeInternal;
        internal uint m_CurrentUpdateStepCount;
        internal InputControl[] m_AllControls = Array.Empty<InputControl>();
        internal InputControl[] m_ControlsToReset = Array.Empty<InputControl>();
        internal Controls.ButtonControl[] m_ButtonControls = Array.Empty<Controls.ButtonControl>();
        internal Controls.ButtonControl[] m_FloatButtonControls = Array.Empty<Controls.ButtonControl>();

        // Contiguous unmanaged buffers owned by this device (freed on OnRemoved / Finalize)
        internal void* m_CurrentStatePtr;
        internal void* m_PreviousStatePtr;
        internal void* m_DefaultStatePtr;
        internal void* m_NoiseMaskPtr;
        internal void* m_PressedThisFrameMask;
        internal void* m_ReleasedThisFrameMask;
        internal int m_StateSizeInBytes;

        public InputDeviceDescription description => m_Description;
        public bool enabled => (m_DeviceFlags & (DeviceFlags.DisabledInFrontend | DeviceFlags.DisabledInRuntime | DeviceFlags.DisabledWhileInBackground)) == 0;
        public bool canRunInBackground => (m_DeviceFlags & DeviceFlags.CanRunInBackground) != 0;
        public bool added => (m_DeviceFlags & DeviceFlags.Added) != 0;
        public bool remote => (m_DeviceFlags & DeviceFlags.Remote) != 0;
        public bool native => (m_DeviceFlags & DeviceFlags.Native) != 0;
        public bool updateBeforeRender => (m_DeviceFlags & DeviceFlags.UpdateBeforeRender) != 0;
        public int deviceId => m_DeviceId;
        public double lastUpdateTime => m_LastUpdateTimeInternal - NativeInputSystem.currentTimeOffsetToRealtimeSinceStartup;
        public bool wasUpdatedThisFrame => m_CurrentUpdateStepCount == InputState.updateCount && InputState.updateCount > 0;
        public ReadOnlyArray<InputControl> allControls => new ReadOnlyArray<InputControl>(m_AllControls);

        public override Type valueType => typeof(byte[]);
        public override int valueSizeInBytes => m_StateSizeInBytes;

        public static ReadOnlyArray<InputDevice> all => InputSystem.devices;

        public InputDevice()
        {
            m_Device = this;
        }

        ~InputDevice()
        {
            FreeStateBuffers();
        }

        internal void AllocateStateBuffers(int sizeInBytes)
        {
            FreeStateBuffers();
            int aligned = Math.Max(4, (sizeInBytes + 3) & ~3);
            m_StateSizeInBytes = aligned;
            m_StateBlock.byteOffset = 0;
            m_StateBlock.bitOffset = 0;
            m_StateBlock.sizeInBits = (uint)(aligned * 8);

            m_CurrentStatePtr = (void*)Marshal.AllocHGlobal(aligned);
            m_PreviousStatePtr = (void*)Marshal.AllocHGlobal(aligned);
            m_DefaultStatePtr = (void*)Marshal.AllocHGlobal(aligned);
            m_NoiseMaskPtr = (void*)Marshal.AllocHGlobal(aligned);
            m_PressedThisFrameMask = (void*)Marshal.AllocHGlobal(aligned);
            m_ReleasedThisFrameMask = (void*)Marshal.AllocHGlobal(aligned);

            UnsafeUtility.MemClear(m_CurrentStatePtr, aligned);
            UnsafeUtility.MemClear(m_PreviousStatePtr, aligned);
            UnsafeUtility.MemClear(m_DefaultStatePtr, aligned);
            UnsafeUtility.MemClear(m_NoiseMaskPtr, aligned);
            UnsafeUtility.MemClear(m_PressedThisFrameMask, aligned);
            UnsafeUtility.MemClear(m_ReleasedThisFrameMask, aligned);
        }

        internal void FreeStateBuffers()
        {
            if (m_CurrentStatePtr != null) { Marshal.FreeHGlobal((IntPtr)m_CurrentStatePtr); m_CurrentStatePtr = null; }
            if (m_PreviousStatePtr != null) { Marshal.FreeHGlobal((IntPtr)m_PreviousStatePtr); m_PreviousStatePtr = null; }
            if (m_DefaultStatePtr != null) { Marshal.FreeHGlobal((IntPtr)m_DefaultStatePtr); m_DefaultStatePtr = null; }
            if (m_NoiseMaskPtr != null) { Marshal.FreeHGlobal((IntPtr)m_NoiseMaskPtr); m_NoiseMaskPtr = null; }
            if (m_PressedThisFrameMask != null) { Marshal.FreeHGlobal((IntPtr)m_PressedThisFrameMask); m_PressedThisFrameMask = null; }
            if (m_ReleasedThisFrameMask != null) { Marshal.FreeHGlobal((IntPtr)m_ReleasedThisFrameMask); m_ReleasedThisFrameMask = null; }
            m_StateSizeInBytes = 0;
        }

        internal void FlipStateBuffers()
        {
            if (m_CurrentStatePtr != null && m_PreviousStatePtr != null && m_StateSizeInBytes > 0)
            {
                UnsafeUtility.MemCpy(m_PreviousStatePtr, m_CurrentStatePtr, m_StateSizeInBytes);
            }
            if (m_PressedThisFrameMask != null && m_StateSizeInBytes > 0)
                UnsafeUtility.MemClear(m_PressedThisFrameMask, m_StateSizeInBytes);
            if (m_ReleasedThisFrameMask != null && m_StateSizeInBytes > 0)
                UnsafeUtility.MemClear(m_ReleasedThisFrameMask, m_StateSizeInBytes);
            // Reset per-frame controls (e.g. Mouse.delta, Mouse.scroll)
            var toReset = m_ControlsToReset;
            if (toReset != null && toReset.Length > 0 && m_CurrentStatePtr != null && m_DefaultStatePtr != null)
            {
                for (int i = 0; i < toReset.Length; i++)
                {
                    toReset[i].m_StateBlock.CopyToFrom(m_CurrentStatePtr, m_DefaultStatePtr);
                }
            }
        }

        internal void RecordBitTransitions(void* nextSlicePtr, int byteOffset, int copySize)
        {
            if (m_CurrentStatePtr == null || m_PressedThisFrameMask == null || m_ReleasedThisFrameMask == null || nextSlicePtr == null || copySize <= 0)
                return;
            byte* cur = (byte*)m_CurrentStatePtr + byteOffset;
            byte* nxt = (byte*)nextSlicePtr;
            byte* pr = (byte*)m_PressedThisFrameMask + byteOffset;
            byte* rl = (byte*)m_ReleasedThisFrameMask + byteOffset;
            for (int i = 0; i < copySize; i++)
            {
                byte p = cur[i];
                byte n = nxt[i];
                pr[i] |= (byte)((~p) & n);
                rl[i] |= (byte)(p & (~n));
            }
        }

        internal void RecordFloatButtonTransitions(void* prevFullStatePtr)
        {
            var floatBtns = m_FloatButtonControls;
            if (floatBtns == null || floatBtns.Length == 0 || m_CurrentStatePtr == null || prevFullStatePtr == null)
                return;
            uint step = InputState.s_UpdateCount;
            for (int i = 0; i < floatBtns.Length; i++)
            {
                var btn = floatBtns[i];
                bool wasDown = btn.IsValueConsideredPressed(btn.ReadValueFromState(prevFullStatePtr));
                bool isDown = btn.IsValueConsideredPressed(btn.ReadValueFromState(m_CurrentStatePtr));
                if (isDown && !wasDown)
                    btn.m_LastPressedUpdateCount = step;
                else if (!isDown && wasDown)
                    btn.m_LastReleasedUpdateCount = step;
            }
        }

        internal void RebuildAllControlsCache()
        {
            var list = new List<InputControl>(32);
            var resets = new List<InputControl>(4);
            var buttons = new List<Controls.ButtonControl>(16);
            var floatButtons = new List<Controls.ButtonControl>(4);
            CollectRecursive(this, list, resets, buttons, floatButtons);
            m_AllControls = list.ToArray();
            m_ControlsToReset = resets.ToArray();
            m_ButtonControls = buttons.ToArray();
            m_FloatButtonControls = floatButtons.ToArray();
        }

        private static void CollectRecursive(
            InputControl parent,
            List<InputControl> all,
            List<InputControl> resets,
            List<Controls.ButtonControl> buttons,
            List<Controls.ButtonControl> floatButtons)
        {
            for (int i = 0; i < parent.m_Children.Length; i++)
            {
                var c = parent.m_Children[i];
                all.Add(c);
                if (!c.m_DontReset && c.m_StateBlock.sizeInBits > 0 && (c is Controls.DeltaControl))
                    resets.Add(c);
                if (c is Controls.ButtonControl bc && !bc.m_Synthetic && !bc.m_Noisy)
                {
                    buttons.Add(bc);
                    if (bc.m_StateBlock.format != InputStateBlock.FormatBit || bc.m_StateBlock.sizeInBits != 1)
                        floatButtons.Add(bc);
                }
                CollectRecursive(c, all, resets, buttons, floatButtons);
            }
        }

        public virtual void MakeCurrent() { }
        protected virtual void OnAdded() { }
        protected virtual void OnRemoved() { }
        protected virtual void OnConfigurationChanged() { }

        internal void NotifyAdded() => OnAdded();
        internal void NotifyRemoved() => OnRemoved();
        internal void NotifyConfigurationChanged() => OnConfigurationChanged();

        public long ExecuteCommand<TCommand>(ref TCommand command) where TCommand : struct, IInputDeviceCommandInfo
        {
            var ptr = (InputDeviceCommand*)UnsafeUtility.AddressOf(ref command);
            return ExecuteCommand(ptr);
        }

        protected virtual long ExecuteCommand(InputDeviceCommand* commandPtr)
        {
            if (commandPtr == null || m_DeviceId == InvalidDeviceId)
                return InputDeviceCommand.GenericFailure;

            var onCmd = InputSystem.s_Manager?.m_OnDeviceCommand;
            if (onCmd != null)
            {
                var delegates = onCmd.GetInvocationList();
                for (int i = 0; i < delegates.Length; i++)
                {
                    if (delegates[i] is InputDeviceCommandDelegate cb)
                    {
                        long? result = cb(this, commandPtr);
                        if (result.HasValue)
                            return result.Value;
                    }
                }
            }

            return NativeInputSystem.IOCTL(m_DeviceId, commandPtr->type, (IntPtr)commandPtr->payloadPtr, commandPtr->payloadSizeInBytes);
        }

        public override object ReadValueFromBufferAsObject(void* buffer, int bufferSize)
        {
            var arr = new byte[bufferSize];
            if (buffer != null && bufferSize > 0)
                Marshal.Copy((IntPtr)buffer, arr, 0, bufferSize);
            return arr;
        }

        public override object ReadValueFromStateAsObject(void* statePtr)
        {
            return ReadValueFromBufferAsObject(statePtr, m_StateSizeInBytes);
        }

        public override void ReadValueFromStateIntoBuffer(void* statePtr, void* bufferPtr, int bufferSize)
        {
            int copy = Math.Min(bufferSize, m_StateSizeInBytes);
            if (statePtr != null && bufferPtr != null && copy > 0)
                UnsafeUtility.MemCpy(bufferPtr, statePtr, copy);
        }

        public override bool CompareValue(void* firstStatePtr, void* secondStatePtr)
        {
            if (firstStatePtr == null || secondStatePtr == null || m_StateSizeInBytes <= 0)
                return false;
            return UnsafeUtility.MemCmp(firstStatePtr, secondStatePtr, m_StateSizeInBytes) != 0;
        }
    }
}
