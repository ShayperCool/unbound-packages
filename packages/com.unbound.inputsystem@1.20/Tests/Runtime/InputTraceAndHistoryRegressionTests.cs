// Clean-room Unbound Input System trace and state-history regression tests (MIT License)
using System;
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using Unity.Collections.LowLevel.Unsafe;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.InputSystem.Utilities;

namespace UnityEngine.InputSystem.Tests
{
    public unsafe class InputTraceAndHistoryRegressionTests
    {
        private readonly List<InputDevice> m_CreatedDevices = new List<InputDevice>();
        private readonly List<IDisposable> m_Disposables = new List<IDisposable>();

        [TearDown]
        public void TearDown()
        {
            for (int i = m_Disposables.Count - 1; i >= 0; i--)
                m_Disposables[i]?.Dispose();
            m_Disposables.Clear();

            for (int i = m_CreatedDevices.Count - 1; i >= 0; i--)
            {
                var dev = m_CreatedDevices[i];
                if (dev != null && dev.added)
                    InputSystem.RemoveDevice(dev);
            }
            m_CreatedDevices.Clear();
            InputSystem.Update();
        }

        private TDevice AddTestDevice<TDevice>() where TDevice : InputDevice
        {
            var dev = InputSystem.AddDevice<TDevice>();
            m_CreatedDevices.Add(dev);
            return dev;
        }

        private T Track<T>(T disposable) where T : IDisposable
        {
            m_Disposables.Add(disposable);
            return disposable;
        }

        [Test]
        public void InputActionTrace_SubscribeRecordEnumerateAndClear_WorksEndToEnd()
        {
            var gamepad = AddTestDevice<Gamepad>();
            var map = new InputActionMap("Gameplay");
            var fire = map.AddAction("Fire", InputActionType.Button, "<Gamepad>/buttonSouth");
            var trigger = map.AddAction("Throttle", InputActionType.Value, "<Gamepad>/rightTrigger");
            map.Enable();

            try
            {
                using (var trace = new InputActionTrace())
                {
                    trace.SubscribeTo(map);
                    Assert.AreEqual(0, trace.count);

                    InputSystem.QueueStateEvent(gamepad, new GamepadState { buttons = 1u << (int)GamepadButton.South, rightTrigger = 0.75f }, time: 1.5);
                    InputSystem.Update();

                    Assert.GreaterOrEqual(trace.count, 2, "Expected both Fire and Throttle action events to be recorded.");
                    Assert.AreEqual(trace.count, trace.buffer.eventCount);

                    bool sawFirePerformed = false;
                    bool sawThrottleValue = false;
                    foreach (var ev in trace)
                    {
                        Assert.IsNotNull(ev.action);
                        Assert.IsNotNull(ev.control);
                        Assert.GreaterOrEqual(ev.duration, 0.0);
                        Assert.IsNotEmpty(ev.ToString());

                        if (ev.action == fire && ev.phase == InputActionPhase.Performed)
                        {
                            sawFirePerformed = true;
                            Assert.AreEqual(1f, ev.ReadValue<float>(), 0.01f);
                            Assert.AreEqual(1f, (float)ev.ReadValueAsObject(), 0.01f);
                            float raw = 0f;
                            ev.ReadValue(&raw, sizeof(float));
                            Assert.AreEqual(1f, raw, 0.01f);
                        }
                        else if (ev.action == trigger && ev.phase == InputActionPhase.Performed)
                        {
                            sawThrottleValue = true;
                            Assert.AreEqual(0.75f, ev.ReadValue<float>(), 0.01f);
                        }
                    }

                    Assert.IsTrue(sawFirePerformed, "Expected Fire Performed event in InputActionTrace.");
                    Assert.IsTrue(sawThrottleValue, "Expected Throttle Performed event in InputActionTrace.");
                    Assert.IsNotEmpty(trace.ToString());

                    trace.Clear();
                    Assert.AreEqual(0, trace.count);
                    Assert.AreEqual(0, trace.buffer.eventCount);

                    trace.UnsubscribeFrom(map);
                    InputSystem.QueueStateEvent(gamepad, new GamepadState { buttons = 0u, rightTrigger = 0f }, time: 2.0);
                    InputSystem.Update();
                    Assert.AreEqual(0, trace.count, "Trace should not record after UnsubscribeFrom(map).");
                }
            }
            finally
            {
                map.Disable();
                map.Dispose();
            }
        }

