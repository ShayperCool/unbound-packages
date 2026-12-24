// Clean-room Unbound Input System implementation.
#pragma warning disable CS0108, CS0114, CS0169, CS0414, CS0618, CS0649, CS0660, CS0661, CS1591
using System;
using System.Collections;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using Unity.Collections;
using Unity.Collections.LowLevel.Unsafe;
using UnityEngine.InputSystem.Utilities;

namespace UnityEngine.InputSystem.LowLevel
{
    public unsafe partial class InputStateHistory : IEnumerable<InputStateHistory.Record>, IDisposable, IInputStateChangeMonitor
    {
        private const int kDefaultHistorySize = 128;

        internal InputControl[] m_Controls;
        internal int m_ControlCount;
        internal NativeArray<byte> m_RecordBuffer;
        internal int m_StateSizeInBytes;
        internal int m_RecordCount;
        internal int m_HistoryDepth = kDefaultHistorySize;
        internal int m_ExtraMemoryPerRecord;
        internal int m_HeadIndex;
        internal uint m_CurrentVersion;
        internal InputUpdateType? m_UpdateMask;
        internal readonly bool m_AddNewControls;
        private bool m_Recording;
        private bool m_Disposed;

        public int Count => m_RecordCount;
        public uint version => m_CurrentVersion;

        public int historyDepth
        {
            get => m_HistoryDepth;
            set
            {
                if (value < 0)
                    throw new ArgumentException("History depth cannot be negative.", nameof(value));
                if (m_RecordBuffer.IsCreated)
                    throw new InvalidOperationException("Cannot change historyDepth after records have been allocated.");
                m_HistoryDepth = value;
            }
        }

        public int extraMemoryPerRecord
        {
            get => m_ExtraMemoryPerRecord;
            set
            {
                if (value < 0)
                    throw new ArgumentException("Memory size cannot be negative.", nameof(value));
                if (m_RecordBuffer.IsCreated)
                    throw new InvalidOperationException("Cannot change extraMemoryPerRecord after records have been allocated.");
                m_ExtraMemoryPerRecord = value;
            }
        }

        public InputUpdateType updateMask
        {
            get => m_UpdateMask ?? (InputUpdateType.Dynamic | InputUpdateType.Fixed);
            set
            {
                if (value == InputUpdateType.None)
                    throw new ArgumentException("'updateMask' cannot be 'InputUpdateType.None'.", nameof(value));
                m_UpdateMask = value;
            }
        }

        public ReadOnlyArray<InputControl> controls =>
            m_Controls != null ? new ReadOnlyArray<InputControl>(m_Controls, 0, m_ControlCount) : default;

        public Action<Record> onRecordAdded { get; set; }
        public Func<InputControl, double, InputEventPtr, bool> onShouldRecordStateChange { get; set; }

        public Record this[int index]
        {
            get
            {
                if (index < 0 || index >= m_RecordCount)
                    throw new ArgumentOutOfRangeException(nameof(index), $"Index {index} is out of range for history with {m_RecordCount} entries.");
                if (m_RecordBuffer.IsCreated)
                {
                    int recordIndex = UserIndexToRecordIndex(index);
                    return new Record(this, recordIndex, GetRecord(recordIndex));
                }
                return default;
            }
            set
            {
                if (index < 0 || index >= m_RecordCount)
                    throw new ArgumentOutOfRangeException(nameof(index), $"Index {index} is out of range for history with {m_RecordCount} entries.");
                if (m_RecordBuffer.IsCreated)
                {
                    int recordIndex = UserIndexToRecordIndex(index);
                    new Record(this, recordIndex, GetRecord(recordIndex)).CopyFrom(value);
                }
            }
        }

        internal bool hasControlIndex => m_AddNewControls || m_ControlCount > 1;

