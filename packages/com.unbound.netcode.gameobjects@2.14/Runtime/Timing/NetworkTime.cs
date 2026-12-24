using System;
using System.Collections.Generic;
using UnityEngine;

namespace Unity.Netcode
{
    public enum StaleDataHandling
    {
        Ignore = 0,
        Reanticipate = 1,
    }

    [Serializable]
    public struct NetworkTime
    {
        private double m_TimeSec;
        private uint m_TickRate;

        public uint TickRate => m_TickRate;
        public double Time => m_TimeSec;
        public float TimeAsFloat => (float)m_TimeSec;
        public float FixedDeltaTime => m_TickRate > 0u ? (float)(1.0 / m_TickRate) : 0f;
        public double FixedDeltaTimeAsDouble => m_TickRate > 0u ? (1.0 / m_TickRate) : 0.0;

        public int Tick
        {
            get
            {
                if (m_TickRate == 0u) return 0;
                double scaled = m_TimeSec * m_TickRate;
                double rounded = Math.Round(scaled);
                if (Math.Abs(scaled - rounded) <= 1e-9)
                {
                    return (int)rounded;
                }
                return (int)Math.Floor(scaled);
            }
        }

        public double FixedTime => m_TickRate > 0u ? (double)Tick / m_TickRate : 0.0;

        public double TickOffset
        {
            get
            {
                if (m_TickRate == 0u) return 0.0;
                double offset = m_TimeSec - FixedTime;
                if (Math.Abs(offset) <= 1e-12) return 0.0;
                return offset;
            }
        }

        public double TickWithPartial => m_TickRate > 0u ? m_TimeSec * m_TickRate : 0.0;

        public NetworkTime(uint tickRate)
        {
            m_TickRate = tickRate;
            m_TimeSec = 0.0;
        }

        public NetworkTime(uint tickRate, double timeSec)
        {
            m_TickRate = tickRate;
            m_TimeSec = timeSec;
        }

        public NetworkTime(uint tickRate, int tick, double tickOffset = 0.0)
        {
            m_TickRate = tickRate;
            m_TimeSec = tickRate > 0u ? ((double)tick / tickRate) + tickOffset : tickOffset;
        }

        public NetworkTime TimeTicksAgo(int ticks, float offset = 0f)
        {
            if (m_TickRate == 0u) return this;
            double delta = ((double)ticks / m_TickRate) + offset;
            return new NetworkTime(m_TickRate, m_TimeSec - delta);
        }

        public NetworkTime ToFixedTime()
        {
            return new NetworkTime(m_TickRate, FixedTime);
        }

        public static NetworkTime operator +(NetworkTime a, double b) => new NetworkTime(a.m_TickRate, a.m_TimeSec + b);
        public static NetworkTime operator +(NetworkTime a, NetworkTime b) => new NetworkTime(a.m_TickRate != 0u ? a.m_TickRate : b.m_TickRate, a.m_TimeSec + b.m_TimeSec);
        public static NetworkTime operator -(NetworkTime a, double b) => new NetworkTime(a.m_TickRate, a.m_TimeSec - b);
        public static NetworkTime operator -(NetworkTime a, NetworkTime b) => new NetworkTime(a.m_TickRate != 0u ? a.m_TickRate : b.m_TickRate, a.m_TimeSec - b.m_TimeSec);
    }

    [Serializable]
    public class NetworkTickSystem
    {
        public const int NoTick = int.MinValue;

        private readonly uint m_TickRate;
        private NetworkTime m_LocalTime;
        private NetworkTime m_ServerTime;
        private int m_LastTick;

        public uint TickRate => m_TickRate;
        public NetworkTime LocalTime => m_LocalTime;
        public NetworkTime ServerTime => m_ServerTime;

        public event Action Tick;

        public NetworkTickSystem(uint tickRate, double localTimeSec, double serverTimeSec)
        {
            m_TickRate = tickRate == 0u ? 30u : tickRate;
            m_LocalTime = new NetworkTime(m_TickRate, localTimeSec);
            m_ServerTime = new NetworkTime(m_TickRate, serverTimeSec);
            m_LastTick = m_LocalTime.Tick;
        }

