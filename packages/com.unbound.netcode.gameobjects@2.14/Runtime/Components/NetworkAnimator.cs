using System;
using System.Collections.Generic;
using Unity.Collections;
using UnityEngine;

namespace Unity.Netcode.Components
{
    [AddComponentMenu("Netcode/Network Animator")]
    [HelpURL("https://docs.unity3d.com/Packages/com.unity.netcode.gameobjects@latest/?subfolder=/manual/components/helper/networkanimator.html")]
    public class NetworkAnimator : NetworkBehaviour, ISerializationCallbackReceiver
    {
        public enum AuthorityModes
        {
            Server = 0,
            Owner = 1,
        }

        [Serializable]
        internal class AnimatorParameterEntry
        {
            public string name;
            public int NameHash;
            public bool Synchronize = true;
#if COM_UNITY_MODULES_ANIMATION
            public AnimatorControllerParameterType ParameterType;
#endif
        }

        [Serializable]
        internal class AnimatorParametersListContainer
        {
            public List<AnimatorParameterEntry> ParameterEntries = new List<AnimatorParameterEntry>();
        }

        [Serializable]
        internal class TransitionStateInfo
        {
            public bool IsCrossFadeExit;
            public int Layer;
            public int OriginatingState;
            public int DestinationState;
            public float TransitionDuration;
            public int TriggerNameHash;
            public int TransitionIndex;
        }

        private const byte k_MsgSetTrigger = 1;
        private const byte k_MsgResetTrigger = 2;
        private const byte k_MsgParameterAndLayerDelta = 3;

        [SerializeField] internal bool NetworkAnimatorExpanded = true;
        [SerializeField] public AuthorityModes AuthorityMode = AuthorityModes.Server;
#if COM_UNITY_MODULES_ANIMATION
        [SerializeField] private Animator m_Animator;
#endif
        [SerializeField] internal List<TransitionStateInfo> TransitionStateInfoList = new List<TransitionStateInfo>();
        [SerializeField] internal AnimatorParametersListContainer AnimatorParameterEntries = new AnimatorParametersListContainer();
        [SerializeField] internal bool AnimatorParametersExpanded;

        private readonly Dictionary<int, bool> m_SyncOverrides = new Dictionary<int, bool>();
        private NetworkManager m_CachedNetworkManager;

#if COM_UNITY_MODULES_ANIMATION
        private AnimatorControllerParameter[] m_CachedParameters;
        private float[] m_LastFloats;
        private int[] m_LastInts;
        private bool[] m_LastBools;
        private float[] m_LastLayerWeights;
        private int[] m_LastLayerStateHashes;

        public Animator Animator
        {
            get => m_Animator;
            set
            {
                m_Animator = value;
                CacheAnimatorLayout();
            }
        }
#endif

        public NetworkAnimator() { }

        protected virtual void Awake()
        {
#if COM_UNITY_MODULES_ANIMATION
            if (m_Animator == null)
            {
                m_Animator = GetComponent<Animator>();
            }
#endif
        }

        protected virtual void OnValidate()
        {
        }

        public bool IsServerAuthoritative() => AuthorityMode == AuthorityModes.Server && OnIsServerAuthoritative();

        protected virtual bool OnIsServerAuthoritative() => AuthorityMode == AuthorityModes.Server;

        internal bool CanCommitAnimator => IsSpawned && (NetworkManager != null && NetworkManager.DistributedAuthorityMode
            ? HasAuthority
            : (IsServerAuthoritative() ? IsServer : IsOwner));

        internal bool IsClientAuthoritativeFor(ulong senderClientId)
        {
            if (IsServerAuthoritative()) return senderClientId == NetworkManager.ServerClientId;
            return NetworkObject != null && senderClientId == NetworkObject.OwnerClientId;
        }

        private bool IsParameterSynchronized(int nameHash)
        {
            if (m_SyncOverrides.TryGetValue(nameHash, out bool over))
            {
                return over;
            }
            if (AnimatorParameterEntries != null && AnimatorParameterEntries.ParameterEntries != null)
            {
                var entries = AnimatorParameterEntries.ParameterEntries;
                for (int i = 0; i < entries.Count; i++)
                {
                    if (entries[i] != null && entries[i].NameHash == nameHash)
                    {
                        return entries[i].Synchronize;
                    }
                }
            }
            return true;
        }