        internal int bytesPerRecord
        {
            get
            {
                int headerSize = hasControlIndex ? RecordHeader.kSizeWithControlIndex : RecordHeader.kSizeWithoutControlIndex;
                int alignedState = (m_StateSizeInBytes + 3) & ~3;
                int alignedExtra = (m_ExtraMemoryPerRecord + 3) & ~3;
                return headerSize + alignedState + alignedExtra;
            }
        }

        internal int extraMemoryOffset
        {
            get
            {
                int headerSize = hasControlIndex ? RecordHeader.kSizeWithControlIndex : RecordHeader.kSizeWithoutControlIndex;
                int alignedState = (m_StateSizeInBytes + 3) & ~3;
                return headerSize + alignedState;
            }
        }

        public InputStateHistory(int maxStateSizeInBytes)
        {
            if (maxStateSizeInBytes <= 0)
                throw new ArgumentException("State size must be >= 0", nameof(maxStateSizeInBytes));
            m_AddNewControls = true;
            m_StateSizeInBytes = maxStateSizeInBytes;
        }

        public InputStateHistory(string path)
        {
            if (string.IsNullOrEmpty(path))
                throw new ArgumentNullException(nameof(path));
            using (var found = InputSystem.FindControls(path))
            {
                m_ControlCount = found.Count;
                m_Controls = new InputControl[m_ControlCount];
                for (int i = 0; i < m_ControlCount; i++)
                {
                    m_Controls[i] = found[i];
                    int sz = GetControlStateByteSpan(found[i]);
                    if (sz > m_StateSizeInBytes)
                        m_StateSizeInBytes = sz;
                }
            }
        }

        public InputStateHistory(InputControl control)
        {
            if (control == null)
                throw new ArgumentNullException(nameof(control));
            m_Controls = new[] { control };
            m_ControlCount = 1;
            m_StateSizeInBytes = GetControlStateByteSpan(control);
        }

        public InputStateHistory(IEnumerable<InputControl> controls)
        {
            if (controls == null)
                return;
            var list = new List<InputControl>();
            foreach (var c in controls)
            {
                if (c == null)
                    continue;
                list.Add(c);
                int sz = GetControlStateByteSpan(c);
                if (sz > m_StateSizeInBytes)
                    m_StateSizeInBytes = sz;
            }
            m_Controls = list.ToArray();
            m_ControlCount = m_Controls.Length;
        }

        ~InputStateHistory()
        {
            Destroy();
        }

        internal static uint GetControlByteStart(InputControl control)
        {
            return control.m_StateBlock.byteOffset + (control.m_StateBlock.bitOffset >> 3);
        }

        internal static int GetControlStateByteSpan(InputControl control)
        {
            if (control == null)
                return 0;
            uint sizeInBits = control.m_StateBlock.sizeInBits;
            if (sizeInBits == 0)
                return Math.Max(0, control.valueSizeInBytes);
            uint localBitOffset = control.m_StateBlock.bitOffset & 7u;
            int span = (int)((localBitOffset + sizeInBits + 7u) >> 3);
            int aligned = (int)control.m_StateBlock.alignedSizeInBytes;
            return Math.Max(span, aligned);
        }

        public void Clear()
        {
            if (m_RecordBuffer.IsCreated)
            {
                for (int i = 0; i < m_HistoryDepth; i++)
                    GetRecord(i)->version = 0u;
            }
            m_HeadIndex = 0;
            m_RecordCount = 0;
            m_CurrentVersion++;
        }

