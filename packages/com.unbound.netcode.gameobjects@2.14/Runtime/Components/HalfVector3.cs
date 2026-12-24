using System;
using Unity.Mathematics;
using UnityEngine;

namespace Unity.Netcode.Components
{
    [Serializable]
    public struct HalfVector3 : INetworkSerializable
    {
        [NonSerialized]
        public half3 Axis;
        [NonSerialized]
        public bool3 AxisToSynchronize;

        public half X => Axis.x;
        public half Y => Axis.y;
        public half Z => Axis.z;

        public HalfVector3(float x, float y, float z)
        {
            Axis = new half3(new half(x), new half(y), new half(z));
            AxisToSynchronize = new bool3(true, true, true);
        }

        public HalfVector3(float x, float y, float z, bool3 axisToSynchronize)
        {
            Axis = new half3(new half(x), new half(y), new half(z));
            AxisToSynchronize = axisToSynchronize;
        }

        public HalfVector3(Vector3 vector3) : this(vector3.x, vector3.y, vector3.z)
        {
        }

        public HalfVector3(Vector3 vector3, bool3 axisToSynchronize) : this(vector3.x, vector3.y, vector3.z, axisToSynchronize)
        {
        }

        public void UpdateFrom(ref Vector3 vector3)
        {
            Axis = new half3(new half(vector3.x), new half(vector3.y), new half(vector3.z));
        }

        public Vector3 ToVector3()
        {
            return new Vector3((float)Axis.x, (float)Axis.y, (float)Axis.z);
        }

        public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
        {
            ushort x = Axis.x.value;
            ushort y = Axis.y.value;
            ushort z = Axis.z.value;
            if (AxisToSynchronize.x || (!AxisToSynchronize.x && !AxisToSynchronize.y && !AxisToSynchronize.z))
            {
                serializer.SerializeValue(ref x);
                serializer.SerializeValue(ref y);
                serializer.SerializeValue(ref z);
            }
            else
            {
                if (AxisToSynchronize.x) serializer.SerializeValue(ref x);
                if (AxisToSynchronize.y) serializer.SerializeValue(ref y);
                if (AxisToSynchronize.z) serializer.SerializeValue(ref z);
            }
            if (serializer.IsReader)
            {
                Axis = new half3(new half { value = x }, new half { value = y }, new half { value = z });
            }
        }
    }

    [Serializable]
    public struct HalfVector4 : INetworkSerializable
    {
        [NonSerialized]
        public half4 Axis;

        public half X => Axis.x;
        public half Y => Axis.y;
        public half Z => Axis.z;
        public half W => Axis.w;

        public HalfVector4(float x, float y, float z, float w)
        {
            Axis = new half4(new half(x), new half(y), new half(z), new half(w));
        }

        public HalfVector4(Vector4 vector4) : this(vector4.x, vector4.y, vector4.z, vector4.w)
        {
        }

        public void UpdateFrom(ref Vector4 vector4)
        {
            Axis = new half4(new half(vector4.x), new half(vector4.y), new half(vector4.z), new half(vector4.w));
        }

        public void UpdateFrom(ref Quaternion quaternion)
        {
            Axis = new half4(new half(quaternion.x), new half(quaternion.y), new half(quaternion.z), new half(quaternion.w));
        }

        public Vector4 ToVector4() => new Vector4((float)Axis.x, (float)Axis.y, (float)Axis.z, (float)Axis.w);

        public Quaternion ToQuaternion() => new Quaternion((float)Axis.x, (float)Axis.y, (float)Axis.z, (float)Axis.w);

        public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
        {
            ushort x = Axis.x.value;
            ushort y = Axis.y.value;
            ushort z = Axis.z.value;
            ushort w = Axis.w.value;
            serializer.SerializeValue(ref x);
            serializer.SerializeValue(ref y);
            serializer.SerializeValue(ref z);
            serializer.SerializeValue(ref w);
            if (serializer.IsReader)
            {
                Axis = new half4(
                    new half { value = x },
                    new half { value = y },
                    new half { value = z },
                    new half { value = w });
            }
        }
    }

    [Serializable]
    public struct NetworkDeltaPosition : INetworkSerializable
    {
        public HalfVector3 HalfVector3;

        private Vector3 m_BasePosition;
        private Vector3 m_DeltaPosition;
        private int m_NetworkTick;

        public NetworkDeltaPosition(float x, float y, float z, int networkTick)
            : this(new Vector3(x, y, z), networkTick, new bool3(true, true, true))
        {
        }

        public NetworkDeltaPosition(float x, float y, float z, int networkTick, bool3 axisToSynchronize)
            : this(new Vector3(x, y, z), networkTick, axisToSynchronize)
        {
        }

        public NetworkDeltaPosition(Vector3 vector3, int networkTick)
            : this(vector3, networkTick, new bool3(true, true, true))
        {
        }

        public NetworkDeltaPosition(Vector3 vector3, int networkTick, bool3 axisToSynchronize)
        {
            m_BasePosition = new Vector3(Mathf.Floor(vector3.x), Mathf.Floor(vector3.y), Mathf.Floor(vector3.z));
            m_DeltaPosition = vector3 - m_BasePosition;
            HalfVector3 = new HalfVector3(m_DeltaPosition, axisToSynchronize);
            m_NetworkTick = networkTick;
        }

        public Vector3 GetConvertedDelta() => HalfVector3.ToVector3();
        public Vector3 GetCurrentBasePosition() => m_BasePosition;
        public Vector3 GetDeltaPosition() => m_DeltaPosition;
        public Vector3 GetFullPosition() => m_BasePosition + HalfVector3.ToVector3();

        public Vector3 ToVector3(int networkTick)
        {
            m_NetworkTick = networkTick;
            return GetFullPosition();
        }

        public void UpdateFrom(ref Vector3 vector3, int networkTick)
        {
            m_NetworkTick = networkTick;
            m_BasePosition = new Vector3(Mathf.Floor(vector3.x), Mathf.Floor(vector3.y), Mathf.Floor(vector3.z));
            m_DeltaPosition = vector3 - m_BasePosition;
            HalfVector3.UpdateFrom(ref m_DeltaPosition);
        }

        public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
        {
            int bx = (int)m_BasePosition.x;
            int by = (int)m_BasePosition.y;
            int bz = (int)m_BasePosition.z;
            serializer.SerializeValue(ref bx);
            serializer.SerializeValue(ref by);
            serializer.SerializeValue(ref bz);
            if (serializer.IsReader)
            {
                m_BasePosition = new Vector3(bx, by, bz);
            }
            HalfVector3.NetworkSerialize(serializer);
            if (serializer.IsReader)
            {
                m_DeltaPosition = HalfVector3.ToVector3();
            }
        }
    }
}