        [Test]
        public void InputActionTrace_SubscribeToAll_And_UnsubscribeFromAll_RecordsStandaloneActions()
        {
            var gamepad = AddTestDevice<Gamepad>();
            var standalone = new InputAction("Jump", InputActionType.Button, "<Gamepad>/buttonEast");
            standalone.Enable();

            try
            {
                using (var trace = new InputActionTrace())
                {
                    trace.SubscribeToAll();
                    InputSystem.QueueStateEvent(gamepad, new GamepadState { buttons = 1u << (int)GamepadButton.East }, time: 3.0);
                    InputSystem.Update();

                    Assert.GreaterOrEqual(trace.count, 1);
                    bool sawJump = false;
                    foreach (var ev in trace)
                    {
                        if (ev.action == standalone && ev.phase == InputActionPhase.Performed)
                            sawJump = true;
                    }
                    Assert.IsTrue(sawJump, "SubscribeToAll must capture standalone InputAction callbacks.");

                    trace.Clear();
                    trace.UnsubscribeFromAll();
                    InputSystem.QueueStateEvent(gamepad, new GamepadState { buttons = 0u }, time: 3.5);
                    InputSystem.Update();
                    Assert.AreEqual(0, trace.count, "UnsubscribeFromAll must stop recording.");
                }
            }
            finally
            {
                standalone.Disable();
                standalone.Dispose();
            }
        }

        [Test]
        public void InputActionTrace_SteadyStateRecord_ZeroGCAlloc()
        {
            var gamepad = AddTestDevice<Gamepad>();
            var action = new InputAction("Axis", InputActionType.Value, "<Gamepad>/leftTrigger");
            action.Enable();

            try
            {
                using (var trace = new InputActionTrace(action))
                {
                    // Warm up buffer and lookup tables
                    for (int i = 0; i < 4; i++)
                    {
                        InputSystem.QueueStateEvent(gamepad, new GamepadState { leftTrigger = (i % 2 == 0) ? 0.25f : 0.75f });
                        InputSystem.Update();
                    }
                    trace.Clear();

                    long before = GC.GetAllocatedBytesForCurrentThread();
                    for (int i = 0; i < 16; i++)
                    {
                        InputSystem.QueueStateEvent(gamepad, new GamepadState { leftTrigger = (i % 2 == 0) ? 0.2f : 0.8f });
                        InputSystem.Update();
                    }
                    long after = GC.GetAllocatedBytesForCurrentThread();

                    Assert.GreaterOrEqual(trace.count, 16);
                    Assert.AreEqual(0L, after - before, "InputActionTrace steady-state recording must allocate 0 B on the GC heap.");
                }
            }
            finally
            {
                action.Disable();
                action.Dispose();
            }
        }

        [Test]
        public void InputEventTrace_RecordFilterFrameMarkersSerializeAndReplay_WorksEndToEnd()
        {
            var gamepad = AddTestDevice<Gamepad>();
            var playbackGamepad = AddTestDevice<Gamepad>();

            using (var trace = new InputEventTrace(gamepad, bufferSizeInBytes: 4096))
            {
                trace.recordFrameMarkers = true;
                int callbackHits = 0;
                trace.onEvent += _ => callbackHits++;
                trace.Enable();
                Assert.IsTrue(trace.enabled);
                Assert.AreEqual(4096L, trace.allocatedSizeInBytes);

                InputSystem.QueueStateEvent(gamepad, new GamepadState { leftTrigger = 0.6f }, time: 10.0);
                InputSystem.Update();
                InputSystem.QueueStateEvent(gamepad, new GamepadState { leftTrigger = 0.9f }, time: 10.5);
                InputSystem.Update();

                trace.Disable();
                Assert.IsFalse(trace.enabled);
                Assert.GreaterOrEqual(trace.eventCount, 4, "Expected at least 2 frame markers + 2 state events.");
                Assert.AreEqual(trace.eventCount, callbackHits);
                Assert.Greater(trace.totalEventSizeInBytes, 0);
                Assert.AreEqual(1, trace.deviceInfos.Count);
                Assert.AreEqual(gamepad.deviceId, trace.deviceInfos[0].deviceId);

                int frameMarkers = 0;
                int stateEvents = 0;
                InputEventPtr cursor = default;
                while (trace.GetNextEvent(ref cursor))
                {
                    if (cursor.type == InputEventTrace.FrameMarkerEvent)
                        frameMarkers++;
                    else if (cursor.type == StateEvent.Type)
                        stateEvents++;
                }
                Assert.GreaterOrEqual(frameMarkers, 2);
                Assert.AreEqual(2, stateEvents);

                // Binary stream round-trip
                byte[] bytes;
                using (var ms = new MemoryStream())
                {
                    trace.WriteTo(ms);
                    bytes = ms.ToArray();
                }

                using (var ms = new MemoryStream(bytes))
                using (var loaded = InputEventTrace.LoadFrom(ms))
                {
                    Assert.AreEqual(trace.eventCount, loaded.eventCount);
                    Assert.AreEqual(trace.deviceInfos.Count, loaded.deviceInfos.Count);

                    bool finishedCalled = false;
                    int replayedEvents = 0;
                    using (var replay = loaded.Replay()
                        .WithDeviceMappedFromTo(gamepad, playbackGamepad)
                        .OnEvent(_ => replayedEvents++)
                        .OnFinished(() => finishedCalled = true)
                        .PlayAllEvents())
                    {
                        Assert.IsTrue(replay.finished);
                        Assert.IsTrue(finishedCalled);
                        Assert.AreEqual(2, replayedEvents);
                    }

                    InputSystem.Update();
                    Assert.AreEqual(0.9f, playbackGamepad.leftTrigger.ReadValue(), 0.01f, "Replayed event should update mapped playback device.");
                }
            }
        }