        public Record AddRecord(Record record)
        {
            if (!record.valid)
                throw new ArgumentException("Record is not valid.", nameof(record));

            // Validate and resolve target control index BEFORE AllocateRecord so an invalid control
            // never mutates ring-buffer state.
            int targetControlIndex = hasControlIndex ? FindOrAddControlIndex(record.control) : 0;

            // Snapshot source record data before AllocateRecord so self-eviction (e.g. AddRecord(this[0])
            // when the ring buffer is full) cannot overwrite the source slot before copying.
            var srcOwner = record.m_Owner;
            var srcHdr = record.header;
            double srcTime = srcHdr->time;
            int copyStateSize = Math.Min(m_StateSizeInBytes, srcOwner.m_StateSizeInBytes);
            int copyExtraSize = Math.Min(m_ExtraMemoryPerRecord, srcOwner.m_ExtraMemoryPerRecord);
            int tempSize = copyStateSize + copyExtraSize;

            byte* tempBuf = null;
            bool heapTemp = false;
            if (tempSize > 0)
            {
                if (tempSize <= 1024)
                {
                    byte* stackBuf = stackalloc byte[tempSize];
                    tempBuf = stackBuf;
                }
                else
                {
                    tempBuf = (byte*)UnsafeUtility.Malloc(tempSize, 4, Allocator.Temp);
                    heapTemp = true;
                }
                if (copyStateSize > 0)
                    UnsafeUtility.MemCpy(tempBuf, srcOwner.GetStatePtrForRecord(srcHdr), copyStateSize);
                if (copyExtraSize > 0)
                    UnsafeUtility.MemCpy(tempBuf + copyStateSize, (byte*)srcHdr + srcOwner.extraMemoryOffset, copyExtraSize);
            }

            try
            {
                var header = AllocateRecord(out int index);
                header->time = srcTime;
                if (hasControlIndex)
                    header->controlIndex = targetControlIndex;

                byte* dstState = GetStatePtrForRecord(header);
                if (m_StateSizeInBytes > 0)
                    UnsafeUtility.MemClear(dstState, m_StateSizeInBytes);
                if (copyStateSize > 0)
                    UnsafeUtility.MemCpy(dstState, tempBuf, copyStateSize);

                if (m_ExtraMemoryPerRecord > 0)
                {
                    byte* dstExtra = (byte*)header + extraMemoryOffset;
                    UnsafeUtility.MemClear(dstExtra, m_ExtraMemoryPerRecord);
                    if (copyExtraSize > 0)
                        UnsafeUtility.MemCpy(dstExtra, tempBuf + copyStateSize, copyExtraSize);
                }

                return new Record(this, index, header);
            }
            finally
            {
                if (heapTemp && tempBuf != null)
                    UnsafeUtility.Free(tempBuf, Allocator.Temp);
            }
        }

        public void StartRecording()
        {
            if (m_Recording || m_Disposed)
                return;
            m_Recording = true;
            for (int i = 0; i < m_ControlCount; i++)
            {
                var ctrl = m_Controls[i];
                if (ctrl != null)
                    InputState.AddChangeMonitor(ctrl, this, i);
            }
        }

        public void StopRecording()
        {
            if (!m_Recording)
                return;
            m_Recording = false;
            for (int i = 0; i < m_ControlCount; i++)
            {
                var ctrl = m_Controls[i];
                if (ctrl != null)
                    InputState.RemoveChangeMonitor(ctrl, this, i);
            }
        }

        public Record RecordStateChange(InputControl control, InputEventPtr eventPtr)
        {
            if (control == null)
                throw new ArgumentNullException(nameof(control));

            var device = control.device;
            double time = eventPtr.valid ? eventPtr.time : InputState.currentTime;
            uint byteStart = GetControlByteStart(control);
            uint byteSpan = (uint)GetControlStateByteSpan(control);
            byte* statePtr = null;

            if (eventPtr.valid)
            {
                FourCC evType = eventPtr.type;
                if (evType == StateEvent.Type)
                {
                    var se = (StateEvent*)eventPtr.data;
                    if (device != null && se->stateFormat == device.m_StateBlock.format && byteStart + byteSpan <= se->stateSizeInBytes)
                        statePtr = (byte*)se->state + byteStart;
                }
                else if (evType == DeltaStateEvent.Type)
                {
                    var de = (DeltaStateEvent*)eventPtr.data;
                    if (device != null && de->stateFormat == device.m_StateBlock.format
                        && byteStart >= de->stateOffset
                        && (byteStart - de->stateOffset) + byteSpan <= de->deltaStateSizeInBytes)
                    {
                        statePtr = (byte*)de->deltaState + (byteStart - de->stateOffset);
                    }
                }
            }

            if (statePtr == null)
            {
                void* curPtr = control.currentStatePtr;
                if (curPtr == null)
                    throw new InvalidOperationException($"Control '{control}' does not have an active state buffer.");
                statePtr = (byte*)curPtr + byteStart;
            }

            return RecordStateChange(control, statePtr, time);
        }

