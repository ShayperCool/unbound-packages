// Clean-room Unbound Input System implementation.
#pragma warning disable CS0108, CS0114, CS0169, CS0414, CS0618, CS0649, CS0660, CS0661, CS1591
using System;
using System.Collections;
using System.Collections.Generic;
using Unity.Collections.LowLevel.Unsafe;

namespace UnityEngine.InputSystem.LowLevel
{
    public unsafe partial class InputStateHistory<TValue> : InputStateHistory, IReadOnlyList<InputStateHistory<TValue>.Record>
        where TValue : struct
    {
        public InputStateHistory(int? maxStateSizeInBytes = null)
            : base(maxStateSizeInBytes ?? UnsafeUtility.SizeOf<TValue>())
        {
            if (maxStateSizeInBytes.HasValue && maxStateSizeInBytes.Value < UnsafeUtility.SizeOf<TValue>())
                throw new ArgumentException($"Max state size cannot be smaller than sizeof({typeof(TValue).Name}).", nameof(maxStateSizeInBytes));
        }

        public InputStateHistory(InputControl<TValue> control)
            : base((InputControl)control)
        {
        }

        public InputStateHistory(string path)
            : base(path)
        {
            for (int i = 0; i < m_ControlCount; i++)
            {
                if (m_Controls[i] != null && !typeof(TValue).IsAssignableFrom(m_Controls[i].valueType))
                    throw new ArgumentException($"Control '{m_Controls[i]}' matched by '{path}' has value type '{m_Controls[i].valueType.Name}' which is incompatible with '{typeof(TValue).Name}'.", nameof(path));
            }
        }

        public new Record this[int index]
        {
            get
            {
                if (index < 0 || index >= Count)
                    throw new ArgumentOutOfRangeException(nameof(index), $"Index {index} is out of range for history with {Count} entries.");
                if (m_RecordBuffer.IsCreated)
                {
                    int recordIndex = UserIndexToRecordIndex(index);
                    return new Record(this, recordIndex, GetRecord(recordIndex));
                }
                return default;
            }
            set
            {
                if (index < 0 || index >= Count)
                    throw new ArgumentOutOfRangeException(nameof(index), $"Index {index} is out of range for history with {Count} entries.");
                if (m_RecordBuffer.IsCreated)
                {
                    int recordIndex = UserIndexToRecordIndex(index);
                    new Record(this, recordIndex, GetRecord(recordIndex)).CopyFrom(value);
                }
            }
        }

        public Record AddRecord(Record record)
        {
            if (!record.valid)
                throw new ArgumentException("Record is not valid.", nameof(record));
            var baseSrc = new InputStateHistory.Record(record.owner, record.recordIndex, record.header);
            var added = base.AddRecord(baseSrc);
            return new Record(this, added.recordIndex, added.header);
        }

        public Record RecordStateChange(InputControl<TValue> control, TValue value, double time = -1.0d)
        {
            if (control != null)
            {
                int span = GetControlStateByteSpan(control);
                int allocSize = Math.Max(span, UnsafeUtility.SizeOf<TValue>());
                byte* stackBuf = stackalloc byte[allocSize];
                UnsafeUtility.MemClear(stackBuf, allocSize);
                byte* fakeBase = stackBuf - GetControlByteStart(control);
                control.WriteValueIntoState(value, fakeBase);
                var baseRecord = base.RecordStateChange(control, stackBuf, time);
                return new Record(this, baseRecord.recordIndex, baseRecord.header);
            }

            // Control-less raw TValue record (supported when constructed with maxStateSizeInBytes).
            int valSize = UnsafeUtility.SizeOf<TValue>();
            if (valSize > m_StateSizeInBytes)
                throw new InvalidOperationException($"Size of '{typeof(TValue).Name}' ({valSize} bytes) exceeds history maxStateSizeInBytes ({m_StateSizeInBytes}).");

            var header = AllocateRecord(out int index);
            header->time = time >= 0.0 ? time : InputState.currentTime;
            if (hasControlIndex)
                header->controlIndex = -1;

            byte* dst = GetStatePtrForRecord(header);
            if (m_StateSizeInBytes > 0)
                UnsafeUtility.MemClear(dst, m_StateSizeInBytes);
            if (valSize > 0)
                UnsafeUtility.MemCpy(dst, UnsafeUtility.AddressOf(ref value), valSize);
            if (m_ExtraMemoryPerRecord > 0)
                UnsafeUtility.MemClear((byte*)header + extraMemoryOffset, m_ExtraMemoryPerRecord);

            var rec = new Record(this, index, header);
            onRecordAdded?.Invoke(new InputStateHistory.Record(this, index, header));
            return rec;
        }

        public new IEnumerator<Record> GetEnumerator()
        {
            return new Enumerator(this);
        }

        IEnumerator IEnumerable.GetEnumerator()
        {
            return GetEnumerator();
        }

        private struct Enumerator : IEnumerator<Record>
        {
            private readonly InputStateHistory<TValue> m_History;
            private int m_Index;

            public Enumerator(InputStateHistory<TValue> history)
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
            private readonly InputStateHistory<TValue> m_Owner;
            private readonly int m_IndexPlusOne;
            private readonly uint m_Version;

            internal Record(InputStateHistory<TValue> owner, int index, RecordHeader* header)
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

            public InputStateHistory<TValue> owner => m_Owner;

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

            public InputControl<TValue> control
            {
                get
                {
                    CheckValid();
                    return m_Owner.GetControlForRecord(header) as InputControl<TValue>;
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

            public TValue ReadValue()
            {
                CheckValid();
                return m_Owner.ReadValue<TValue>(header);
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

                var dst = new InputStateHistory.Record(m_Owner, recordIndex, header);
                var src = new InputStateHistory.Record(record.m_Owner, record.recordIndex, record.header);
                dst.CopyFrom(src);
            }

            private void CheckValid()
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
                return $"{{ control={control} value={ReadValue()} time={time} }}";
            }
        }
    }
}
