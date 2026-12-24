// Clean-room Unbound Input System implementation.
#pragma warning disable CS0108, CS0114, CS0169, CS0414, CS0618, CS0649, CS0660, CS0661, CS1591
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using Unity.Collections;
using Unity.Collections.LowLevel.Unsafe;
using UnityEngine.InputSystem.Utilities;

namespace UnityEngine.InputSystem.LowLevel
{
    [Serializable]
    public sealed unsafe partial class InputEventTrace : IEnumerable<InputEventPtr>, IDisposable
    {
        private const long kDefaultBufferSize = 1024L * 1024L;
        private const uint kFileMagic = 0x52544549u; // "IETR"
        private const int kFileVersion = 1;

        [SerializeField]
        internal int m_DeviceId;
        [SerializeField]
        internal long m_EventBufferSize;
        [SerializeField]
        internal long m_MaxEventBufferSize;
        [SerializeField]
        internal long m_GrowIncrementSize;
        [SerializeField]
        internal long m_EventCount;
        [SerializeField]
        internal long m_EventSizeInBytes;
        [SerializeField]
        internal ulong m_EventBufferStorage;
        [SerializeField]
        internal ulong m_EventBufferHeadStorage;
        [SerializeField]
        internal ulong m_EventBufferTailStorage;
        [SerializeField]
        internal bool m_HasWrapped;
        [SerializeField]
        internal bool m_RecordFrameMarkers;
        [SerializeField]
        internal DeviceInfo[] m_DeviceInfos;

        [NonSerialized] private bool m_Enabled;
        [NonSerialized] private Action<InputEventPtr> m_OnEvent;
        [NonSerialized] private Func<InputEventPtr, InputDevice, bool> m_OnFilterEvent;
        [NonSerialized] private readonly Action<InputEventPtr, InputDevice> m_EventListenerDelegate;
        [NonSerialized] private readonly Action m_BeforeUpdateDelegate;

        private byte* m_EventBuffer
        {
            get => (byte*)m_EventBufferStorage;
            set => m_EventBufferStorage = (ulong)value;
        }

        private byte* m_EventBufferHead
        {
            get => (byte*)m_EventBufferHeadStorage;
            set => m_EventBufferHeadStorage = (ulong)value;
        }

        private byte* m_EventBufferTail
        {
            get => (byte*)m_EventBufferTailStorage;
            set => m_EventBufferTailStorage = (ulong)value;
        }

        public event Action<InputEventPtr> onEvent
        {
            add => m_OnEvent += value;
            remove => m_OnEvent -= value;
        }

        public static FourCC FrameMarkerEvent => new FourCC('F', 'R', 'M', 'E');

        public long allocatedSizeInBytes => m_EventBuffer != null ? m_EventBufferSize : 0L;

        public int deviceId
        {
            get => m_DeviceId;
            set => m_DeviceId = value;
        }

        public ReadOnlyArray<DeviceInfo> deviceInfos =>
            m_DeviceInfos != null ? new ReadOnlyArray<DeviceInfo>(m_DeviceInfos) : default;

        public bool enabled => m_Enabled;
        public long eventCount => m_EventCount;
        public long maxSizeInBytes => m_MaxEventBufferSize;

        public Func<InputEventPtr, InputDevice, bool> onFilterEvent
        {
            get => m_OnFilterEvent;
            set => m_OnFilterEvent = value;
        }

        public bool recordFrameMarkers
        {
            get => m_RecordFrameMarkers;
            set
            {
                if (m_RecordFrameMarkers == value)
                    return;
                m_RecordFrameMarkers = value;
                if (m_Enabled)
                {
                    if (value)
                        InputSystem.onBeforeUpdate += m_BeforeUpdateDelegate;
                    else
                        InputSystem.onBeforeUpdate -= m_BeforeUpdateDelegate;
                }
            }
        }

        public long totalEventSizeInBytes => m_EventSizeInBytes;