        public Record RecordStateChange(InputControl control, void* statePtr, double time)
        {
            if (control == null)
                throw new ArgumentNullException(nameof(control));
            if (statePtr == null)
                throw new ArgumentNullException(nameof(statePtr));

            int controlIndex = FindOrAddControlIndex(control);
            int stateSize = GetControlStateByteSpan(control);
            if (m_StateSizeInBytes == 0 && stateSize > 0)
                m_StateSizeInBytes = stateSize;
            if (stateSize > m_StateSizeInBytes)
                throw new InvalidOperationException($"State size {stateSize} of control '{control}' exceeds history maxStateSizeInBytes {m_StateSizeInBytes}.");

            var header = AllocateRecord(out int index);
            header->time = time >= 0.0 ? time : InputState.currentTime;
            if (hasControlIndex)
                header->controlIndex = controlIndex;

            byte* dst = hasControlIndex ? header->statePtrWithControlIndex : header->statePtrWithoutControlIndex;
            if (m_StateSizeInBytes > 0)
                UnsafeUtility.MemClear(dst, m_StateSizeInBytes);
            if (stateSize > 0)
                UnsafeUtility.MemCpy(dst, statePtr, stateSize);
            if (m_ExtraMemoryPerRecord > 0)
                UnsafeUtility.MemClear((byte*)header + extraMemoryOffset, m_ExtraMemoryPerRecord);

            var record = new Record(this, index, header);
            onRecordAdded?.Invoke(record);
            return record;
        }

        internal int FindOrAddControlIndex(InputControl control)
        {
            if (control == null)
                return -1;
            for (int i = 0; i < m_ControlCount; i++)
            {
                if (ReferenceEquals(m_Controls[i], control))
                    return i;
            }

            if (!m_AddNewControls)
                throw new ArgumentException($"Control '{control}' is not tracked by this InputStateHistory.", nameof(control));

            if (m_Controls == null)
            {
                m_Controls = new InputControl[4];
            }
            else if (m_ControlCount >= m_Controls.Length)
            {
                Array.Resize(ref m_Controls, m_Controls.Length * 2);
            }
            m_Controls[m_ControlCount] = control;
            return m_ControlCount++;
        }

        protected internal RecordHeader* AllocateRecord(out int index)
        {
            if (m_HistoryDepth <= 0)
                throw new InvalidOperationException("Cannot allocate record when historyDepth is 0.");

            if (!m_RecordBuffer.IsCreated)
            {
                int totalBytes = bytesPerRecord * m_HistoryDepth;
                m_RecordBuffer = new NativeArray<byte>(totalBytes, Allocator.Persistent);
            }

            if (m_RecordCount == m_HistoryDepth)
            {
                index = m_HeadIndex;
                m_HeadIndex = (m_HeadIndex + 1) % m_HistoryDepth;
            }
            else
            {
                index = (m_HeadIndex + m_RecordCount) % m_HistoryDepth;
                m_RecordCount++;
            }

            m_CurrentVersion++;
            if (m_CurrentVersion == 0)
                m_CurrentVersion = 1;

            var header = GetRecord(index);
            header->version = m_CurrentVersion;
            return header;
        }

        protected internal RecordHeader* GetRecord(int index)
        {
            if (!m_RecordBuffer.IsCreated)
                throw new InvalidOperationException("History buffer has not been allocated.");
            if (index < 0 || index >= m_HistoryDepth)
                throw new ArgumentOutOfRangeException(nameof(index));
            return (RecordHeader*)((byte*)m_RecordBuffer.GetUnsafePtr() + index * bytesPerRecord);
        }