        private void CacheAnimatorLayout()
        {
#if COM_UNITY_MODULES_ANIMATION
            if (m_Animator == null || m_Animator.runtimeAnimatorController == null)
            {
                m_CachedParameters = Array.Empty<AnimatorControllerParameter>();
                m_LastFloats = Array.Empty<float>();
                m_LastInts = Array.Empty<int>();
                m_LastBools = Array.Empty<bool>();
                m_LastLayerWeights = Array.Empty<float>();
                m_LastLayerStateHashes = Array.Empty<int>();
                return;
            }

            m_CachedParameters = m_Animator.parameters ?? Array.Empty<AnimatorControllerParameter>();
            int pCount = m_CachedParameters.Length;
            m_LastFloats = new float[pCount];
            m_LastInts = new int[pCount];
            m_LastBools = new bool[pCount];

            for (int i = 0; i < pCount; i++)
            {
                var p = m_CachedParameters[i];
                switch (p.type)
                {
                    case AnimatorControllerParameterType.Float:
                        m_LastFloats[i] = m_Animator.GetFloat(p.nameHash);
                        break;
                    case AnimatorControllerParameterType.Int:
                        m_LastInts[i] = m_Animator.GetInteger(p.nameHash);
                        break;
                    case AnimatorControllerParameterType.Bool:
                        m_LastBools[i] = m_Animator.GetBool(p.nameHash);
                        break;
                }
            }

            int layerCount = m_Animator.layerCount;
            m_LastLayerWeights = new float[layerCount];
            m_LastLayerStateHashes = new int[layerCount];
            for (int l = 0; l < layerCount; l++)
            {
                m_LastLayerWeights[l] = m_Animator.GetLayerWeight(l);
                m_LastLayerStateHashes[l] = m_Animator.GetCurrentAnimatorStateInfo(l).fullPathHash;
            }
#endif
        }

        public void EnableParameterSynchronization(int parameterNameHash, bool isEnabled)
        {
            m_SyncOverrides[parameterNameHash] = isEnabled;
        }

        public void EnableParameterSynchronization(string parameterName, bool isEnabled)
        {
#if COM_UNITY_MODULES_ANIMATION
            if (!string.IsNullOrEmpty(parameterName))
            {
                EnableParameterSynchronization(Animator.StringToHash(parameterName), isEnabled);
            }
#endif
        }

        public void SetTrigger(string triggerName)
        {
#if COM_UNITY_MODULES_ANIMATION
            if (!string.IsNullOrEmpty(triggerName))
            {
                SetTrigger(Animator.StringToHash(triggerName), true);
            }
#endif
        }

        public void SetTrigger(int hash, bool setTrigger = true)
        {
#if COM_UNITY_MODULES_ANIMATION
            if (IsSpawned && !CanCommitAnimator)
            {
                NetworkLog.LogWarning($"Peer lacks authority to call SetTrigger on NetworkAnimator '{name}'.");
                return;
            }

            if (m_Animator != null)
            {
                if (setTrigger) m_Animator.SetTrigger(hash);
                else m_Animator.ResetTrigger(hash);
            }
            if (IsSpawned && NetworkManager != null)
            {
                using var w = new FastBufferWriter(16, Allocator.Temp, 64);
                w.WriteByteSafe(setTrigger ? k_MsgSetTrigger : k_MsgResetTrigger);
                w.WriteValueSafe(in hash);
                NetworkManager.SendNetworkAnimatorState(this, w);
            }
#endif
        }

        public void ResetTrigger(string triggerName)
        {
#if COM_UNITY_MODULES_ANIMATION
            if (!string.IsNullOrEmpty(triggerName))
            {
                ResetTrigger(Animator.StringToHash(triggerName));
            }
#endif
        }

        public void ResetTrigger(int hash)
        {
            SetTrigger(hash, false);
        }

