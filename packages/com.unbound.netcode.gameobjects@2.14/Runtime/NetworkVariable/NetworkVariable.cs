using System;
using UnityEngine;

namespace Unity.Netcode
{
    [Serializable]
    [GenerateSerializationForGenericParameter(0)]
    public class NetworkVariable<T> : NetworkVariableBase
    {
        public delegate void OnValueChangedDelegate(T previousValue, T newValue);
        public delegate bool CheckExceedsDirtinessThresholdDelegate(in T previousValue, in T newValue);

        [NonSerialized]
        public OnValueChangedDelegate OnValueChanged;

        [NonSerialized]
        public CheckExceedsDirtinessThresholdDelegate CheckExceedsDirtinessThreshold;

        private T m_InternalValue;
        private T m_PreviousValue;
        private bool m_IsDirty = true;

        public NetworkVariable(
            T value = default,
            NetworkVariableReadPermission readPerm = DefaultReadPerm,
            NetworkVariableWritePermission writePerm = DefaultWritePerm)
            : base(readPerm, writePerm)
        {
            m_InternalValue = value;
            m_PreviousValue = value;
            m_IsDirty = true;
        }

        public virtual T Value
        {
            get => m_InternalValue;
            set
            {
                if (m_NetworkBehaviour != null && m_NetworkBehaviour.IsSpawned)
                {
                    var nm = m_NetworkBehaviour.NetworkManager;
                    if (nm != null && !CanClientWrite(nm.LocalClientId))
                    {
                        NetworkLog.LogWarning($"Client {nm.LocalClientId} does not have write permission to NetworkVariable<{typeof(T).Name}> on {m_NetworkBehaviour.name}.");
                        return;
                    }
                }

                if (NetworkVariableSerialization<T>.AreEqual(ref m_InternalValue, ref value))
                {
                    return;
                }

                T prev = m_InternalValue;
                m_InternalValue = value;
                m_IsDirty = true;
                MarkNetworkBehaviourDirty();
                OnValueChanged?.Invoke(prev, m_InternalValue);
            }
        }

        public bool CheckDirtyState(bool forceCheck = false)
        {
            if (forceCheck || !NetworkVariableSerialization<T>.AreEqual(ref m_InternalValue, ref m_PreviousValue))
            {
                m_IsDirty = true;
                MarkNetworkBehaviourDirty();
                return true;
            }
            return m_IsDirty;
        }

        public override bool IsDirty() => m_IsDirty;

        public override void SetDirty(bool isDirty)
        {
            m_IsDirty = isDirty;
            if (isDirty)
            {
                MarkNetworkBehaviourDirty();
            }
        }

        public override void ResetDirty()
        {
            m_IsDirty = false;
            NetworkVariableSerialization<T>.Duplicate(in m_InternalValue, ref m_PreviousValue);
        }

        public override bool ExceedsDirtinessThreshold()
        {
            if (CheckExceedsDirtinessThreshold != null)
            {
                return CheckExceedsDirtinessThreshold(in m_PreviousValue, in m_InternalValue);
            }
            return true;
        }

        public override void OnInitialize()
        {
            base.OnInitialize();
        }

        public void Reset(T value = default)
        {
            m_InternalValue = value;
            m_PreviousValue = value;
            m_IsDirty = false;
        }

        public override void WriteDelta(FastBufferWriter writer)
        {
            NetworkVariableSerialization<T>.WriteDelta(writer, ref m_InternalValue, ref m_PreviousValue);
        }

        public override void WriteField(FastBufferWriter writer)
        {
            NetworkVariableSerialization<T>.Write(writer, ref m_InternalValue);
        }

        public override void ReadField(FastBufferReader reader)
        {
            NetworkVariableSerialization<T>.Read(reader, ref m_InternalValue);
            NetworkVariableSerialization<T>.Duplicate(in m_InternalValue, ref m_PreviousValue);
            m_IsDirty = false;
        }

        public override void ReadDelta(FastBufferReader reader, bool keepDirtyDelta)
        {
            T prev = m_InternalValue;
            NetworkVariableSerialization<T>.ReadDelta(reader, ref m_InternalValue);
            if (keepDirtyDelta)
            {
                m_IsDirty = true;
                MarkNetworkBehaviourDirty();
            }
            else
            {
                NetworkVariableSerialization<T>.Duplicate(in m_InternalValue, ref m_PreviousValue);
                m_IsDirty = false;
            }
            OnValueChanged?.Invoke(prev, m_InternalValue);
        }

        public override void Dispose()
        {
            OnValueChanged = null;
            CheckExceedsDirtinessThreshold = null;
            base.Dispose();
        }
    }

    [Serializable]
    [GenerateSerializationForGenericParameter(0)]
    public class AnticipatedNetworkVariable<T> : NetworkVariableBase
    {
        public delegate void OnAuthoritativeValueChangedDelegate(AnticipatedNetworkVariable<T> variable, in T previousValue, in T newValue);
        public delegate T SmoothDelegate(T authoritativeValue, T anticipatedValue, float amount);

        [SerializeField]
        private NetworkVariable<T> m_AuthoritativeValue;