        protected internal int UserIndexToRecordIndex(int index)
        {
            return (m_HeadIndex + index) % m_HistoryDepth;
        }

        protected internal int RecordIndexToUserIndex(int index)
        {
            return index >= m_HeadIndex ? index - m_HeadIndex : (m_HistoryDepth - m_HeadIndex) + index;
        }

        internal InputControl GetControlForRecord(RecordHeader* data)
        {
            if (data == null || m_Controls == null || m_ControlCount == 0)
                return null;
            int idx = hasControlIndex ? data->controlIndex : 0;
            return (uint)idx < (uint)m_ControlCount ? m_Controls[idx] : null;
        }

        internal byte* GetStatePtrForRecord(RecordHeader* data)
        {
            return hasControlIndex ? data->statePtrWithControlIndex : data->statePtrWithoutControlIndex;
        }

        protected TValue ReadValue<TValue>(RecordHeader* data) where TValue : struct
        {
            if (data == null)
                throw new ArgumentNullException(nameof(data));

            byte* statePtr = GetStatePtrForRecord(data);
            var control = GetControlForRecord(data);
            if (control is InputControl<TValue> typedControl)
            {
                byte* fakeBase = statePtr - GetControlByteStart(typedControl);
                return typedControl.ReadValueFromState(fakeBase);
            }
            if (control != null)
            {
                int sz = UnsafeUtility.SizeOf<TValue>();
                if (sz <= control.valueSizeInBytes)
                {
                    TValue result = default;
                    byte* fakeBase = statePtr - GetControlByteStart(control);
                    control.ReadValueFromStateIntoBuffer(fakeBase, UnsafeUtility.AddressOf(ref result), sz);
                    return result;
                }
            }

            int rawSz = UnsafeUtility.SizeOf<TValue>();
            if (rawSz > m_StateSizeInBytes)
                throw new InvalidOperationException($"Cannot read value of type '{typeof(TValue).Name}' ({rawSz} bytes) from state record of {m_StateSizeInBytes} bytes.");
            TValue rawVal = default;
            if (rawSz > 0)
                UnsafeUtility.MemCpy(UnsafeUtility.AddressOf(ref rawVal), statePtr, rawSz);
            return rawVal;
        }

        protected object ReadValueAsObject(RecordHeader* data)
        {
            if (data == null)
                throw new ArgumentNullException(nameof(data));
            var control = GetControlForRecord(data);
            if (control == null)
                return null;
            byte* statePtr = GetStatePtrForRecord(data);
            byte* fakeBase = statePtr - GetControlByteStart(control);
            return control.ReadValueFromStateAsObject(fakeBase);
        }

        protected void Destroy()
        {
            if (m_RecordBuffer.IsCreated)
            {
                m_RecordBuffer.Dispose();
                m_RecordBuffer = default;
            }
            m_RecordCount = 0;
            m_HeadIndex = 0;
            m_CurrentVersion++;
        }

        public void Dispose()
        {
            if (m_Disposed)
                return;
            StopRecording();
            Destroy();
            m_Disposed = true;
            GC.SuppressFinalize(this);
        }

        public IEnumerator<Record> GetEnumerator()
        {
            return new Enumerator(this);
        }

        IEnumerator IEnumerable.GetEnumerator()
        {
            return GetEnumerator();
        }

        void IInputStateChangeMonitor.NotifyControlStateChanged(InputControl control, double time, InputEventPtr eventPtr, long monitorIndex)
        {
            if (m_Disposed || !m_Recording)
                return;
            if ((InputState.currentUpdateType & updateMask) == InputUpdateType.None)
                return;
            if (onShouldRecordStateChange != null && !onShouldRecordStateChange(control, time, eventPtr))
                return;

            if (eventPtr.valid)
                RecordStateChange(control, eventPtr);
            else if (control != null && control.currentStatePtr != null)
                RecordStateChange(control, (byte*)control.currentStatePtr + GetControlByteStart(control), time);
        }