        internal void OnNetworkTickReplication()
        {
#if COM_UNITY_MODULES_ANIMATION
            if (!CanCommitAnimator || m_Animator == null || m_CachedNetworkManager == null) return;
            if (m_CachedParameters == null) CacheAnimatorLayout();
            if (m_CachedParameters == null) return;

            bool anyDirty = false;
            int pCount = m_CachedParameters.Length;
            for (int i = 0; i < pCount; i++)
            {
                var p = m_CachedParameters[i];
                if (p.type == AnimatorControllerParameterType.Trigger || !IsParameterSynchronized(p.nameHash)) continue;
                switch (p.type)
                {
                    case AnimatorControllerParameterType.Float:
                        if (Mathf.Abs(m_Animator.GetFloat(p.nameHash) - m_LastFloats[i]) > 0.0001f) anyDirty = true;
                        break;
                    case AnimatorControllerParameterType.Int:
                        if (m_Animator.GetInteger(p.nameHash) != m_LastInts[i]) anyDirty = true;
                        break;
                    case AnimatorControllerParameterType.Bool:
                        if (m_Animator.GetBool(p.nameHash) != m_LastBools[i]) anyDirty = true;
                        break;
                }
                if (anyDirty) break;
            }

            int layerCount = m_LastLayerWeights != null ? Math.Min(m_Animator.layerCount, m_LastLayerWeights.Length) : 0;
            if (!anyDirty)
            {
                for (int l = 0; l < layerCount; l++)
                {
                    if (Mathf.Abs(m_Animator.GetLayerWeight(l) - m_LastLayerWeights[l]) > 0.001f
                        || m_Animator.GetCurrentAnimatorStateInfo(l).fullPathHash != m_LastLayerStateHashes[l])
                    {
                        anyDirty = true;
                        break;
                    }
                }
            }

            if (!anyDirty) return;

            using var writer = new FastBufferWriter(128, Allocator.Temp, 4096);
            writer.WriteByteSafe(k_MsgParameterAndLayerDelta);
            WriteAnimatorSnapshot(writer, updateCache: true);
            m_CachedNetworkManager.SendNetworkAnimatorState(this, writer);
#endif
        }

#if COM_UNITY_MODULES_ANIMATION
        private void WriteAnimatorSnapshot(FastBufferWriter writer, bool updateCache)
        {
            if (m_Animator == null || m_CachedParameters == null)
            {
                int zero = 0;
                writer.WriteValueSafe(in zero);
                writer.WriteValueSafe(in zero);
                return;
            }

            int pCount = m_CachedParameters.Length;
            int syncCount = 0;
            for (int i = 0; i < pCount; i++)
            {
                var p = m_CachedParameters[i];
                if (p.type != AnimatorControllerParameterType.Trigger && IsParameterSynchronized(p.nameHash))
                {
                    syncCount++;
                }
            }

            writer.WriteValueSafe(in syncCount);
            for (int i = 0; i < pCount; i++)
            {
                var p = m_CachedParameters[i];
                if (p.type == AnimatorControllerParameterType.Trigger || !IsParameterSynchronized(p.nameHash)) continue;
                int hash = p.nameHash;
                byte pType = (byte)p.type;
                writer.WriteValueSafe(in hash);
                writer.WriteByteSafe(pType);
                switch (p.type)
                {
                    case AnimatorControllerParameterType.Float:
                        float fv = m_Animator.GetFloat(hash);
                        if (updateCache) m_LastFloats[i] = fv;
                        writer.WriteValueSafe(in fv);
                        break;
                    case AnimatorControllerParameterType.Int:
                        int iv = m_Animator.GetInteger(hash);
                        if (updateCache) m_LastInts[i] = iv;
                        writer.WriteValueSafe(in iv);
                        break;
                    case AnimatorControllerParameterType.Bool:
                        bool bv = m_Animator.GetBool(hash);
                        if (updateCache) m_LastBools[i] = bv;
                        writer.WriteValueSafe(in bv);
                        break;
                }
            }

            int layerCount = m_Animator.layerCount;
            writer.WriteValueSafe(in layerCount);
            for (int l = 0; l < layerCount; l++)
            {
                float w = m_Animator.GetLayerWeight(l);
                var st = m_Animator.GetCurrentAnimatorStateInfo(l);
                int stateHash = st.fullPathHash;
                float normTime = st.normalizedTime;
                if (updateCache && m_LastLayerWeights != null && l < m_LastLayerWeights.Length)
                {
                    m_LastLayerWeights[l] = w;
                    m_LastLayerStateHashes[l] = stateHash;
                }
                writer.WriteValueSafe(in w);
                writer.WriteValueSafe(in stateHash);
                writer.WriteValueSafe(in normTime);
            }
        }

