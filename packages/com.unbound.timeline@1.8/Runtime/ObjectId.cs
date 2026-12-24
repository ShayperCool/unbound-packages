// Copyright (c) Unbound Contributors. Licensed under the MIT License.
using System;

namespace UnityEngine.Timeline
{
    [Serializable]
    internal struct EntityId : IEquatable<EntityId>
    {
        [SerializeField]
        private int m_Value;

        public int value
        {
            get => m_Value;
            set => m_Value = value;
        }

        public EntityId(int value)
        {
            m_Value = value;
        }

        public bool Equals(EntityId other) => m_Value == other.m_Value;
        public override bool Equals(object obj) => obj is EntityId other && Equals(other);
        public override int GetHashCode() => m_Value;
        public static bool operator ==(EntityId a, EntityId b) => a.m_Value == b.m_Value;
        public static bool operator !=(EntityId a, EntityId b) => a.m_Value != b.m_Value;
    }

    [Serializable]
    internal struct ObjectId : IEquatable<ObjectId>
    {
        [SerializeField]
        private EntityId m_Data;

        public EntityId data
        {
            get => m_Data;
            set => m_Data = value;
        }

        public ObjectId(int instanceId)
        {
            m_Data = new EntityId(instanceId);
        }

        public static ObjectId FromObject(Object obj)
        {
            return new ObjectId(obj != null ? obj.GetInstanceID() : 0);
        }

        public bool Equals(ObjectId other) => m_Data.Equals(other.m_Data);
        public override bool Equals(object obj) => obj is ObjectId other && Equals(other);
        public override int GetHashCode() => m_Data.GetHashCode();
        public static bool operator ==(ObjectId a, ObjectId b) => a.Equals(b);
        public static bool operator !=(ObjectId a, ObjectId b) => !a.Equals(b);
    }
}