        public InputEventTrace(
            long bufferSizeInBytes = 1048576L,
            bool growBuffer = false,
            long maxBufferSizeInBytes = -1L,
            long growIncrementSizeInBytes = -1L)
        {
            if (bufferSizeInBytes <= 0)
                bufferSizeInBytes = kDefaultBufferSize;

            m_DeviceId = InputDevice.InvalidDeviceId;
            m_EventBufferSize = bufferSizeInBytes;
            if (growBuffer)
            {
                m_MaxEventBufferSize = maxBufferSizeInBytes >= 0 ? Math.Max(maxBufferSizeInBytes, bufferSizeInBytes) : long.MaxValue;
                m_GrowIncrementSize = growIncrementSizeInBytes > 0 ? growIncrementSizeInBytes : kDefaultBufferSize;
            }
            else
            {
                m_MaxEventBufferSize = bufferSizeInBytes;
                m_GrowIncrementSize = 0L;
            }

            m_EventListenerDelegate = OnInputEvent;
            m_BeforeUpdateDelegate = OnBeforeUpdate;
        }

        public InputEventTrace(
            InputDevice device,
            long bufferSizeInBytes = 1048576L,
            bool growBuffer = false,
            long maxBufferSizeInBytes = -1L,
            long growIncrementSizeInBytes = -1L)
            : this(bufferSizeInBytes, growBuffer, maxBufferSizeInBytes, growIncrementSizeInBytes)
        {
            if (device == null)
                throw new ArgumentNullException(nameof(device));
            m_DeviceId = device.deviceId;
        }

        ~InputEventTrace()
        {
            ReleaseBuffer();
        }

        public void Enable()
        {
            if (m_Enabled)
                return;
            if (m_EventBuffer == null)
                Allocate();

            m_Enabled = true;
            InputSystem.onEvent += m_EventListenerDelegate;
            if (m_RecordFrameMarkers)
                InputSystem.onBeforeUpdate += m_BeforeUpdateDelegate;
        }

        public void Disable()
        {
            if (!m_Enabled)
                return;
            m_Enabled = false;
            InputSystem.onEvent -= m_EventListenerDelegate;
            InputSystem.onBeforeUpdate -= m_BeforeUpdateDelegate;
        }

        public void Clear()
        {
            m_EventBufferHead = m_EventBuffer;
            m_EventBufferTail = m_EventBuffer;
            m_EventCount = 0;
            m_EventSizeInBytes = 0;
            m_HasWrapped = false;
            m_DeviceInfos = null;
        }

        public void Dispose()
        {
            Disable();
            ReleaseBuffer();
            m_DeviceInfos = null;
            GC.SuppressFinalize(this);
        }

        private void Allocate()
        {
            if (m_EventBufferSize <= 0)
                m_EventBufferSize = kDefaultBufferSize;
            m_EventBuffer = (byte*)UnsafeUtility.Malloc(m_EventBufferSize, 4, Allocator.Persistent);
            m_EventBufferHead = m_EventBuffer;
            m_EventBufferTail = m_EventBuffer;
            m_EventCount = 0;
            m_EventSizeInBytes = 0;
            m_HasWrapped = false;
        }

        private void ReleaseBuffer()
        {
            if (m_EventBuffer != null)
            {
                UnsafeUtility.Free(m_EventBuffer, Allocator.Persistent);
                m_EventBuffer = null;
                m_EventBufferHead = null;
                m_EventBufferTail = null;
            }
            m_EventCount = 0;
            m_EventSizeInBytes = 0;
            m_HasWrapped = false;
        }

        private void OnBeforeUpdate()
        {
            if (!m_Enabled || !m_RecordFrameMarkers)
                return;
            InputEvent marker = new InputEvent(FrameMarkerEvent, 20, InputDevice.InvalidDeviceId, InputState.currentTime);
            AppendEvent(new InputEventPtr(&marker), null);
        }

        private void OnInputEvent(InputEventPtr eventPtr, InputDevice device)
        {
            if (!m_Enabled || !eventPtr.valid)
                return;
            if (m_DeviceId != InputDevice.InvalidDeviceId && eventPtr.deviceId != m_DeviceId)
                return;
            if (m_OnFilterEvent != null && !m_OnFilterEvent(eventPtr, device))
                return;
            AppendEvent(eventPtr, device);
        }

