// Copyright (c) Unbound Contributors. Licensed under the MIT License.

using System;
using Unity.Networking.Transport.Utilities;

namespace Unity.Networking.Transport.Analytics
{
    public struct BandwidthStatistics
    {
        public float Current;
        public float Minimum;
        public float Maximum;
        public float MaximumBurst;
        public float Mean;
    }

    public struct PacketSizeStatistics
    {
        internal uint m_Count;
        internal uint m_Min;
        internal uint m_Max;
        internal double m_Sum;
        internal double m_SumSq;
        internal uint m_Lt128;
        internal uint m_128To255;
        internal uint m_256To511;
        internal uint m_512To1023;
        internal uint m_Gt1023;

        public uint Minimum => m_Count > 0 ? m_Min : 0u;
        public uint Maximum => m_Max;
        public float Mean => m_Count > 0 ? (float)(m_Sum / m_Count) : 0f;
        public float StandardDeviation
        {
            get
            {
                if (m_Count <= 1) return 0f;
                double mean = m_Sum / m_Count;
                double variance = (m_SumSq / m_Count) - (mean * mean);
                return variance > 0.0 ? (float)Math.Sqrt(variance) : 0f;
            }
        }

        public uint SmallerThan128Bytes => m_Lt128;
        public uint Between128And255Bytes => m_128To255;
        public uint Between256And511Bytes => m_256To511;
        public uint Between512And1023Bytes => m_512To1023;
        public uint LargerThan1023Bytes => m_Gt1023;

        internal void Record(uint size)
        {
            if (m_Count == 0 || size < m_Min) m_Min = size;
            if (size > m_Max) m_Max = size;
            m_Count++;
            m_Sum += size;
            m_SumSq += (double)size * size;

            if (size < 128u) m_Lt128++;
            else if (size < 256u) m_128To255++;
            else if (size < 512u) m_256To511++;
            else if (size < 1024u) m_512To1023++;
            else m_Gt1023++;
        }
    }

    public struct ConnectionStatistics
    {
        public struct LatencyStatistics
        {
            public uint Current;
            public float SmoothedCurrent;
            public uint Minimum;
            public uint Maximum;
            public float Mean;
            public float StandardDeviation;
        }

        public LatencyStatistics Latency;
        public ReliableUtility.Statistics Reliable;

        public float PacketLossPercent
        {
            get
            {
                int total = Reliable.PacketsSent + Reliable.PacketsResent;
                return total > 0 ? (100f * Reliable.PacketsResent / total) : 0f;
            }
        }

        public float PacketDuplicationPercent
        {
            get
            {
                int total = Reliable.PacketsReceived + Reliable.PacketsDuplicated;
                return total > 0 ? (100f * Reliable.PacketsDuplicated / total) : 0f;
            }
        }

        public float PacketOutOfOrderPercent
        {
            get
            {
                int total = Reliable.PacketsReceived + Reliable.PacketsOutOfOrder;
                return total > 0 ? (100f * Reliable.PacketsOutOfOrder / total) : 0f;
            }
        }
    }

    public struct DriverStatistics
    {
        public BandwidthStatistics RxBandwidth;
        public BandwidthStatistics TxBandwidth;
        public PacketSizeStatistics RxPacketSizes;
        public PacketSizeStatistics TxPacketSizes;
        public ulong RxTotalBytes;
        public ulong TxTotalBytes;
        public ulong RxTotalPackets;
        public ulong TxTotalPackets;
        public uint RxMaximumQueueUsage;
        public float RxMeanQueueUsage;
        public uint TxMaximumQueueUsage;
        public float TxMeanQueueUsage;
    }
}