        [Test]
        public void InputEventTrace_RingBufferWrapAround_EvictsOldestCleanly()
        {
            var gamepad = AddTestDevice<Gamepad>();
            int stateEventSize = 24 + UnsafeUtility.SizeOf<GamepadState>();
            int alignedSize = (stateEventSize + 3) & ~3;
            long capacity = alignedSize * 3; // Fits at most 3 state events

            using (var trace = new InputEventTrace(gamepad, bufferSizeInBytes: capacity, growBuffer: false))
            {
                trace.Enable();
                for (int i = 1; i <= 7; i++)
                {
                    InputSystem.QueueStateEvent(gamepad, new GamepadState { rightTrigger = i * 0.1f }, time: i);
                    InputSystem.Update();
                }
                trace.Disable();

                Assert.AreEqual(3L, trace.eventCount, "Ring buffer must hold only the latest 3 events.");
                var seen = new List<float>();
                foreach (var ev in trace)
                {
                    var se = (StateEvent*)ev.data;
                    var gs = *(GamepadState*)se->state;
                    seen.Add(gs.rightTrigger);
                }
                Assert.AreEqual(3, seen.Count);
                Assert.AreEqual(0.5f, seen[0], 0.001f);
                Assert.AreEqual(0.6f, seen[1], 0.001f);
                Assert.AreEqual(0.7f, seen[2], 0.001f);
            }
        }

        [Test]
        public void InputEventTrace_SteadyStateRecord_ZeroGCAlloc()
        {
            var gamepad = AddTestDevice<Gamepad>();
            using (var trace = new InputEventTrace(gamepad, bufferSizeInBytes: 65536))
            {
                trace.Enable();
                // Warm up device info and native buffer
                InputSystem.QueueStateEvent(gamepad, new GamepadState { leftTrigger = 0.1f });
                InputSystem.Update();
                trace.Clear();

                // Re-record once so DeviceInfo is already populated after Clear
                InputSystem.QueueStateEvent(gamepad, new GamepadState { leftTrigger = 0.2f });
                InputSystem.Update();

                long before = GC.GetAllocatedBytesForCurrentThread();
                for (int i = 0; i < 16; i++)
                {
                    InputSystem.QueueStateEvent(gamepad, new GamepadState { leftTrigger = (i % 2 == 0) ? 0.3f : 0.7f });
                    InputSystem.Update();
                }
                long after = GC.GetAllocatedBytesForCurrentThread();
                trace.Disable();

                Assert.GreaterOrEqual(trace.eventCount, 17L);
                Assert.AreEqual(0L, after - before, "InputEventTrace steady-state recording must allocate 0 B on the GC heap.");
            }
        }