        internal void AppendEvent(InputEventPtr eventPtr, InputDevice device, bool notify = true)
        {
            if (!eventPtr.valid || eventPtr.sizeInBytes < 20)
                return;

            if (m_EventBuffer == null)
                Allocate();

            uint rawSize = eventPtr.sizeInBytes;
            uint alignedSize = InputEvent.AlignSizeInBytes(rawSize);

            if (alignedSize > m_EventBufferSize)
            {
                if (m_EventBufferSize < m_MaxEventBufferSize)
                {
                    long target = Math.Min(m_MaxEventBufferSize, Math.Max(m_EventBufferSize + m_GrowIncrementSize, (long)alignedSize));
                    if (!Resize(target))
                        return;
                }
                if (alignedSize > m_EventBufferSize)
                    return;
            }

            byte* buf = m_EventBuffer;
            byte* end = buf + m_EventBufferSize;
            byte* head = m_EventBufferHead;
            byte* tail = m_EventBufferTail;

            if (tail + alignedSize > end)
            {
                // Try growing before wrapping.
                if (m_EventBufferSize < m_MaxEventBufferSize)
                {
                    long increment = m_GrowIncrementSize > 0 ? m_GrowIncrementSize : kDefaultBufferSize;
                    long desired = m_EventBufferSize + Math.Max(increment, (long)alignedSize);
                    if (desired < m_EventBufferSize) // overflow guard
                        desired = m_MaxEventBufferSize;
                    long newSize = Math.Min(m_MaxEventBufferSize, desired);
                    if (newSize > m_EventBufferSize && Resize(newSize))
                    {
                        buf = m_EventBuffer;
                        end = buf + m_EventBufferSize;
                        head = m_EventBufferHead;
                        tail = m_EventBufferTail;
                    }
                }
            }

            if (tail + alignedSize > end)
            {
                // Ring buffer wrap-around.
                if (m_HasWrapped)
                {
                    // Evict remaining events from [head, wrapEnd).
                    while (m_EventCount > 0 && head >= tail)
                    {
                        uint sz = InputEvent.AlignSizeInBytes(((InputEvent*)head)->sizeInBytes);
                        head += sz;
                        m_EventCount--;
                        m_EventSizeInBytes -= sz;
                        if (m_EventCount > 0 && (head >= end || (end - head) < 20 || *(uint*)head == 0u))
                        {
                            head = buf;
                            m_HasWrapped = false;
                            break;
                        }
                    }
                }

                if (end - tail >= 4)
                    *(uint*)tail = 0u;

                // Evict any events at head that overlap [buf, buf + alignedSize).
                while (m_EventCount > 0 && head < buf + alignedSize)
                {
                    uint sz = InputEvent.AlignSizeInBytes(((InputEvent*)head)->sizeInBytes);
                    head += sz;
                    m_EventCount--;
                    m_EventSizeInBytes -= sz;
                }

                if (m_EventCount == 0)
                {
                    head = buf;
                    tail = buf;
                    m_HasWrapped = false;
                }
                else
                {
                    tail = buf;
                    m_HasWrapped = true;
                }
            }
            else if (m_HasWrapped)
            {
                // Evict events at head overlapping [tail, tail + alignedSize).
                while (m_EventCount > 0 && head >= tail && head < tail + alignedSize)
                {
                    uint sz = InputEvent.AlignSizeInBytes(((InputEvent*)head)->sizeInBytes);
                    head += sz;
                    m_EventCount--;
                    m_EventSizeInBytes -= sz;
                    if (m_EventCount > 0 && (head >= end || (end - head) < 20 || *(uint*)head == 0u))
                    {
                        head = buf;
                        m_HasWrapped = false;
                        break;
                    }
                }
                if (m_EventCount == 0)
                {
                    head = buf;
                    tail = buf;
                    m_HasWrapped = false;
                }
            }

            byte* dst = tail;
            UnsafeUtility.MemCpy(dst, eventPtr.data, rawSize);
            if (alignedSize > rawSize)
                UnsafeUtility.MemClear(dst + rawSize, alignedSize - rawSize);

            tail += alignedSize;
            m_EventCount++;
            m_EventSizeInBytes += alignedSize;
            m_EventBufferHead = head;
            m_EventBufferTail = tail;

            if (device != null)
                RecordDeviceInfo(device);

            if (notify)
                m_OnEvent?.Invoke(new InputEventPtr((InputEvent*)dst));
        }