        void IInputStateChangeMonitor.NotifyTimerExpired(InputControl control, double time, long monitorIndex, int timerIndex)
        {
            // InputStateHistory does not schedule change-monitor timeouts; nothing to record on timer expiry.
        }

        private struct Enumerator : IEnumerator<Record>
        {
            private readonly InputStateHistory m_History;
            private int m_Index;

            public Enumerator(InputStateHistory history)
            {
                m_History = history;
                m_Index = -1;
            }

            public Record Current => m_History[m_Index];
            object IEnumerator.Current => Current;

            public bool MoveNext()
            {
                if (m_History == null || m_Index + 1 >= m_History.Count)
                    return false;
                m_Index++;
                return true;
            }

            public void Reset()
            {
                m_Index = -1;
            }

            public void Dispose()
            {
                m_Index = -1;
            }
        }

        public unsafe partial struct Record : IEquatable<Record>
        {
            internal readonly InputStateHistory m_Owner;
            internal readonly int m_IndexPlusOne;
            internal readonly uint m_Version;

            internal Record(InputStateHistory owner, int index, RecordHeader* header)
            {
                m_Owner = owner;
                m_IndexPlusOne = index + 1;
                m_Version = header != null ? header->version : 0u;
            }

            internal int recordIndex => m_IndexPlusOne - 1;

            internal RecordHeader* header =>
                m_Owner != null && m_IndexPlusOne > 0 && m_Owner.m_RecordBuffer.IsCreated
                    ? m_Owner.GetRecord(recordIndex)
                    : null;

            public bool valid
            {
                get
                {
                    if (m_Owner == null || m_IndexPlusOne <= 0 || !m_Owner.m_RecordBuffer.IsCreated || m_Owner.m_RecordCount == 0)
                        return false;
                    int idx = recordIndex;
                    if (idx < 0 || idx >= m_Owner.m_HistoryDepth)
                        return false;
                    if (m_Owner.RecordIndexToUserIndex(idx) >= m_Owner.m_RecordCount)
                        return false;
                    var hdr = m_Owner.GetRecord(idx);
                    return hdr != null && hdr->version == m_Version && m_Version != 0;
                }
            }

            public InputStateHistory owner => m_Owner;

            public int index
            {
                get
                {
                    CheckValid();
                    return m_Owner.RecordIndexToUserIndex(recordIndex);
                }
            }

            public double time
            {
                get
                {
                    CheckValid();
                    return header->time;
                }
            }

            public InputControl control
            {
                get
                {
                    CheckValid();
                    return m_Owner.GetControlForRecord(header);
                }
            }

            public Record next
            {
                get
                {
                    CheckValid();
                    int userIdx = m_Owner.RecordIndexToUserIndex(recordIndex);
                    if (userIdx + 1 >= m_Owner.Count)
                        return default;
                    int nextRecordIdx = m_Owner.UserIndexToRecordIndex(userIdx + 1);
                    return new Record(m_Owner, nextRecordIdx, m_Owner.GetRecord(nextRecordIdx));
                }
            }

            public Record previous
            {
                get
                {
                    CheckValid();
                    int userIdx = m_Owner.RecordIndexToUserIndex(recordIndex);
                    if (userIdx - 1 < 0)
                        return default;
                    int prevRecordIdx = m_Owner.UserIndexToRecordIndex(userIdx - 1);
                    return new Record(m_Owner, prevRecordIdx, m_Owner.GetRecord(prevRecordIdx));
                }
            }

            public TValue ReadValue<TValue>() where TValue : struct
            {
                CheckValid();
                return m_Owner.ReadValue<TValue>(header);
            }

            public object ReadValueAsObject()
            {
                CheckValid();
                return m_Owner.ReadValueAsObject(header);
            }