        [Test]
        public void InputStateHistory_UntypedAndTyped_RecordingRingBufferAndExtraMemory()
        {
            var gamepad = AddTestDevice<Gamepad>();

            using (var history = new InputStateHistory<float>(gamepad.leftTrigger))
            {
                history.historyDepth = 3;
                history.extraMemoryPerRecord = sizeof(int);
                int addedCallbacks = 0;
                history.onRecordAdded = _ => addedCallbacks++;

                var r1 = history.RecordStateChange(gamepad.leftTrigger, 0.25f, 1.0);
                *(int*)r1.GetUnsafeExtraMemoryPtr() = 101;
                var r2 = history.RecordStateChange(gamepad.leftTrigger, 0.50f, 2.0);
                *(int*)r2.GetUnsafeExtraMemoryPtr() = 202;
                var r3 = history.RecordStateChange(gamepad.leftTrigger, 0.75f, 3.0);
                *(int*)r3.GetUnsafeExtraMemoryPtr() = 303;

                Assert.AreEqual(3, history.Count);
                Assert.AreEqual(3, addedCallbacks);
                Assert.IsTrue(r1.valid);
                Assert.AreEqual(0.25f, r1.ReadValue(), 0.001f);
                Assert.AreEqual(101, *(int*)r1.GetUnsafeExtraMemoryPtr());
                Assert.AreEqual(r2, r1.next);
                Assert.AreEqual(r1, r2.previous);
                Assert.IsFalse(r1.previous.valid);
                Assert.IsFalse(r3.next.valid);

                // Fourth record wraps around and invalidates r1
                var r4 = history.RecordStateChange(gamepad.leftTrigger, 1.00f, 4.0);
                Assert.AreEqual(3, history.Count);
                Assert.IsFalse(r1.valid, "Oldest record must become invalid when evicted by ring buffer wrap-around.");
                Assert.IsTrue(r4.valid);
                Assert.AreEqual(0.50f, history[0].ReadValue(), 0.001f);
                Assert.AreEqual(0.75f, history[1].ReadValue(), 0.001f);
                Assert.AreEqual(1.00f, history[2].ReadValue(), 0.001f);
                Assert.AreEqual(202, *(int*)history[0].GetUnsafeExtraMemoryPtr());

                // Live StartRecording via state change monitor
                history.Clear();
                Assert.AreEqual(0, history.Count);
                history.StartRecording();
                InputSystem.QueueStateEvent(gamepad, new GamepadState { leftTrigger = 0.42f }, time: 5.0);
                InputSystem.Update();
                history.StopRecording();

                Assert.GreaterOrEqual(history.Count, 1);
                Assert.AreEqual(0.42f, history[history.Count - 1].ReadValue(), 0.01f);

                // Steady-state 0 B GC alloc check
                history.Clear();
                history.RecordStateChange(gamepad.leftTrigger, 0.1f, 6.0);
                long before = GC.GetAllocatedBytesForCurrentThread();
                for (int i = 0; i < 20; i++)
                {
                    var rec = history.RecordStateChange(gamepad.leftTrigger, i * 0.05f, 7.0 + i);
                    _ = rec.ReadValue();
                }
                long after = GC.GetAllocatedBytesForCurrentThread();
                Assert.AreEqual(0L, after - before, "InputStateHistory<TValue> steady-state recording/reading must allocate 0 B on the GC heap.");
            }

            // Untyped InputStateHistory with multi-control tracking
            using (var untyped = new InputStateHistory(new InputControl[] { gamepad.leftTrigger, gamepad.rightTrigger }))
            {
                float v1 = 0.33f;
                float v2 = 0.88f;
                var u1 = untyped.RecordStateChange(gamepad.leftTrigger, &v1, 1.0);
                var u2 = untyped.RecordStateChange(gamepad.rightTrigger, &v2, 2.0);
                Assert.AreEqual(2, untyped.Count);
                Assert.AreSame(gamepad.leftTrigger, u1.control);
                Assert.AreSame(gamepad.rightTrigger, u2.control);
                Assert.AreEqual(0.33f, u1.ReadValue<float>(), 0.001f);
                Assert.AreEqual(0.88f, (float)u2.ReadValueAsObject(), 0.001f);

                var copied = untyped.AddRecord(u1);
                Assert.AreEqual(3, untyped.Count);
                Assert.AreEqual(0.33f, copied.ReadValue<float>(), 0.001f);
            }
        }

        [Test]
        public void InputStateHistory_ClearInvalidatesPriorRecords_AndAddRecordHandlesFullRingSelfEviction()
        {
            var gamepad = AddTestDevice<Gamepad>();

            using (var history = new InputStateHistory<float>(gamepad.leftTrigger))
            {
                history.historyDepth = 3;
                history.extraMemoryPerRecord = sizeof(int);

                var r0 = history.RecordStateChange(gamepad.leftTrigger, 0.1f, 1.0);
                *(int*)r0.GetUnsafeExtraMemoryPtr() = 777;
                var r1 = history.RecordStateChange(gamepad.leftTrigger, 0.2f, 2.0);
                var r2 = history.RecordStateChange(gamepad.leftTrigger, 0.3f, 3.0);

                // Self-eviction when ring buffer is full: AddRecord(history[0]) must copy r0 before overwriting slot 0!
                var duplicated = history.AddRecord(history[0]);
                Assert.AreEqual(3, history.Count);
                Assert.IsFalse(r0.valid, "Original oldest record should be evicted.");
                Assert.IsTrue(duplicated.valid);
                Assert.AreEqual(0.1f, duplicated.ReadValue(), 0.001f);
                Assert.AreEqual(777, *(int*)duplicated.GetUnsafeExtraMemoryPtr());
                Assert.AreEqual(0.2f, history[0].ReadValue(), 0.001f);
                Assert.AreEqual(0.3f, history[1].ReadValue(), 0.001f);
                Assert.AreEqual(0.1f, history[2].ReadValue(), 0.001f);

                // Clear() must invalidate ALL previously captured record handles immediately and after fewer new records.
                var beforeClearA = history[0];
                var beforeClearB = history[1];
                var beforeClearC = history[2];
                history.Clear();
                Assert.AreEqual(0, history.Count);
                Assert.IsFalse(beforeClearA.valid, "Clear() must invalidate prior record 0.");
                Assert.IsFalse(beforeClearB.valid, "Clear() must invalidate prior record 1.");
                Assert.IsFalse(beforeClearC.valid, "Clear() must invalidate prior record 2.");

                var afterClear = history.RecordStateChange(gamepad.leftTrigger, 0.9f, 10.0);
                Assert.IsTrue(afterClear.valid);
                Assert.IsFalse(beforeClearB.valid, "Prior record 1 must remain invalid when Count == 1.");
                Assert.IsFalse(beforeClearC.valid, "Prior record 2 must remain invalid when Count == 1.");

                // CopyFrom from smaller-extra-memory history must zero trailing extra memory in destination.
                using (var smallExtra = new InputStateHistory<float>(gamepad.leftTrigger))
                {
                    smallExtra.extraMemoryPerRecord = 0;
                    var srcRec = smallExtra.RecordStateChange(gamepad.leftTrigger, 0.55f, 11.0);
                    *(int*)afterClear.GetUnsafeExtraMemoryPtr() = 999;
                    afterClear.CopyFrom(srcRec);
                    Assert.AreEqual(0.55f, afterClear.ReadValue(), 0.001f);
                    Assert.AreEqual(0, *(int*)afterClear.GetUnsafeExtraMemoryPtr(), "CopyFrom must clear uncopied destination extra memory.");
                }
            }
        }