        private void RecordDeviceInfo(InputDevice device)
        {
            int id = device.deviceId;
            if (m_DeviceInfos != null)
            {
                for (int i = 0; i < m_DeviceInfos.Length; i++)
                {
                    if (m_DeviceInfos[i].m_DeviceId == id)
                        return;
                }
            }

            var info = new DeviceInfo
            {
                m_DeviceId = id,
                m_Layout = device.layout,
                m_StateFormat = device.stateBlock.format,
                m_StateSizeInBytes = (int)device.stateBlock.alignedSizeInBytes,
                m_FullLayoutJson = null,
            };

            if (m_DeviceInfos == null)
            {
                m_DeviceInfos = new[] { info };
            }
            else
            {
                var next = new DeviceInfo[m_DeviceInfos.Length + 1];
                Array.Copy(m_DeviceInfos, next, m_DeviceInfos.Length);
                next[m_DeviceInfos.Length] = info;
                m_DeviceInfos = next;
            }
        }

        public bool GetNextEvent(ref InputEventPtr current)
        {
            if (m_EventBuffer == null || m_EventCount == 0)
            {
                current = default;
                return false;
            }

            byte* buf = m_EventBuffer;
            byte* end = buf + m_EventBufferSize;
            byte* head = m_EventBufferHead;
            byte* tail = m_EventBufferTail;

            if (!current.valid)
            {
                current = new InputEventPtr((InputEvent*)head);
                return true;
            }

            byte* cur = (byte*)current.data;
            if (cur < buf || cur >= end)
            {
                current = default;
                return false;
            }

            uint alignedSize = InputEvent.AlignSizeInBytes(current.sizeInBytes);
            if (alignedSize < 20)
            {
                current = default;
                return false;
            }

            byte* next = cur + alignedSize;
            if (!m_HasWrapped)
            {
                if (next >= tail || next < head)
                {
                    current = default;
                    return false;
                }
                current = new InputEventPtr((InputEvent*)next);
                return true;
            }

            if (next == tail)
            {
                current = default;
                return false;
            }

            if (next >= end || (end - next) < 20 || *(uint*)next == 0u)
            {
                next = buf;
                if (next == tail)
                {
                    current = default;
                    return false;
                }
            }

            current = new InputEventPtr((InputEvent*)next);
            return true;
        }

        public bool Resize(long newBufferSize, long newMaxBufferSize = -1L)
        {
            if (newBufferSize <= 0)
                return false;

            if (newMaxBufferSize >= 0)
                m_MaxEventBufferSize = Math.Max(newMaxBufferSize, newBufferSize);
            else if (newBufferSize > m_MaxEventBufferSize)
                m_MaxEventBufferSize = newBufferSize;

            if (m_EventBuffer == null)
            {
                m_EventBufferSize = newBufferSize;
                return true;
            }

            byte* newBuf = (byte*)UnsafeUtility.Malloc(newBufferSize, 4, Allocator.Persistent);
            byte* writePtr = newBuf;
            long newCount = 0;
            long newTotalSize = 0;

            // If shrinking below existing total size, skip oldest events so newest fit.
            long bytesToSkip = m_EventSizeInBytes > newBufferSize ? m_EventSizeInBytes - newBufferSize : 0;
            InputEventPtr cur = default;
            while (GetNextEvent(ref cur))
            {
                uint rawSize = cur.sizeInBytes;
                uint alignedSize = InputEvent.AlignSizeInBytes(rawSize);
                if (bytesToSkip > 0)
                {
                    bytesToSkip -= alignedSize;
                    continue;
                }
                if (newTotalSize + alignedSize > newBufferSize)
                    break;

                UnsafeUtility.MemCpy(writePtr, cur.data, rawSize);
                if (alignedSize > rawSize)
                    UnsafeUtility.MemClear(writePtr + rawSize, alignedSize - rawSize);
                writePtr += alignedSize;
                newCount++;
                newTotalSize += alignedSize;
            }

            UnsafeUtility.Free(m_EventBuffer, Allocator.Persistent);
            m_EventBuffer = newBuf;
            m_EventBufferSize = newBufferSize;
            m_EventBufferHead = newBuf;
            m_EventBufferTail = writePtr;
            m_EventCount = newCount;
            m_EventSizeInBytes = newTotalSize;
            m_HasWrapped = false;
            return true;
        }