        [SerializeField]
        public StaleDataHandling StaleDataHandling;

        [NonSerialized]
        public OnAuthoritativeValueChangedDelegate OnAuthoritativeValueChanged;

        public event NetworkVariable<T>.CheckExceedsDirtinessThresholdDelegate CheckExceedsDirtinessThreshold
        {
            add { if (m_AuthoritativeValue != null) m_AuthoritativeValue.CheckExceedsDirtinessThreshold += value; }
            remove { if (m_AuthoritativeValue != null) m_AuthoritativeValue.CheckExceedsDirtinessThreshold -= value; }
        }

        private T m_AnticipatedValue;
        private T m_PreviousAnticipatedValue;
        private bool m_HasAnticipated;
        private bool m_ShouldReanticipate;

        private bool m_IsSmoothing;
        private T m_SmoothFrom;
        private T m_SmoothTo;
        private float m_SmoothDuration;
        private float m_SmoothElapsed;
        private SmoothDelegate m_SmoothFunc;

        public T AuthoritativeValue
        {
            get => m_AuthoritativeValue.Value;
            set
            {
                T prev = m_AuthoritativeValue.Value;
                m_AuthoritativeValue.Value = value;
                m_AnticipatedValue = value;
                m_HasAnticipated = false;
                if (!NetworkVariableSerialization<T>.AreEqual(ref prev, ref value))
                {
                    OnAuthoritativeValueChanged?.Invoke(this, in prev, in value);
                }
            }
        }

        public T PreviousAnticipatedValue => m_PreviousAnticipatedValue;
        public bool ShouldReanticipate => m_ShouldReanticipate;
        public T Value => m_HasAnticipated || m_IsSmoothing ? m_AnticipatedValue : m_AuthoritativeValue.Value;

        public AnticipatedNetworkVariable(T value = default, StaleDataHandling staleDataHandling = StaleDataHandling.Ignore)
            : base(DefaultReadPerm, DefaultWritePerm)
        {
            m_AuthoritativeValue = new NetworkVariable<T>(value, DefaultReadPerm, DefaultWritePerm);
            StaleDataHandling = staleDataHandling;
            m_AnticipatedValue = value;
            m_PreviousAnticipatedValue = value;
        }

        public void Anticipate(T value)
        {
            m_PreviousAnticipatedValue = Value;
            m_AnticipatedValue = value;
            m_HasAnticipated = true;
            m_IsSmoothing = false;
        }

        public void Smooth(in T from, in T to, float durationSeconds, SmoothDelegate how)
        {
            if (how == null || durationSeconds <= 0f)
            {
                m_AnticipatedValue = to;
                m_IsSmoothing = false;
                return;
            }
            m_SmoothFrom = from;
            m_SmoothTo = to;
            m_SmoothDuration = durationSeconds;
            m_SmoothElapsed = 0f;
            m_SmoothFunc = how;
            m_IsSmoothing = true;
        }

        public void Update()
        {
            if (!m_IsSmoothing || m_SmoothFunc == null) return;
            m_SmoothElapsed += Time.deltaTime;
            float t = Mathf.Clamp01(m_SmoothElapsed / m_SmoothDuration);
            m_AnticipatedValue = m_SmoothFunc(m_SmoothTo, m_SmoothFrom, t);
            if (t >= 1f)
            {
                m_IsSmoothing = false;
                m_HasAnticipated = false;
            }
        }

        public override void OnInitialize()
        {
            m_AuthoritativeValue?.Initialize(m_NetworkBehaviour);
            base.OnInitialize();
        }

        public override bool IsDirty() => m_AuthoritativeValue != null && m_AuthoritativeValue.IsDirty();
        public override void ResetDirty() => m_AuthoritativeValue?.ResetDirty();
        public override bool ExceedsDirtinessThreshold() => m_AuthoritativeValue == null || m_AuthoritativeValue.ExceedsDirtinessThreshold();
        public override void WriteDelta(FastBufferWriter writer) => m_AuthoritativeValue?.WriteDelta(writer);
        public override void WriteField(FastBufferWriter writer) => m_AuthoritativeValue?.WriteField(writer);

        public override void ReadField(FastBufferReader reader)
        {
            m_AuthoritativeValue.ReadField(reader);
            m_AnticipatedValue = m_AuthoritativeValue.Value;
            m_PreviousAnticipatedValue = m_AnticipatedValue;
            m_HasAnticipated = false;
        }

        public override void ReadDelta(FastBufferReader reader, bool keepDirtyDelta)
        {
            T prev = m_AuthoritativeValue.Value;
            m_AuthoritativeValue.ReadDelta(reader, keepDirtyDelta);
            T next = m_AuthoritativeValue.Value;
            m_ShouldReanticipate = StaleDataHandling == StaleDataHandling.Reanticipate && m_HasAnticipated;
            m_AnticipatedValue = next;
            m_HasAnticipated = false;
            OnAuthoritativeValueChanged?.Invoke(this, in prev, in next);
        }

        public override void Dispose()
        {
            m_AuthoritativeValue?.Dispose();
            OnAuthoritativeValueChanged = null;
            m_SmoothFunc = null;
            base.Dispose();
        }
    }
}