        public void Reset(double localTimeSec, double serverTimeSec)
        {
            m_LocalTime = new NetworkTime(m_TickRate, localTimeSec);
            m_ServerTime = new NetworkTime(m_TickRate, serverTimeSec);
            m_LastTick = m_LocalTime.Tick;
        }

        public void UpdateTick(double localTimeSec, double serverTimeSec)
        {
            NetworkTime targetLocal = new NetworkTime(m_TickRate, localTimeSec);
            NetworkTime targetServer = new NetworkTime(m_TickRate, serverTimeSec);

            int targetTick = targetLocal.Tick;
            m_ServerTime = targetServer;

            if (targetTick > m_LastTick)
            {
                var tickHandler = Tick;
                while (m_LastTick < targetTick)
                {
                    m_LastTick++;
                    m_LocalTime = new NetworkTime(m_TickRate, m_LastTick);
                    tickHandler?.Invoke();
                }
            }

            m_LocalTime = targetLocal;
        }
    }

    [Serializable]
    public class NetworkTimeSystem
    {
        public int TickLatency;

        private double m_LocalTime;
        private double m_ServerTime;

        public double LocalTime => m_LocalTime;
        public double ServerTime => m_ServerTime;
        public double LocalBufferSec { get; set; }
        public double ServerBufferSec { get; set; }
        public double HardResetThresholdSec { get; set; }
        public double AdjustmentRatio { get; set; }

        public NetworkTimeSystem(double localBufferSec, double serverBufferSec = 0.05000000074505806, double hardResetThresholdSec = 0.2, double adjustmentRatio = 0.01)
        {
            LocalBufferSec = localBufferSec;
            ServerBufferSec = serverBufferSec;
            HardResetThresholdSec = hardResetThresholdSec;
            AdjustmentRatio = adjustmentRatio;
        }

        public static NetworkTimeSystem ServerTimeSystem()
        {
            return new NetworkTimeSystem(0.0, 0.0, double.MaxValue, 0.0);
        }

        public bool Advance(double deltaTimeSec)
        {
            if (deltaTimeSec <= 0.0) return false;
            m_LocalTime += deltaTimeSec;
            m_ServerTime += deltaTimeSec;
            return true;
        }

        public void Reset(double serverTimeSec, double rttSec)
        {
            m_ServerTime = serverTimeSec + rttSec * 0.5 - ServerBufferSec;
            m_LocalTime = serverTimeSec + rttSec * 0.5 + LocalBufferSec;
        }

        public void Sync(double serverTimeSec, double rttSec)
        {
            double targetServer = serverTimeSec + rttSec * 0.5 - ServerBufferSec;
            double diff = targetServer - m_ServerTime;
            if (Math.Abs(diff) >= HardResetThresholdSec)
            {
                m_ServerTime = targetServer;
                m_LocalTime = serverTimeSec + rttSec * 0.5 + LocalBufferSec;
            }
            else
            {
                m_ServerTime += diff * AdjustmentRatio;
                double targetLocal = serverTimeSec + rttSec * 0.5 + LocalBufferSec;
                m_LocalTime += (targetLocal - m_LocalTime) * AdjustmentRatio;
            }
        }
    }

    [Serializable]
    public abstract class BufferedLinearInterpolator<T> where T : struct
    {
        public struct BufferedItem
        {
            public T Item;
            public int ItemId;
            public double TimeSent;

            public BufferedItem(T item, double timeSent)
            {
                Item = item;
                TimeSent = timeSent;
                ItemId = 0;
            }

            public BufferedItem(T item, double timeSent, int itemId)
            {
                Item = item;
                TimeSent = timeSent;
                ItemId = itemId;
            }
        }

        public float MaximumInterpolationTime = 0.1f;

        protected internal readonly List<BufferedItem> m_Buffer = new List<BufferedItem>(16);
        protected internal readonly Queue<BufferedItem> m_BufferQueue = new Queue<BufferedItem>(16);
        protected internal T m_CurrentInterpValue;
        protected internal T m_InterpEndValue;
        protected internal T m_InterpStartValue;

        private double m_StartTime;
        private double m_EndTime;
        private double m_CurrentTime;
        private int m_NextItemId;