        public void WriteTo(string filePath)
        {
            if (string.IsNullOrEmpty(filePath))
                throw new ArgumentNullException(nameof(filePath));
            using (var stream = File.Create(filePath))
                WriteTo(stream);
        }

        public void WriteTo(Stream stream)
        {
            if (stream == null)
                throw new ArgumentNullException(nameof(stream));
            if (!stream.CanWrite)
                throw new ArgumentException("Stream is not writable.", nameof(stream));

            using (var writer = new BinaryWriter(stream, Encoding.UTF8, leaveOpen: true))
            {
                writer.Write(kFileMagic);
                writer.Write(kFileVersion);
                writer.Write(m_DeviceId);
                writer.Write(m_RecordFrameMarkers);
                writer.Write(m_EventCount);
                writer.Write(m_EventSizeInBytes);

                byte[] scratch = m_EventCount > 0 ? new byte[256] : Array.Empty<byte>();
                InputEventPtr cur = default;
                while (GetNextEvent(ref cur))
                {
                    int rawSize = (int)cur.sizeInBytes;
                    if (rawSize > scratch.Length)
                        scratch = new byte[rawSize];
                    fixed (byte* dst = scratch)
                        UnsafeUtility.MemCpy(dst, cur.data, rawSize);
                    writer.Write(rawSize);
                    writer.Write(scratch, 0, rawSize);
                }

                int devCount = m_DeviceInfos != null ? m_DeviceInfos.Length : 0;
                writer.Write(devCount);
                for (int i = 0; i < devCount; i++)
                {
                    var info = m_DeviceInfos[i];
                    writer.Write(info.m_DeviceId);
                    writer.Write(info.m_Layout ?? string.Empty);
                    writer.Write((int)info.m_StateFormat);
                    writer.Write(info.m_StateSizeInBytes);
                    writer.Write(info.m_FullLayoutJson ?? string.Empty);
                }
            }
        }

        public void ReadFrom(string filePath)
        {
            if (string.IsNullOrEmpty(filePath))
                throw new ArgumentNullException(nameof(filePath));
            using (var stream = File.OpenRead(filePath))
                ReadFrom(stream);
        }

        public void ReadFrom(Stream stream)
        {
            if (stream == null)
                throw new ArgumentNullException(nameof(stream));
            if (!stream.CanRead)
                throw new ArgumentException("Stream is not readable.", nameof(stream));

            using (var reader = new BinaryReader(stream, Encoding.UTF8, leaveOpen: true))
            {
                uint magic = reader.ReadUInt32();
                if (magic != kFileMagic)
                    throw new IOException("Stream does not contain a valid InputEventTrace header.");
                int version = reader.ReadInt32();
                if (version != kFileVersion)
                    throw new IOException($"Unsupported InputEventTrace version {version}.");

                m_DeviceId = reader.ReadInt32();
                recordFrameMarkers = reader.ReadBoolean();
                long count = reader.ReadInt64();
                long totalSize = reader.ReadInt64();
                if (count < 0 || totalSize < 0)
                    throw new IOException("Corrupt InputEventTrace header.");

                Clear();
                if (totalSize > m_EventBufferSize)
                {
                    long reqSize = Math.Max(totalSize, kDefaultBufferSize);
                    if (m_MaxEventBufferSize < reqSize)
                        m_MaxEventBufferSize = reqSize;
                    Resize(reqSize, m_MaxEventBufferSize);
                }
                if (m_EventBuffer == null)
                    Allocate();

                byte[] scratch = count > 0 ? new byte[256] : Array.Empty<byte>();
                for (long i = 0; i < count; i++)
                {
                    int rawSize = reader.ReadInt32();
                    if (rawSize < 20 || rawSize > ushort.MaxValue)
                        throw new IOException($"Invalid event size {rawSize} in InputEventTrace.");
                    if (rawSize > scratch.Length)
                        scratch = new byte[rawSize];
                    int totalRead = 0;
                    while (totalRead < rawSize)
                    {
                        int n = reader.Read(scratch, totalRead, rawSize - totalRead);
                        if (n <= 0)
                            throw new EndOfStreamException("Unexpected end of stream while reading InputEventTrace event.");
                        totalRead += n;
                    }
                    fixed (byte* ptr = scratch)
                    {
                        var ev = (InputEvent*)ptr;
                        if (ev->sizeInBytes != (uint)rawSize)
                            throw new IOException($"Corrupt InputEventTrace event: payload size {rawSize} does not match header sizeInBytes {ev->sizeInBytes}.");
                        AppendEvent(new InputEventPtr(ev), null, notify: false);
                    }
                }

                int devCount = reader.ReadInt32();
                if (devCount > 0)
                {
                    var infos = new DeviceInfo[devCount];
                    for (int i = 0; i < devCount; i++)
                    {
                        infos[i] = new DeviceInfo
                        {
                            m_DeviceId = reader.ReadInt32(),
                            m_Layout = reader.ReadString(),
                            m_StateFormat = new FourCC(reader.ReadInt32()),
                            m_StateSizeInBytes = reader.ReadInt32(),
                            m_FullLayoutJson = reader.ReadString(),
                        };
                    }
                    m_DeviceInfos = infos;
                }
                else
                {
                    m_DeviceInfos = null;
                }
            }
        }