            public void* GetUnsafeMemoryPtr()
            {
                CheckValid();
                return m_Owner.GetStatePtrForRecord(header);
            }

            public void* GetUnsafeExtraMemoryPtr()
            {
                CheckValid();
                if (m_Owner.m_ExtraMemoryPerRecord == 0)
                    throw new InvalidOperationException("No extra memory has been set up for history records; set extraMemoryPerRecord.");
                return (byte*)header + m_Owner.extraMemoryOffset;
            }

            public void CopyFrom(Record record)
            {
                CheckValid();
                if (!record.valid)
                    throw new ArgumentException("Given history record is not valid.", nameof(record));

                var dstHdr = header;
                var srcHdr = record.header;
                dstHdr->time = srcHdr->time;
                if (m_Owner.hasControlIndex)
                    dstHdr->controlIndex = m_Owner.FindOrAddControlIndex(record.control);

                int copyStateSize = Math.Min(m_Owner.m_StateSizeInBytes, record.m_Owner.m_StateSizeInBytes);
                byte* dstState = m_Owner.GetStatePtrForRecord(dstHdr);
                if (m_Owner.m_StateSizeInBytes > 0)
                    UnsafeUtility.MemClear(dstState, m_Owner.m_StateSizeInBytes);
                if (copyStateSize > 0)
                    UnsafeUtility.MemCpy(dstState, record.m_Owner.GetStatePtrForRecord(srcHdr), copyStateSize);

                if (m_Owner.m_ExtraMemoryPerRecord > 0)
                {
                    byte* dstExtra = (byte*)dstHdr + m_Owner.extraMemoryOffset;
                    UnsafeUtility.MemClear(dstExtra, m_Owner.m_ExtraMemoryPerRecord);
                    int copyExtraSize = Math.Min(m_Owner.m_ExtraMemoryPerRecord, record.m_Owner.m_ExtraMemoryPerRecord);
                    if (copyExtraSize > 0)
                        UnsafeUtility.MemCpy(dstExtra, (byte*)srcHdr + record.m_Owner.extraMemoryOffset, copyExtraSize);
                }
            }

            internal void CheckValid()
            {
                if (m_Owner == null || m_IndexPlusOne == 0)
                    throw new InvalidOperationException("Value not initialized.");
                if (!valid)
                    throw new InvalidOperationException("Record is no longer valid.");
            }

            public bool Equals(Record other)
            {
                return ReferenceEquals(m_Owner, other.m_Owner)
                    && m_IndexPlusOne == other.m_IndexPlusOne
                    && m_Version == other.m_Version;
            }

            public override bool Equals(object obj) => obj is Record other && Equals(other);

            public override int GetHashCode()
            {
                unchecked
                {
                    int hash = m_Owner != null ? m_Owner.GetHashCode() : 0;
                    hash = (hash * 397) ^ m_IndexPlusOne;
                    hash = (hash * 397) ^ (int)m_Version;
                    return hash;
                }
            }

            public override string ToString()
            {
                if (!valid)
                    return "<Invalid>";
                return $"{{ control={control} value={ReadValueAsObject()} time={time} }}";
            }
        }

        [StructLayout(LayoutKind.Explicit)]
        protected internal unsafe partial struct RecordHeader
        {
            public const int kSizeWithControlIndex = 16;
            public const int kSizeWithoutControlIndex = 12;

            [FieldOffset(0)]
            public double time;
            [FieldOffset(8)]
            public uint version;
            [FieldOffset(12)]
            public int controlIndex;

            public byte* statePtrWithControlIndex
            {
                get
                {
                    fixed (RecordHeader* ptr = &this)
                        return (byte*)ptr + kSizeWithControlIndex;
                }
            }

            public byte* statePtrWithoutControlIndex
            {
                get
                {
                    fixed (RecordHeader* ptr = &this)
                        return (byte*)ptr + kSizeWithoutControlIndex;
                }
            }
        }
    }
}