        private void ReadAnimatorSnapshot(FastBufferReader reader)
        {
            if (m_Animator == null || !reader.TryBeginRead(4)) return;
            reader.ReadValue(out int paramCount);
            for (int i = 0; i < paramCount; i++)
            {
                reader.ReadValueSafe(out int hash);
                reader.ReadByteSafe(out byte pTypeByte);
                var pType = (AnimatorControllerParameterType)pTypeByte;
                switch (pType)
                {
                    case AnimatorControllerParameterType.Float:
                        reader.ReadValueSafe(out float fv);
                        m_Animator.SetFloat(hash, fv);
                        break;
                    case AnimatorControllerParameterType.Int:
                        reader.ReadValueSafe(out int iv);
                        m_Animator.SetInteger(hash, iv);
                        break;
                    case AnimatorControllerParameterType.Bool:
                        reader.ReadValueSafe(out bool bv);
                        m_Animator.SetBool(hash, bv);
                        break;
                }
            }

            if (!reader.TryBeginRead(4)) return;
            reader.ReadValue(out int layerCount);
            int maxLayers = m_Animator.layerCount;
            for (int l = 0; l < layerCount; l++)
            {
                reader.ReadValueSafe(out float weight);
                reader.ReadValueSafe(out int stateHash);
                reader.ReadValueSafe(out float normTime);
                if (l < maxLayers)
                {
                    m_Animator.SetLayerWeight(l, weight);
                    if (stateHash != 0 && m_Animator.GetCurrentAnimatorStateInfo(l).fullPathHash != stateHash)
                    {
                        m_Animator.Play(stateHash, l, normTime);
                    }
                }
            }
        }
#endif

        internal void ApplyRemoteAnimatorState(FastBufferReader reader)
        {
#if COM_UNITY_MODULES_ANIMATION
            if (m_Animator == null || !reader.TryBeginRead(1)) return;
            reader.ReadByte(out byte kind);
            if (kind == k_MsgSetTrigger || kind == k_MsgResetTrigger)
            {
                reader.ReadValueSafe(out int hash);
                if (kind == k_MsgSetTrigger) m_Animator.SetTrigger(hash);
                else m_Animator.ResetTrigger(hash);
            }
            else if (kind == k_MsgParameterAndLayerDelta)
            {
                ReadAnimatorSnapshot(reader);
            }
#endif
        }

        public override void OnNetworkSpawn()
        {
            base.OnNetworkSpawn();
            m_CachedNetworkManager = NetworkManager;
            CacheAnimatorLayout();
            m_CachedNetworkManager?.RegisterActiveAnimator(this);
        }

        public override void OnNetworkDespawn()
        {
            m_CachedNetworkManager?.UnregisterActiveAnimator(this);
            base.OnNetworkDespawn();
        }

        public override void OnDestroy()
        {
            m_CachedNetworkManager?.UnregisterActiveAnimator(this);
            base.OnDestroy();
        }

        protected override void OnSynchronize<T>(ref BufferSerializer<T> serializer)
        {
            base.OnSynchronize(ref serializer);
#if COM_UNITY_MODULES_ANIMATION
            if (serializer.IsWriter)
            {
                if (m_CachedParameters == null) CacheAnimatorLayout();
                WriteAnimatorSnapshot(serializer.GetFastBufferWriter(), updateCache: false);
            }
            else
            {
                ReadAnimatorSnapshot(serializer.GetFastBufferReader());
            }
#endif
        }

        public void OnBeforeSerialize()
        {
        }

        public void OnAfterDeserialize()
        {
            TransitionStateInfoList ??= new List<TransitionStateInfo>();
            AnimatorParameterEntries ??= new AnimatorParametersListContainer();
        }
    }
}