        public static InputEventTrace LoadFrom(string filePath)
        {
            if (string.IsNullOrEmpty(filePath))
                throw new ArgumentNullException(nameof(filePath));
            using (var stream = File.OpenRead(filePath))
                return LoadFrom(stream);
        }

        public static InputEventTrace LoadFrom(Stream stream)
        {
            if (stream == null)
                throw new ArgumentNullException(nameof(stream));
            var trace = new InputEventTrace();
            try
            {
                trace.ReadFrom(stream);
                return trace;
            }
            catch
            {
                trace.Dispose();
                throw;
            }
        }

        public ReplayController Replay()
        {
            Disable();
            return new ReplayController(this);
        }

        public IEnumerator<InputEventPtr> GetEnumerator()
        {
            return new Enumerator(this);
        }

        IEnumerator IEnumerable.GetEnumerator()
        {
            return GetEnumerator();
        }

        private struct Enumerator : IEnumerator<InputEventPtr>
        {
            private readonly InputEventTrace m_Owner;
            private InputEventPtr m_Current;

            public Enumerator(InputEventTrace owner)
            {
                m_Owner = owner;
                m_Current = default;
            }

            public InputEventPtr Current => m_Current;
            object IEnumerator.Current => m_Current;

            public bool MoveNext()
            {
                if (m_Owner == null)
                    return false;
                return m_Owner.GetNextEvent(ref m_Current);
            }

            public void Reset()
            {
                m_Current = default;
            }

            public void Dispose()
            {
                m_Current = default;
            }
        }

        [Serializable]
        public unsafe partial struct DeviceInfo
        {
            [SerializeField]
            internal int m_DeviceId;
            [SerializeField]
            internal string m_Layout;
            [SerializeField]
            internal FourCC m_StateFormat;
            [SerializeField]
            internal int m_StateSizeInBytes;
            [SerializeField]
            internal string m_FullLayoutJson;

            public int deviceId
            {
                get => m_DeviceId;
                set => m_DeviceId = value;
            }

            public string layout
            {
                get => m_Layout;
                set => m_Layout = value;
            }

            public FourCC stateFormat
            {
                get => m_StateFormat;
                set => m_StateFormat = value;
            }

            public int stateSizeInBytes
            {
                get => m_StateSizeInBytes;
                set => m_StateSizeInBytes = value;
            }
        }

        public unsafe partial class ReplayController : IDisposable
        {
            private readonly InputEventTrace m_EventTrace;
            private InputEventPtr m_CurrentEvent;
            private int m_Position;
            private bool m_Finished;
            private bool m_Paused;
            private bool m_CreateNewDevices;
            private Dictionary<int, int> m_DeviceIDMappings;
            private List<InputDevice> m_CreatedDevices;
            private Action<InputEventPtr> m_OnEvent;
            private Action m_OnFinished;
            private Action m_UpdateHook;
            private bool m_TimedPlayback;
            private double m_StartTimeAsPerFirstEvent;
            private double m_StartTimeAsPerRuntime;
            private bool m_HasPendingTimedEvent;

            internal ReplayController(InputEventTrace trace)
            {
                m_EventTrace = trace ?? throw new ArgumentNullException(nameof(trace));
            }

            public InputEventTrace trace => m_EventTrace;
            public bool finished => m_Finished;
            public bool paused { get => m_Paused; set => m_Paused = value; }
            public int position => m_Position;