        public void AddMeasurement(T newMeasurement, double sentTime)
        {
            var item = new BufferedItem(newMeasurement, sentTime, m_NextItemId++);
            m_Buffer.Add(item);
            m_BufferQueue.Enqueue(item);
            m_InterpStartValue = m_CurrentInterpValue;
            m_InterpEndValue = newMeasurement;
            m_StartTime = m_CurrentTime;
            m_EndTime = sentTime;
        }

        public void Clear()
        {
            m_Buffer.Clear();
            m_BufferQueue.Clear();
        }

        public T GetInterpolatedValue() => m_CurrentInterpValue;

        public void ResetTo(T targetValue, double serverTime)
        {
            m_Buffer.Clear();
            m_BufferQueue.Clear();
            m_CurrentInterpValue = targetValue;
            m_InterpStartValue = targetValue;
            m_InterpEndValue = targetValue;
            m_StartTime = serverTime;
            m_EndTime = serverTime;
            m_CurrentTime = serverTime;
        }

        public T Update(float deltaTime, NetworkTime serverTime)
        {
            return Update(deltaTime, serverTime.Time, serverTime.Time);
        }

        public T Update(float deltaTime, double renderTime, double serverTime)
        {
            m_CurrentTime = renderTime;
            if (m_Buffer.Count == 0)
            {
                return m_CurrentInterpValue;
            }

            double duration = Math.Max(0.0001, Math.Min(MaximumInterpolationTime > 0f ? MaximumInterpolationTime : 0.1, Math.Max(0.0001, m_EndTime - m_StartTime)));
            float t = Mathf.Clamp01((float)(deltaTime / duration));
            m_CurrentInterpValue = Interpolate(m_CurrentInterpValue, m_InterpEndValue, t);

            while (m_Buffer.Count > 16)
            {
                m_Buffer.RemoveAt(0);
            }
            while (m_BufferQueue.Count > 16)
            {
                m_BufferQueue.Dequeue();
            }

            return m_CurrentInterpValue;
        }

        protected abstract T Interpolate(T start, T end, float time);
        protected abstract T InterpolateUnclamped(T start, T end, float time);

        protected internal virtual T OnConvertTransformSpace(Transform transform, T item, bool inLocalSpace) => item;
    }

    public class BufferedLinearInterpolatorFloat : BufferedLinearInterpolator<float>
    {
        public BufferedLinearInterpolatorFloat() { }
        protected override float Interpolate(float start, float end, float time) => Mathf.Lerp(start, end, time);
        protected override float InterpolateUnclamped(float start, float end, float time) => Mathf.LerpUnclamped(start, end, time);
    }

    public class BufferedLinearInterpolatorVector3 : BufferedLinearInterpolator<Vector3>
    {
        public bool IsSlerp;
        public BufferedLinearInterpolatorVector3() { }
        protected override Vector3 Interpolate(Vector3 start, Vector3 end, float time) => IsSlerp ? Vector3.Slerp(start, end, time) : Vector3.Lerp(start, end, time);
        protected override Vector3 InterpolateUnclamped(Vector3 start, Vector3 end, float time) => IsSlerp ? Vector3.SlerpUnclamped(start, end, time) : Vector3.LerpUnclamped(start, end, time);
        protected internal override Vector3 OnConvertTransformSpace(Transform transform, Vector3 position, bool inLocalSpace)
        {
            if (transform == null) return position;
            return inLocalSpace ? transform.InverseTransformPoint(position) : transform.TransformPoint(position);
        }
    }

    public class BufferedLinearInterpolatorQuaternion : BufferedLinearInterpolator<Quaternion>
    {
        public bool IsSlerp = true;
        public BufferedLinearInterpolatorQuaternion() { }
        protected override Quaternion Interpolate(Quaternion start, Quaternion end, float time) => IsSlerp ? Quaternion.Slerp(start, end, time) : Quaternion.Lerp(start, end, time);
        protected override Quaternion InterpolateUnclamped(Quaternion start, Quaternion end, float time) => IsSlerp ? Quaternion.SlerpUnclamped(start, end, time) : Quaternion.LerpUnclamped(start, end, time);
        protected internal override Quaternion OnConvertTransformSpace(Transform transform, Quaternion rotation, bool inLocalSpace)
        {
            if (transform == null) return rotation;
            return inLocalSpace ? Quaternion.Inverse(transform.rotation) * rotation : transform.rotation * rotation;
        }
    }
}