        [Test]
        public void InputStateHistory_StartRecording_IgnoresUnrelatedControlChangesOnSameDevice()
        {
            var gamepad = AddTestDevice<Gamepad>();
            using (var history = new InputStateHistory<float>(gamepad.leftTrigger))
            {
                history.StartRecording();

                // Change unrelated controls on the same Gamepad (leftTrigger stays 0.0f)
                InputSystem.QueueStateEvent(gamepad, new GamepadState { buttons = 1u << (int)GamepadButton.South, rightTrigger = 0.8f }, time: 1.0);
                InputSystem.Update();
                Assert.AreEqual(0, history.Count, "Unrelated control changes on the same device must not record into leftTrigger history.");

                // Now change leftTrigger
                InputSystem.QueueStateEvent(gamepad, new GamepadState { buttons = 1u << (int)GamepadButton.South, rightTrigger = 0.8f, leftTrigger = 0.65f }, time: 2.0);
                InputSystem.Update();
                Assert.AreEqual(1, history.Count, "Changing leftTrigger must record exactly one entry.");
                Assert.AreEqual(0.65f, history[0].ReadValue(), 0.01f);

                // Sending identical leftTrigger value again with another button change must NOT record
                InputSystem.QueueStateEvent(gamepad, new GamepadState { buttons = 0u, rightTrigger = 0.1f, leftTrigger = 0.65f }, time: 3.0);
                InputSystem.Update();
                Assert.AreEqual(1, history.Count, "Unchanged leftTrigger value must not record duplicate entries.");

                history.StopRecording();
            }
        }