            public IEnumerable<InputDevice> createdDevices =>
                m_CreatedDevices != null ? (IEnumerable<InputDevice>)m_CreatedDevices : Array.Empty<InputDevice>();

            public ReplayController WithDeviceMappedFromTo(InputDevice recordedDevice, InputDevice playbackDevice)
            {
                if (recordedDevice == null)
                    throw new ArgumentNullException(nameof(recordedDevice));
                if (playbackDevice == null)
                    throw new ArgumentNullException(nameof(playbackDevice));
                return WithDeviceMappedFromTo(recordedDevice.deviceId, playbackDevice.deviceId);
            }

            public ReplayController WithDeviceMappedFromTo(int recordedDeviceId, int playbackDeviceId)
            {
                if (m_DeviceIDMappings == null)
                    m_DeviceIDMappings = new Dictionary<int, int>(4);
                m_DeviceIDMappings[recordedDeviceId] = playbackDeviceId;
                return this;
            }

            public ReplayController WithAllDevicesMappedToNewInstances()
            {
                m_CreateNewDevices = true;
                var infos = m_EventTrace.deviceInfos;
                for (int i = 0; i < infos.Count; i++)
                {
                    var info = infos[i];
                    if (string.IsNullOrEmpty(info.layout))
                        continue;
                    if (m_DeviceIDMappings != null && m_DeviceIDMappings.ContainsKey(info.deviceId))
                        continue;
                    var created = InputSystem.AddDevice(info.layout);
                    if (created != null)
                    {
                        if (m_CreatedDevices == null)
                            m_CreatedDevices = new List<InputDevice>(4);
                        m_CreatedDevices.Add(created);
                        WithDeviceMappedFromTo(info.deviceId, created.deviceId);
                    }
                }
                return this;
            }

            public ReplayController OnFinished(Action action)
            {
                m_OnFinished = action;
                return this;
            }

            public ReplayController OnEvent(Action<InputEventPtr> action)
            {
                m_OnEvent = action;
                return this;
            }

            public ReplayController PlayOneEvent()
            {
                if (m_Finished)
                    return this;

                if (!MoveNext(skipFrameEvents: true, out var eventPtr))
                {
                    Finished();
                    return this;
                }

                QueueEvent(eventPtr);
                return this;
            }

            public ReplayController Rewind()
            {
                UnhookUpdate();
                m_CurrentEvent = default;
                m_Position = 0;
                m_Finished = false;
                m_HasPendingTimedEvent = false;
                m_HavePendingFrameEvent = false;
                return this;
            }

            public ReplayController PlayAllFramesOneByOne()
            {
                UnhookUpdate();
                m_TimedPlayback = false;
                m_UpdateHook = OnBeginFrameOneByOne;
                InputSystem.onBeforeUpdate += m_UpdateHook;
                return this;
            }

            public ReplayController PlayAllEvents()
            {
                UnhookUpdate();
                while (!m_Finished)
                {
                    if (!MoveNext(skipFrameEvents: true, out var eventPtr))
                    {
                        Finished();
                        break;
                    }
                    QueueEvent(eventPtr);
                }
                return this;
            }

            public ReplayController PlayAllEventsAccordingToTimestamps()
            {
                UnhookUpdate();
                m_TimedPlayback = true;
                m_HasPendingTimedEvent = false;
                m_StartTimeAsPerFirstEvent = -1.0;
                m_StartTimeAsPerRuntime = InputState.currentTime;
                m_UpdateHook = OnBeginFrameTimed;
                InputSystem.onBeforeUpdate += m_UpdateHook;
                return this;
            }

            private bool m_HavePendingFrameEvent;

            private void OnBeginFrameOneByOne()
            {
                if (m_Paused || m_Finished)
                    return;

                // Replay one frame per update: if a previous update stopped at a FrameMarkerEvent
                // we resume from the next event; each FrameMarkerEvent ends the current frame
                // (preserving empty frames between consecutive frame markers).
                bool seenFrameStart = m_HavePendingFrameEvent;
                m_HavePendingFrameEvent = false;
                while (m_EventTrace.GetNextEvent(ref m_CurrentEvent))
                {
                    m_Position++;
                    if (m_CurrentEvent.type == FrameMarkerEvent)
                    {
                        if (seenFrameStart)
                        {
                            m_HavePendingFrameEvent = true;
                            return;
                        }
                        seenFrameStart = true;
                        continue;
                    }
                    seenFrameStart = true;
                    QueueEvent(m_CurrentEvent);
                }

                Finished();
            }

