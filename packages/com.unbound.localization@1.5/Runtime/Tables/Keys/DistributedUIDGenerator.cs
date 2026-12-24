// Copyright (c) Unbound Contributors. Licensed under the MIT License.
using System;
using System.Threading;

namespace UnityEngine.Localization.Tables
{
    [Serializable]
    public partial class DistributedUIDGenerator : IKeyGenerator
    {
        public const string MachineIdPrefKey = "KeyGenerator-MachineId";

        private static readonly long k_DefaultEpoch = new DateTime(2020, 1, 1, 0, 0, 0, DateTimeKind.Utc).Ticks / TimeSpan.TicksPerMillisecond;
        private static int s_Sequence;

        [SerializeField]
        private long m_CustomEpoch;

        [NonSerialized]
        private int m_MachineId = 1;

        public long CustomEpoch => m_CustomEpoch != 0 ? m_CustomEpoch : k_DefaultEpoch;

        public int MachineId
        {
            get => m_MachineId;
            set => m_MachineId = value & 0x3FF;
        }

        public DistributedUIDGenerator()
        {
            m_CustomEpoch = k_DefaultEpoch;
        }

        public DistributedUIDGenerator(long customEpoch)
        {
            m_CustomEpoch = customEpoch;
        }

        public long GetNextKey()
        {
            long timestamp = (DateTime.UtcNow.Ticks / TimeSpan.TicksPerMillisecond) - CustomEpoch;
            if (timestamp <= 0)
                timestamp = 1;
            int seq = Interlocked.Increment(ref s_Sequence) & 0xFFF;
            long id = ((timestamp & 0x1FFFFFFFFFFL) << 22) | ((long)(m_MachineId & 0x3FF) << 12) | (long)seq;
            return id == SharedTableData.EmptyId ? 1L : id;
        }
    }
}