        [Test]
        public void InputActionTrace_CompositeBindingReadValueAsObject_And_DeduplicatedActionAndMapSubscription()
        {
            var keyboard = AddTestDevice<Keyboard>();
            var map = new InputActionMap("Movement");
            var move = map.AddAction("Move", InputActionType.Value);
            move.AddCompositeBinding("2DVector")
                .With("Up", "<Keyboard>/w")
                .With("Down", "<Keyboard>/s")
                .With("Left", "<Keyboard>/a")
                .With("Right", "<Keyboard>/d");
            map.Enable();

            try
            {
                using (var trace = new InputActionTrace())
                {
                    // Subscribe to BOTH action and parent map: should not double-record!
                    trace.SubscribeTo(move);
                    trace.SubscribeTo(map);

                    InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.D), time: 1.0);
                    InputSystem.Update();

                    int performedCount = 0;
                    foreach (var ev in trace)
                    {
                        if (ev.action == move && ev.phase == InputActionPhase.Performed)
                        {
                            performedCount++;
                            var vec = ev.ReadValue<Vector2>();
                            Assert.AreEqual(1f, vec.x, 0.01f);
                            Assert.AreEqual(0f, vec.y, 0.01f);

                            object boxed = ev.ReadValueAsObject();
                            Assert.IsInstanceOf<Vector2>(boxed, "ReadValueAsObject() for 2DVector composite must return Vector2, not part control float.");
                            var boxedVec = (Vector2)boxed;
                            Assert.AreEqual(1f, boxedVec.x, 0.01f);
                            Assert.AreEqual(0f, boxedVec.y, 0.01f);
                            Assert.IsNotEmpty(ev.ToString());
                        }
                    }

                    Assert.AreEqual(1, performedCount, "Subscribing to both an InputAction and its parent InputActionMap must not record duplicate events.");
                }
            }
            finally
            {
                map.Disable();
                map.Dispose();
            }
        }

        [Test]
        public void InputEventTrace_ReadFromWhileEnabled_CorruptSizeValidation_ResizeAndFrameByFrameReplay()
        {
            var gamepad = AddTestDevice<Gamepad>();
            var replayGamepad = AddTestDevice<Gamepad>();

            byte[] serialized;
            using (var source = new InputEventTrace(gamepad, bufferSizeInBytes: 4096))
            {
                source.recordFrameMarkers = true;
                source.Enable();

                InputSystem.QueueStateEvent(gamepad, new GamepadState { leftTrigger = 0.25f }, time: 1.0);
                InputSystem.Update();
                // Empty frame (frame marker only)
                InputSystem.Update();
                InputSystem.QueueStateEvent(gamepad, new GamepadState { leftTrigger = 0.85f }, time: 3.0);
                InputSystem.Update();
                source.Disable();

                using (var ms = new MemoryStream())
                {
                    source.WriteTo(ms);
                    serialized = ms.ToArray();
                }

                // Resize grow and shrink
                Assert.IsTrue(source.Resize(8192));
                Assert.AreEqual(8192L, source.allocatedSizeInBytes);
                Assert.GreaterOrEqual(source.eventCount, 5L);
            }

            // ReadFrom while enabled with recordFrameMarkers=true loading a trace: must NOT invoke onEvent during ReadFrom
            using (var target = new InputEventTrace(bufferSizeInBytes: 4096))
            {
                target.recordFrameMarkers = true;
                int liveCallbacks = 0;
                target.onEvent += _ => liveCallbacks++;
                target.Enable();

                using (var ms = new MemoryStream(serialized))
                    target.ReadFrom(ms);

                Assert.AreEqual(0, liveCallbacks, "ReadFrom must not fire live onEvent callbacks.");
                target.Disable();

                // Frame-by-frame replay must preserve the empty middle frame across separate Update() calls
                int replayed = 0;
                using (var replay = target.Replay()
                    .WithDeviceMappedFromTo(gamepad, replayGamepad)
                    .OnEvent(_ => replayed++)
                    .PlayAllFramesOneByOne())
                {
                    InputSystem.Update();
                    Assert.AreEqual(1, replayed, "Frame 1 should replay event 1.");
                    Assert.AreEqual(0.25f, replayGamepad.leftTrigger.ReadValue(), 0.01f);

                    InputSystem.Update();
                    Assert.AreEqual(1, replayed, "Frame 2 (empty frame) should not collapse Frame 3's event.");

                    InputSystem.Update();
                    Assert.AreEqual(2, replayed, "Frame 3 should replay event 2.");
                    Assert.AreEqual(0.85f, replayGamepad.leftTrigger.ReadValue(), 0.01f);
                }
            }

            // Corrupt event stream where header.sizeInBytes != rawSize must throw IOException
            using (var ms = new MemoryStream())
            using (var bw = new BinaryWriter(ms))
            {
                bw.Write(0x52544549u); // magic "IETR"
                bw.Write(1);           // version
                bw.Write(0);           // deviceId
                bw.Write(false);       // recordFrameMarkers
                bw.Write(1L);          // eventCount
                bw.Write(20L);         // totalSize
                bw.Write(20);          // rawSize = 20
                byte[] badEvent = new byte[20];
                // InputEvent layout: [0..4] type, [4..6] sizeInBytes (ushort) -> set to 999 != 20
                badEvent[0] = (byte)'S'; badEvent[1] = (byte)'T'; badEvent[2] = (byte)'A'; badEvent[3] = (byte)'T';
                badEvent[4] = (byte)(999 & 0xFF); badEvent[5] = (byte)((999 >> 8) & 0xFF);
                bw.Write(badEvent);
                bw.Flush();
                ms.Position = 0;

                Assert.Throws<IOException>(() =>
                {
                    using (var corrupt = InputEventTrace.LoadFrom(ms)) { }
                });
            }
        }

        [Test]
        public void NativeDiscoveryOnInitialize_PopulatesKeyboardCurrentAndShortcutKeyLookupBeforeFirstUpdate()
        {
            // Verify that a freshly initialized InputManager pumps initial native device discovery
            // during BeforeSceneLoad / Initialize so Keyboard.current and Keyboard.current["F1"]
            // are available to AfterSceneLoad listeners before frame 1's player loop tick.
            const System.Reflection.BindingFlags AnyStatic =
                System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public;
            const System.Reflection.BindingFlags AnyInstance =
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public;

            var inputSystemType = typeof(InputSystem);
            var managerField = inputSystemType.GetField("s_Manager", AnyStatic);
            var inputManagerType = inputSystemType.Assembly.GetType("UnityEngine.InputSystem.InputManager");
            var nativeSystemType = typeof(UnityEngine.Input).Assembly.GetType("UnityEngineInternal.Input.NativeInputSystem");
            var nativeInputType = typeof(UnityEngine.Input).Assembly.GetType("Unbound.Runtime.NativeInput");

            var prevManager = managerField?.GetValue(null);
            var onShouldRunField = nativeSystemType?.GetField("onShouldRunUpdate", AnyStatic);
            var onBeforeField = nativeSystemType?.GetField("onBeforeUpdate", AnyStatic);
            var onUpdateField = nativeSystemType?.GetField("onUpdate", AnyStatic);
            var onDiscoveredProp = nativeSystemType?.GetProperty("onDeviceDiscovered", AnyStatic);
            var prevShouldRun = onShouldRunField?.GetValue(null);
            var prevBefore = onBeforeField?.GetValue(null);
            var prevUpdate = onUpdateField?.GetValue(null);
            var prevDiscovered = onDiscoveredProp?.GetValue(null);

            var keyboardSetter = typeof(Keyboard).GetProperty(nameof(Keyboard.current), AnyStatic)?.GetSetMethod(nonPublic: true);
            var mouseSetter = typeof(Mouse).GetProperty(nameof(Mouse.current), AnyStatic)?.GetSetMethod(nonPublic: true);
            var pointerSetter = typeof(Pointer).GetProperty(nameof(Pointer.current), AnyStatic)?.GetSetMethod(nonPublic: true);
            var gamepadSetter = typeof(Gamepad).GetProperty(nameof(Gamepad.current), AnyStatic)?.GetSetMethod(nonPublic: true);
            var prevKeyboard = Keyboard.current;
            var prevMouse = Mouse.current;
            var prevPointer = Pointer.current;
            var prevGamepad = Gamepad.current;

            var projectInfoType = typeof(UnityEngine.Input).Assembly.GetType("UnityEngine.ProjectInfo");
            var isAndroidField = projectInfoType?.GetField("IsAndroidPlayer", AnyStatic);
            bool prevAndroid = isAndroidField != null && (bool)isAndroidField.GetValue(null);

            var inputStateType = inputSystemType.Assembly.GetType("UnityEngine.InputSystem.LowLevel.InputState");
            var updateCountField = inputStateType?.GetField("s_UpdateCount", AnyStatic);
            var dynamicUpdateCountField = inputStateType?.GetField("s_DynamicUpdateCount", AnyStatic);
            var lastDynamicFrameField = inputStateType?.GetField("s_LastDynamicFrameCount", AnyStatic);
            var prevUpdateCount = updateCountField?.GetValue(null);
            var prevDynamicUpdateCount = dynamicUpdateCountField?.GetValue(null);
            var prevLastDynamicFrame = lastDynamicFrameField?.GetValue(null);

            var enabledField = nativeInputType?.GetField("Enabled", AnyStatic);
            var resetMethod = nativeInputType?.GetMethod("ResetForDomainReload", AnyStatic);
            var runtimeInitMethod = inputSystemType.GetMethod("RuntimeInitialize", AnyStatic);
            bool hasUnboundNative = enabledField != null && managerField != null && inputManagerType != null;
            bool prevNativeEnabled = hasUnboundNative && (bool)enabledField.GetValue(null);

            try
            {
                if (hasUnboundNative)
                {
                    if (isAndroidField != null) isAndroidField.SetValue(null, true);
                    resetMethod?.Invoke(null, null);
                    enabledField.SetValue(null, true);
                    keyboardSetter?.Invoke(null, new object[] { null });
                    mouseSetter?.Invoke(null, new object[] { null });
                    pointerSetter?.Invoke(null, new object[] { null });

                    var freshManager = Activator.CreateInstance(inputManagerType, nonPublic: true);
                    managerField.SetValue(null, freshManager);
                    inputManagerType.GetMethod("Initialize", AnyInstance).Invoke(freshManager, null);
                }

                if (hasUnboundNative || Keyboard.current != null)
                {
                    Assert.IsNotNull(Keyboard.current,
                        "Keyboard.current must be discovered during InputManager.Initialize() before first player-loop update.");
                    foreach (var (keyName, expectedKey) in new[]
                    {
                        ("F1", Key.F1),
                        ("F2", Key.F2),
                        ("F3", Key.F3),
                        ("F4", Key.F4),
                    })
                    {
                        var ctrl = Keyboard.current[keyName] as Controls.KeyControl;
                        Assert.IsNotNull(ctrl, $"Expected Keyboard.current[\"{keyName}\"] to return a KeyControl.");
                        Assert.AreEqual(expectedKey, ctrl.keyCode);

                        Key matched = Key.None;
                        for (int i = 0; i < Keyboard.current.allKeys.Count; i++)
                        {
                            if (Keyboard.current.allKeys[i] == ctrl)
                            {
                                matched = (Key)(i + 1);
                                break;
                            }
                        }
                        Assert.AreEqual(expectedKey, matched);
                    }
                }

                // Verify:
                // 1) Accessing non-manager static members (e.g. InputSystem.version / remoting) does NOT prematurely
                //    initialize s_Manager, and fresh BeforeSceneLoad with NativeInput.Enabled == false runs Initialize()
                //    once without a redundant second native update.
                // 2) Early InputSystem initialization (even after registering a virtual device) while NativeInput.Enabled
                //    is false still discovers native devices once RuntimeInitialize runs with NativeInput.Enabled == true.
                if (hasUnboundNative && runtimeInitMethod != null)
                {
                    resetMethod?.Invoke(null, null);
                    enabledField.SetValue(null, false);
                    keyboardSetter?.Invoke(null, new object[] { null });
                    mouseSetter?.Invoke(null, new object[] { null });
                    pointerSetter?.Invoke(null, new object[] { null });
                    managerField.SetValue(null, null);

                    Assert.IsNotNull(InputSystem.version);
                    Assert.IsNull(InputSystem.remoting);
                    Assert.IsNull(managerField.GetValue(null),
                        "Reading InputSystem.version / remoting must not prematurely initialize s_Manager before BeforeSceneLoad.");

                    uint updatesBeforeFreshBoot = updateCountField != null ? (uint)updateCountField.GetValue(null) : 0u;
                    runtimeInitMethod.Invoke(null, null);
                    Assert.IsNotNull(managerField.GetValue(null), "RuntimeInitialize must initialize s_Manager on fresh boot.");
                    if (updateCountField != null)
                        Assert.AreEqual(updatesBeforeFreshBoot + 1u, (uint)updateCountField.GetValue(null),
                            "RuntimeInitialize must run exactly one native discovery update on fresh boot (no redundant second update).");

                    // Register a virtual device early while NativeInput.Enabled is false (s_Manager already initialized).
                    var virtualGamepad = InputSystem.AddDevice<Gamepad>();
                    Assert.IsNotNull(virtualGamepad);
                    Assert.IsNull(Keyboard.current, "No native keyboard should be discovered while NativeInput.Enabled is false.");

                    enabledField.SetValue(null, true);
                    runtimeInitMethod.Invoke(null, null);
                    Assert.IsNotNull(Keyboard.current,
                        "RuntimeInitialize (BeforeSceneLoad) must discover native devices once NativeInput.Enabled is true even if virtual devices exist.");
                    Assert.IsNotNull(Keyboard.current["F1"] as Controls.KeyControl);
                }
            }
            finally
            {
                if (hasUnboundNative)
                {
                    if (isAndroidField != null) isAndroidField.SetValue(null, prevAndroid);
                    enabledField.SetValue(null, prevNativeEnabled);
                    resetMethod?.Invoke(null, null);
                    managerField.SetValue(null, prevManager);
                    if (updateCountField != null) updateCountField.SetValue(null, prevUpdateCount);
                    if (dynamicUpdateCountField != null) dynamicUpdateCountField.SetValue(null, prevDynamicUpdateCount);
                    if (lastDynamicFrameField != null) lastDynamicFrameField.SetValue(null, prevLastDynamicFrame);
                    onShouldRunField?.SetValue(null, prevShouldRun);
                    onBeforeField?.SetValue(null, prevBefore);
                    onUpdateField?.SetValue(null, prevUpdate);
                    onDiscoveredProp?.SetValue(null, prevDiscovered);
                    keyboardSetter?.Invoke(null, new object[] { prevKeyboard });
                    mouseSetter?.Invoke(null, new object[] { prevMouse });
                    pointerSetter?.Invoke(null, new object[] { prevPointer });
                    gamepadSetter?.Invoke(null, new object[] { prevGamepad });
                }
            }
        }

        [Test]
        public void NameAndParametersParseMultipleHandlesCommaAndSemicolonChainedProcessors()
        {
            var commaList = new List<UnityEngine.InputSystem.Utilities.NameAndParameters>(
                UnityEngine.InputSystem.Utilities.NameAndParameters.ParseMultiple(
                    "DeltaTimeScale,ScaleVector2(x=0.1,y=0.2),InvertVector2(invertX=false,invertY=true)"));
            Assert.AreEqual(3, commaList.Count);
            Assert.AreEqual("DeltaTimeScale", commaList[0].name);
            Assert.AreEqual(0, commaList[0].parameters.Count);
            Assert.AreEqual("ScaleVector2", commaList[1].name);
            Assert.AreEqual(2, commaList[1].parameters.Count);
            Assert.AreEqual("x", commaList[1].parameters[0].name);
            Assert.AreEqual("y", commaList[1].parameters[1].name);
            Assert.AreEqual("InvertVector2", commaList[2].name);
            Assert.AreEqual(2, commaList[2].parameters.Count);

            var semiList = new List<UnityEngine.InputSystem.Utilities.NameAndParameters>(
                UnityEngine.InputSystem.Utilities.NameAndParameters.ParseMultiple(
                    "InvertVector2;ScaleVector2(x=2,y=3)"));
            Assert.AreEqual(2, semiList.Count);
            Assert.AreEqual("InvertVector2", semiList[0].name);
            Assert.AreEqual("ScaleVector2", semiList[1].name);

            // End-to-end: InputAction applies chained comma-separated processors on live input.
            var mouse = InputSystem.AddDevice<Mouse>();
            var action = new InputAction("Look", InputActionType.Value, "<Mouse>/delta",
                processors: "InvertVector2(invertX=true,invertY=false),ScaleVector2(x=0.5,y=2)");
            try
            {
                action.Enable();
                InputState.Change(mouse.delta, new Vector2(10f, 4f));
                Vector2 processed = action.ReadValue<Vector2>();
                Assert.AreEqual(-5f, processed.x, 1e-4f);
                Assert.AreEqual(8f, processed.y, 1e-4f);
            }
            finally
            {
                action.Disable();
                action.Dispose();
                InputSystem.RemoveDevice(mouse);
            }
        }
    }
}