            private void OnBeginFrameTimed()
            {
                if (m_Paused || m_Finished)
                    return;

                double now = InputState.currentTime;
                while (true)
                {
                    if (!m_HasPendingTimedEvent)
                    {
                        if (!MoveNext(skipFrameEvents: true, out _))
                        {
                            Finished();
                            return;
                        }
                        if (m_StartTimeAsPerFirstEvent < 0.0)
                        {
                            m_StartTimeAsPerFirstEvent = m_CurrentEvent.time;
                            m_StartTimeAsPerRuntime = now;
                        }
                        m_HasPendingTimedEvent = true;
                    }

                    double offset = m_CurrentEvent.time - m_StartTimeAsPerFirstEvent;
                    if (now - m_StartTimeAsPerRuntime < offset)
                        return;

                    m_HasPendingTimedEvent = false;
                    QueueEvent(m_CurrentEvent);
                }
            }

            private bool MoveNext(bool skipFrameEvents, out InputEventPtr eventPtr)
            {
                while (m_EventTrace.GetNextEvent(ref m_CurrentEvent))
                {
                    m_Position++;
                    if (skipFrameEvents && m_CurrentEvent.type == FrameMarkerEvent)
                        continue;
                    eventPtr = m_CurrentEvent;
                    return true;
                }
                eventPtr = default;
                return false;
            }

            private void QueueEvent(InputEventPtr eventPtr)
            {
                int origDeviceId = eventPtr.deviceId;
                int mappedDeviceId = origDeviceId;
                if (m_DeviceIDMappings != null && m_DeviceIDMappings.TryGetValue(origDeviceId, out int targetId))
                    mappedDeviceId = targetId;

                if (mappedDeviceId == origDeviceId)
                {
                    m_OnEvent?.Invoke(eventPtr);
                    InputSystem.QueueEvent(eventPtr);
                    return;
                }

                // Remap deviceId in a temporary copy so the recorded trace buffer is never mutated.
                int sz = (int)eventPtr.sizeInBytes;
                if (sz <= 1024)
                {
                    byte* stackCopy = stackalloc byte[sz];
                    UnsafeUtility.MemCpy(stackCopy, eventPtr.data, sz);
                    var copyPtr = new InputEventPtr((InputEvent*)stackCopy);
                    copyPtr.deviceId = mappedDeviceId;
                    m_OnEvent?.Invoke(copyPtr);
                    InputSystem.QueueEvent(copyPtr);
                }
                else
                {
                    byte* heapCopy = (byte*)UnsafeUtility.Malloc(sz, 4, Allocator.Temp);
                    try
                    {
                        UnsafeUtility.MemCpy(heapCopy, eventPtr.data, sz);
                        var copyPtr = new InputEventPtr((InputEvent*)heapCopy);
                        copyPtr.deviceId = mappedDeviceId;
                        m_OnEvent?.Invoke(copyPtr);
                        InputSystem.QueueEvent(copyPtr);
                    }
                    finally
                    {
                        UnsafeUtility.Free(heapCopy, Allocator.Temp);
                    }
                }
            }

            private void Finished()
            {
                UnhookUpdate();
                m_Finished = true;
                m_OnFinished?.Invoke();
            }

            private void UnhookUpdate()
            {
                if (m_UpdateHook != null)
                {
                    InputSystem.onBeforeUpdate -= m_UpdateHook;
                    m_UpdateHook = null;
                }
            }

            public void Dispose()
            {
                UnhookUpdate();
                if (m_CreatedDevices != null)
                {
                    for (int i = 0; i < m_CreatedDevices.Count; i++)
                    {
                        var dev = m_CreatedDevices[i];
                        if (dev != null && dev.added)
                            InputSystem.RemoveDevice(dev);
                    }
                    m_CreatedDevices.Clear();
                }
                m_DeviceIDMappings?.Clear();
                m_OnEvent = null;
                m_OnFinished = null;
            }
        }
    }
}
