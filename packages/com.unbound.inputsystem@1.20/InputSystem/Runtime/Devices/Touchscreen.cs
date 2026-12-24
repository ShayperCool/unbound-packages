// Clean-room Unbound Input System implementation.
using System;
using Unity.Collections.LowLevel.Unsafe;
using UnityEngine.InputSystem.Controls;
using UnityEngine.InputSystem.Layouts;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.InputSystem.Utilities;

namespace UnityEngine.InputSystem
{
    [InputControlLayout(isGenericTypeOfDevice = true, stateType = typeof(TouchscreenState))]
    public unsafe partial class Touchscreen : Pointer, IInputStateCallbackReceiver, IEventMerger, ICustomDeviceReset
    {
        public static new Touchscreen current { get; internal set; }

        internal TouchControl[] m_TouchControls = Array.Empty<TouchControl>();

        public TouchControl primaryTouch { get; protected set; }
        public ReadOnlyArray<TouchControl> touches
        {
            get => new ReadOnlyArray<TouchControl>(m_TouchControls);
            protected set => m_TouchControls = value.ToArray();
        }
        protected TouchControl[] touchControlArray
        {
            get => m_TouchControls;
            set => m_TouchControls = value ?? Array.Empty<TouchControl>();
        }

        public Touchscreen() { }

        protected override void FinishSetup()
        {
            base.FinishSetup();
            primaryTouch = TryGetChildControl<TouchControl>("primaryTouch");
            if (primaryTouch != null)
            {
                position = primaryTouch.position;
                delta = primaryTouch.delta;
                pressure = primaryTouch.pressure;
                radius = primaryTouch.radius;
                press = primaryTouch.press;
                displayIndex = primaryTouch.displayIndex;
            }
        }

        public override void MakeCurrent()
        {
            base.MakeCurrent();
            current = this;
        }

        protected override void OnRemoved()
        {
            base.OnRemoved();
            if (current == this)
                current = InputSystem.GetDevice<Touchscreen>();
        }

        internal void ApplyTouchStateEvent(TouchState* touchState, double time)
        {
            if (touchState == null || m_CurrentStatePtr == null)
                return;

            // Locate existing slot with matching touchId or first free slot
            int slot = -1;
            int freeSlot = -1;
            byte* basePtr = (byte*)m_CurrentStatePtr;

            for (int i = 0; i < TouchscreenState.MaxTouches; i++)
            {
                var existing = (TouchState*)(basePtr + 56 + i * 56);
                if (existing->touchId == touchState->touchId && touchState->touchId != 0)
                {
                    slot = i;
                    break;
                }
                if (freeSlot < 0 && existing->isNoneEndedOrCanceled)
                    freeSlot = i;
            }
            if (slot < 0)
                slot = freeSlot >= 0 ? freeSlot : 0;

            var target = (TouchState*)(basePtr + 56 + slot * 56);
            bool accumulateTarget = target->updateStepCount == InputState.updateCount && InputState.updateCount > 0 && target->touchId == touchState->touchId;
            Vector2 prevTargetDelta = accumulateTarget ? target->delta : Vector2.zero;
            *target = *touchState;
            if (accumulateTarget)
                target->delta += prevTargetDelta;
            target->updateStepCount = InputState.updateCount;

            // Update primaryTouch when this is slot 0 or primary touch
            var primary = (TouchState*)basePtr;
            if (slot == 0 || primary->touchId == touchState->touchId || primary->isNoneEndedOrCanceled || touchState->isPrimaryTouch)
            {
                bool accumulatePrimary = primary->updateStepCount == InputState.updateCount && InputState.updateCount > 0 && primary->touchId == touchState->touchId;
                Vector2 prevPrimaryDelta = accumulatePrimary ? primary->delta : Vector2.zero;
                *primary = *touchState;
                if (accumulatePrimary)
                    primary->delta += prevPrimaryDelta;
                primary->isPrimaryTouch = true;
                primary->updateStepCount = InputState.updateCount;
            }

            // Forward to EnhancedTouch (zero-alloc)
            EnhancedTouch.Touch.OnTouchStateReceived(this, slot, ref *target, time);
        }

        protected new void OnNextUpdate()
        {
            base.OnNextUpdate();
            if (m_CurrentStatePtr == null) return;
            byte* basePtr = (byte*)m_CurrentStatePtr;
            for (int i = 0; i <= TouchscreenState.MaxTouches; i++)
            {
                var ts = (TouchState*)(basePtr + i * 56);
                ts->delta = Vector2.zero;
                if (ts->phase == TouchPhase.Began || ts->phase == TouchPhase.Moved)
                    ts->phase = TouchPhase.Stationary;
                else if (ts->phase == TouchPhase.Ended || ts->phase == TouchPhase.Canceled)
                {
                    ts->phase = TouchPhase.None;
                    ts->touchId = 0;
                }
            }
        }

        protected new void OnStateEvent(InputEventPtr eventPtr)
        {
            if (eventPtr.IsA<StateEvent>())
            {
                var se = StateEvent.From(eventPtr);
                if (se->stateFormat == TouchState.Format && se->stateSizeInBytes >= (uint)sizeof(TouchState))
                {
                    ApplyTouchStateEvent((TouchState*)se->state, eventPtr.time);
                    return;
                }
            }
        }

        void UnityEngine.InputSystem.LowLevel.ICustomDeviceReset.Reset()
        {
            if (m_CurrentStatePtr != null && m_StateSizeInBytes > 0)
                UnsafeUtility.MemClear(m_CurrentStatePtr, m_StateSizeInBytes);
        }

        bool UnityEngine.InputSystem.LowLevel.IEventMerger.MergeForward(InputEventPtr currentEventPtr, InputEventPtr nextEventPtr) => false;
        bool UnityEngine.InputSystem.LowLevel.IInputStateCallbackReceiver.GetStateOffsetForEvent(InputControl control, InputEventPtr eventPtr, ref uint offset) => false;
        void UnityEngine.InputSystem.LowLevel.IInputStateCallbackReceiver.OnNextUpdate() => OnNextUpdate();
        void UnityEngine.InputSystem.LowLevel.IInputStateCallbackReceiver.OnStateEvent(InputEventPtr eventPtr) => OnStateEvent(eventPtr);
    }
}
