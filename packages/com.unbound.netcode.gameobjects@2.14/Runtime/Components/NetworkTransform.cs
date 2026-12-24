using System;
using UnityEngine;

namespace Unity.Netcode.Components
{
    [AddComponentMenu("Netcode/Network Transform")]
    [DisallowMultipleComponent]
    [HelpURL("https://docs.unity3d.com/Packages/com.unity.netcode.gameobjects@latest/?subfolder=/manual/components/helper/networktransform.html")]
    public class NetworkTransform : NetworkBehaviour
    {
        public const float PositionThresholdDefault = 0.001f;
        public const float RotAngleThresholdDefault = 0.01f;
        public const float ScaleThresholdDefault = 0.01f;

        public enum AuthorityModes
        {
            Server = 0,
            Owner = 1,
        }

        public enum InterpolationTypes
        {
            LegacyLerp = 0,
            Lerp = 1,
            SmoothDampening = 2,
        }

        public delegate void AddLogEntryHandler(ref NetworkTransformState networkTransformState, ulong targetClient, bool preUpdate = false);
        public delegate (Vector3, Quaternion, Vector3) OnClientRequestChangeDelegate(Vector3 pos, Quaternion rot, Vector3 scale);

        public struct NetworkTransformState : INetworkSerializable
        {
            internal ushort Flags;
            internal Vector3 Position;
            internal Quaternion Rotation;
            internal Vector3 Scale;
            internal int NetworkTick;
            internal int SerializedSize;
            internal bool ReliableUpdate;
            internal bool UnreliableSync;
            internal bool TeleportingNextFrame;

            private const ushort k_HasPosX = 1 << 0;
            private const ushort k_HasPosY = 1 << 1;
            private const ushort k_HasPosZ = 1 << 2;
            private const ushort k_HasRotX = 1 << 3;
            private const ushort k_HasRotY = 1 << 4;
            private const ushort k_HasRotZ = 1 << 5;
            private const ushort k_HasScaleX = 1 << 6;
            private const ushort k_HasScaleY = 1 << 7;
            private const ushort k_HasScaleZ = 1 << 8;
            private const ushort k_InLocalSpace = 1 << 9;
            private const ushort k_WasTeleported = 1 << 10;
            private const ushort k_UseInterpolation = 1 << 11;
            private const ushort k_UseSlerp = 1 << 12;
            private const ushort k_QuatSync = 1 << 13;
            private const ushort k_QuatComp = 1 << 14;
            private const ushort k_HalfFloat = 1 << 15;

            public bool HasPositionX => (Flags & k_HasPosX) != 0;
            public bool HasPositionY => (Flags & k_HasPosY) != 0;
            public bool HasPositionZ => (Flags & k_HasPosZ) != 0;
            public bool HasPositionChange => HasPositionX || HasPositionY || HasPositionZ;
            public bool HasRotAngleX => (Flags & k_HasRotX) != 0;
            public bool HasRotAngleY => (Flags & k_HasRotY) != 0;
            public bool HasRotAngleZ => (Flags & k_HasRotZ) != 0;
            public bool HasRotAngleChange => HasRotAngleX || HasRotAngleY || HasRotAngleZ;
            public bool HasScaleX => (Flags & k_HasScaleX) != 0;
            public bool HasScaleY => (Flags & k_HasScaleY) != 0;
            public bool HasScaleZ => (Flags & k_HasScaleZ) != 0;
            public bool HasScaleChange => HasScaleX || HasScaleY || HasScaleZ;
            public bool InLocalSpace => (Flags & k_InLocalSpace) != 0;
            public bool WasTeleported => (Flags & k_WasTeleported) != 0;
            public bool UseInterpolation => (Flags & k_UseInterpolation) != 0;
            public bool UsePositionSlerp => (Flags & k_UseSlerp) != 0;
            public bool QuaternionSync => (Flags & k_QuatSync) != 0;
            public bool QuaternionCompression => (Flags & k_QuatComp) != 0;
            public bool UseHalfFloatPrecision => (Flags & k_HalfFloat) != 0;
            public bool IsSynchronizing { get; internal set; }
            public bool IsTeleportingNextFrame => TeleportingNextFrame;
            public int LastSerializedSize => SerializedSize;

            public int GetNetworkTick() => NetworkTick;
            public Vector3 GetPosition() => Position;
            public Quaternion GetRotation() => Rotation;
            public Vector3 GetScale() => Scale;
            public bool IsReliableStateUpdate() => ReliableUpdate;
            public bool IsUnreliableFrameSync() => UnreliableSync;

            public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
            {
                int startPos = serializer.IsWriter ? serializer.GetFastBufferWriter().Position : serializer.GetFastBufferReader().Position;
                serializer.SerializeValue(ref Flags);
                serializer.SerializeValue(ref NetworkTick);
                if (HasPositionChange) serializer.SerializeValue(ref Position);
                if (HasRotAngleChange)
                {
                    if (QuaternionCompression)
                    {
                        uint comp = serializer.IsWriter ? QuaternionCompressor.CompressQuaternion(ref Rotation) : 0u;
                        serializer.SerializeValue(ref comp);
                        if (serializer.IsReader) QuaternionCompressor.DecompressQuaternion(ref Rotation, comp);
                    }
                    else
                    {
                        serializer.SerializeValue(ref Rotation);
                    }
                }
                if (HasScaleChange) serializer.SerializeValue(ref Scale);
                int endPos = serializer.IsWriter ? serializer.GetFastBufferWriter().Position : serializer.GetFastBufferReader().Position;
                SerializedSize = endPos - startPos;
            }
        }

        public static int InterpolationBufferTickOffset = 1;

        // Exact 33 serialized fields matching serialization-contract.json
        [SerializeField] internal bool NetworkTransformExpanded = true;
        public bool AutoOwnerAuthorityTickOffset = true;
        public InterpolationTypes PositionInterpolationType = InterpolationTypes.Lerp;
        public InterpolationTypes RotationInterpolationType = InterpolationTypes.Lerp;
        public InterpolationTypes ScaleInterpolationType = InterpolationTypes.LegacyLerp;
        public bool PositionLerpSmoothing = true;
        public float PositionMaxInterpolationTime = 0.1f;
        public bool RotationLerpSmoothing = true;
        public float RotationMaxInterpolationTime = 0.1f;
        public bool ScaleLerpSmoothing = true;
        public float ScaleMaxInterpolationTime = 0.1f;
        public AuthorityModes AuthorityMode = AuthorityModes.Server;
        public bool TickSyncChildren;
        public bool UseUnreliableDeltas;
        public bool SyncPositionX = true;
        public bool SyncPositionY = true;
        public bool SyncPositionZ = true;
        public bool SyncRotAngleX = true;
        public bool SyncRotAngleY = true;
        public bool SyncRotAngleZ = true;
        public bool SyncScaleX = true;
        public bool SyncScaleY = true;
        public bool SyncScaleZ = true;
        public float PositionThreshold = PositionThresholdDefault;
        public float RotAngleThreshold = RotAngleThresholdDefault;
        public float ScaleThreshold = ScaleThresholdDefault;
        public bool UseQuaternionSynchronization;
        public bool UseQuaternionCompression;
        public bool UseHalfFloatPrecision;
        public bool InLocalSpace;
        public bool SwitchTransformSpaceWhenParented;
        public bool Interpolate = true;
        public bool SlerpPosition;

        [NonSerialized]
        public OnClientRequestChangeDelegate OnClientRequestChange;

        protected AddLogEntryHandler m_AddLogEntry;
        protected NetworkManager m_CachedNetworkManager;

        private Vector3 m_LastSentPosition;
        private Quaternion m_LastSentRotation = Quaternion.identity;
        private Vector3 m_LastSentScale = Vector3.one;
        private bool m_HasSentInitial;
        private NetworkTransformState m_LastState;

        private readonly BufferedLinearInterpolatorVector3 m_PositionInterpolator = new BufferedLinearInterpolatorVector3();
        private readonly BufferedLinearInterpolatorQuaternion m_RotationInterpolator = new BufferedLinearInterpolatorQuaternion();
        private readonly BufferedLinearInterpolatorVector3 m_ScaleInterpolator = new BufferedLinearInterpolatorVector3();

        private bool m_HasRemoteTarget;
        private Vector3 m_TargetPos;
        private Quaternion m_TargetRot = Quaternion.identity;
        private Vector3 m_TargetScale = Vector3.one;

        public bool CanCommitToTransform { get; protected set; }
        protected bool PositionInLocalSpace => InLocalSpace || (SwitchTransformSpaceWhenParented && transform.parent != null);
        protected bool RotationInLocalSpace => InLocalSpace || (SwitchTransformSpaceWhenParented && transform.parent != null);

        public NetworkTransform() { }

        protected virtual void Awake()
        {
            Initialize();
        }

        protected void Initialize()
        {
            m_PositionInterpolator.MaximumInterpolationTime = PositionMaxInterpolationTime;
            m_PositionInterpolator.IsSlerp = SlerpPosition;
            m_RotationInterpolator.MaximumInterpolationTime = RotationMaxInterpolationTime;
            m_ScaleInterpolator.MaximumInterpolationTime = ScaleMaxInterpolationTime;
        }

        public bool IsServerAuthoritative() => AuthorityMode == AuthorityModes.Server && OnIsServerAuthoritative();

        protected virtual bool OnIsServerAuthoritative() => AuthorityMode == AuthorityModes.Server;

        private void UpdateAuthority()
        {
            if (NetworkManager != null && NetworkManager.DistributedAuthorityMode)
            {
                CanCommitToTransform = HasAuthority;
            }
            else if (IsServerAuthoritative())
            {
                CanCommitToTransform = IsServer;
            }
            else
            {
                CanCommitToTransform = IsOwner;
            }
        }

        internal bool IsClientAuthoritativeFor(ulong senderClientId)
        {
            if (IsServerAuthoritative()) return senderClientId == NetworkManager.ServerClientId;
            return NetworkObject != null && senderClientId == NetworkObject.OwnerClientId;
        }

        public override void OnNetworkSpawn()
        {
            base.OnNetworkSpawn();
            m_CachedNetworkManager = NetworkManager;
            UpdateAuthority();

            Vector3 pos = GetSpaceRelativePosition(false);
            Quaternion rot = GetSpaceRelativeRotation(false);
            Vector3 scale = GetScale(false);

            m_LastSentPosition = pos;
            m_LastSentRotation = rot;
            m_LastSentScale = scale;
            m_TargetPos = pos;
            m_TargetRot = rot;
            m_TargetScale = scale;
            m_HasSentInitial = true;
            m_HasRemoteTarget = false;

            double srvTime = m_CachedNetworkManager != null ? m_CachedNetworkManager.ServerTime.Time : 0.0;
            m_PositionInterpolator.ResetTo(pos, srvTime);
            m_RotationInterpolator.ResetTo(rot, srvTime);
            m_ScaleInterpolator.ResetTo(scale, srvTime);

            OnInitialize(ref m_LastState);
            m_CachedNetworkManager?.RegisterActiveTransform(this);
        }

        protected internal override void InternalOnNetworkPostSpawn()
        {
            base.InternalOnNetworkPostSpawn();
            UpdateAuthority();
        }

        protected internal override void InternalOnNetworkSessionSynchronized()
        {
            base.InternalOnNetworkSessionSynchronized();
            UpdateAuthority();
        }

        public override void OnNetworkDespawn()
        {
            m_CachedNetworkManager?.UnregisterActiveTransform(this);
            m_HasRemoteTarget = false;
            base.OnNetworkDespawn();
        }

        public override void OnDestroy()
        {
            m_CachedNetworkManager?.UnregisterActiveTransform(this);
            base.OnDestroy();
        }

        public override void OnGainedOwnership()
        {
            base.OnGainedOwnership();
            UpdateAuthority();
        }

        public override void OnLostOwnership()
        {
            base.OnLostOwnership();
            UpdateAuthority();
        }

        protected override void OnOwnershipChanged(ulong previous, ulong current)
        {
            base.OnOwnershipChanged(previous, current);
            UpdateAuthority();
        }

        public override void OnNetworkObjectParentChanged(NetworkObject parentNetworkObject)
        {
            base.OnNetworkObjectParentChanged(parentNetworkObject);
            m_LastSentPosition = GetSpaceRelativePosition(false);
            m_LastSentRotation = GetSpaceRelativeRotation(false);
            m_LastSentScale = GetScale(false);
        }

        public Vector3 GetSpaceRelativePosition(bool getCurrentState = false)
        {
            if (getCurrentState && !CanCommitToTransform && m_HasRemoteTarget) return m_TargetPos;
            return PositionInLocalSpace ? transform.localPosition : transform.position;
        }

        public Quaternion GetSpaceRelativeRotation(bool getCurrentState = false)
        {
            if (getCurrentState && !CanCommitToTransform && m_HasRemoteTarget) return m_TargetRot;
            return RotationInLocalSpace ? transform.localRotation : transform.rotation;
        }

        public Vector3 GetScale(bool getCurrentState = false)
        {
            if (getCurrentState && !CanCommitToTransform && m_HasRemoteTarget) return m_TargetScale;
            return transform.localScale;
        }

        public void SetMaxInterpolationBound(float maxInterpolationBound)
        {
            PositionMaxInterpolationTime = maxInterpolationBound;
            RotationMaxInterpolationTime = maxInterpolationBound;
            ScaleMaxInterpolationTime = maxInterpolationBound;
            m_PositionInterpolator.MaximumInterpolationTime = maxInterpolationBound;
            m_RotationInterpolator.MaximumInterpolationTime = maxInterpolationBound;
            m_ScaleInterpolator.MaximumInterpolationTime = maxInterpolationBound;
        }

        public static float GetTickLatency()
        {
            var nm = NetworkManager.Singleton;
            return nm != null && nm.NetworkTimeSystem != null ? nm.NetworkTimeSystem.TickLatency : 0f;
        }

        public static float GetTickLatencyInSeconds()
        {
            var nm = NetworkManager.Singleton;
            if (nm == null || nm.NetworkTickSystem == null) return 0f;
            return GetTickLatency() * nm.NetworkTickSystem.LocalTime.FixedDeltaTime;
        }

        public void Teleport(Vector3 newPosition, Quaternion newRotation, Vector3 newScale)
        {
            if (PositionInLocalSpace) transform.localPosition = newPosition;
            else transform.position = newPosition;

            if (RotationInLocalSpace) transform.localRotation = newRotation;
            else transform.rotation = newRotation;

            transform.localScale = newScale;

            m_LastSentPosition = newPosition;
            m_LastSentRotation = newRotation;
            m_LastSentScale = newScale;
            m_TargetPos = newPosition;
            m_TargetRot = newRotation;
            m_TargetScale = newScale;

            double srvTime = NetworkManager != null ? NetworkManager.ServerTime.Time : 0.0;
            m_PositionInterpolator.ResetTo(newPosition, srvTime);
            m_RotationInterpolator.ResetTo(newRotation, srvTime);
            m_ScaleInterpolator.ResetTo(newScale, srvTime);

            if (IsSpawned && CanCommitToTransform && NetworkManager != null)
            {
                byte flags = (byte)(0x01 | 0x02 | 0x04 | 0x08 | (PositionInLocalSpace ? 0x10 : 0)); // pos|rot|scale|teleport|local
                NetworkManager.SendNetworkTransformState(this, flags, newPosition, newRotation, newScale, srvTime, NetworkDelivery.ReliableSequenced);
            }
        }

        public void SetState(Vector3? posIn = null, Quaternion? rotIn = null, Vector3? scaleIn = null, bool teleportDisabled = true)
        {
            Vector3 pos = posIn ?? GetSpaceRelativePosition(false);
            Quaternion rot = rotIn ?? GetSpaceRelativeRotation(false);
            Vector3 scale = scaleIn ?? GetScale(false);

            if (!teleportDisabled)
            {
                Teleport(pos, rot, scale);
                return;
            }

            if (posIn.HasValue)
            {
                if (PositionInLocalSpace) transform.localPosition = pos;
                else transform.position = pos;
            }
            if (rotIn.HasValue)
            {
                if (RotationInLocalSpace) transform.localRotation = rot;
                else transform.rotation = rot;
            }
            if (scaleIn.HasValue)
            {
                transform.localScale = scale;
            }

            m_LastSentPosition = pos;
            m_LastSentRotation = rot;
            m_LastSentScale = scale;

            if (IsSpawned && CanCommitToTransform && NetworkManager != null)
            {
                byte flags = (byte)(0x01 | 0x02 | 0x04 | (PositionInLocalSpace ? 0x10 : 0));
                double srvTime = NetworkManager.ServerTime.Time;
                NetworkManager.SendNetworkTransformState(this, flags, pos, rot, scale, srvTime, UseUnreliableDeltas ? NetworkDelivery.UnreliableSequenced : NetworkDelivery.ReliableSequenced);
            }
        }

        internal void OnNetworkTickReplication()
        {
            if (!IsSpawned || !CanCommitToTransform || m_CachedNetworkManager == null) return;
            OnBeforeUpdateTransformState();

            Vector3 curPos = GetSpaceRelativePosition(false);
            Quaternion curRot = GetSpaceRelativeRotation(false);
            Vector3 curScale = GetScale(false);

            bool posDirty = (SyncPositionX && Mathf.Abs(curPos.x - m_LastSentPosition.x) >= PositionThreshold)
                || (SyncPositionY && Mathf.Abs(curPos.y - m_LastSentPosition.y) >= PositionThreshold)
                || (SyncPositionZ && Mathf.Abs(curPos.z - m_LastSentPosition.z) >= PositionThreshold);

            bool rotDirty = (SyncRotAngleX || SyncRotAngleY || SyncRotAngleZ)
                && Quaternion.Angle(curRot, m_LastSentRotation) >= RotAngleThreshold;

            bool scaleDirty = (SyncScaleX && Mathf.Abs(curScale.x - m_LastSentScale.x) >= ScaleThreshold)
                || (SyncScaleY && Mathf.Abs(curScale.y - m_LastSentScale.y) >= ScaleThreshold)
                || (SyncScaleZ && Mathf.Abs(curScale.z - m_LastSentScale.z) >= ScaleThreshold);

            if (!m_HasSentInitial || posDirty || rotDirty || scaleDirty)
            {
                m_HasSentInitial = true;
                m_LastSentPosition = curPos;
                m_LastSentRotation = curRot;
                m_LastSentScale = curScale;

                byte flags = 0;
                if (posDirty) flags |= 0x01;
                if (rotDirty) flags |= 0x02;
                if (scaleDirty) flags |= 0x04;
                if (PositionInLocalSpace) flags |= 0x10;

                double srvTime = m_CachedNetworkManager.ServerTime.Time;
                var delivery = UseUnreliableDeltas ? NetworkDelivery.UnreliableSequenced : NetworkDelivery.ReliableSequenced;
                m_CachedNetworkManager.SendNetworkTransformState(this, flags, curPos, curRot, curScale, srvTime, delivery);
            }
        }

        internal void ApplyRemoteTransformState(byte flags, Vector3 pos, Quaternion rot, Vector3 scale, double sentTime)
        {
            bool hasPos = (flags & 0x01) != 0;
            bool hasRot = (flags & 0x02) != 0;
            bool hasScale = (flags & 0x04) != 0;
            bool isTeleport = (flags & 0x08) != 0;

            Vector3 curPos = GetSpaceRelativePosition(false);
            Quaternion curRot = GetSpaceRelativeRotation(false);
            Vector3 curScale = GetScale(false);

            Vector3 nextPos = new Vector3(
                (hasPos && SyncPositionX) ? pos.x : curPos.x,
                (hasPos && SyncPositionY) ? pos.y : curPos.y,
                (hasPos && SyncPositionZ) ? pos.z : curPos.z);

            Quaternion nextRot = (hasRot && (SyncRotAngleX || SyncRotAngleY || SyncRotAngleZ)) ? rot : curRot;

            Vector3 nextScale = new Vector3(
                (hasScale && SyncScaleX) ? scale.x : curScale.x,
                (hasScale && SyncScaleY) ? scale.y : curScale.y,
                (hasScale && SyncScaleZ) ? scale.z : curScale.z);

            var oldState = m_LastState;
            m_LastState.Position = nextPos;
            m_LastState.Rotation = nextRot;
            m_LastState.Scale = nextScale;

            m_TargetPos = nextPos;
            m_TargetRot = nextRot;
            m_TargetScale = nextScale;
            m_HasRemoteTarget = true;

            if (!Interpolate || isTeleport)
            {
                ApplyTransformValues(nextPos, nextRot, nextScale);
                m_PositionInterpolator.ResetTo(nextPos, sentTime);
                m_RotationInterpolator.ResetTo(nextRot, sentTime);
                m_ScaleInterpolator.ResetTo(nextScale, sentTime);
            }
            else
            {
                m_PositionInterpolator.AddMeasurement(nextPos, sentTime);
                m_RotationInterpolator.AddMeasurement(nextRot, sentTime);
                m_ScaleInterpolator.AddMeasurement(nextScale, sentTime);
            }

            OnNetworkTransformStateUpdated(ref oldState, ref m_LastState);
            OnTransformUpdated();
        }

        internal void UpdateInterpolation(float deltaTime)
        {
            if (CanCommitToTransform || !m_HasRemoteTarget || !Interpolate) return;
            double srvTime = m_CachedNetworkManager != null ? m_CachedNetworkManager.ServerTime.Time : Time.realtimeSinceStartup;
            Vector3 p = m_PositionInterpolator.Update(deltaTime, srvTime, srvTime);
            Quaternion r = m_RotationInterpolator.Update(deltaTime, srvTime, srvTime);
            Vector3 s = m_ScaleInterpolator.Update(deltaTime, srvTime, srvTime);
            ApplyTransformValues(p, r, s);
            OnUpdate();
        }

        private void ApplyTransformValues(Vector3 pos, Quaternion rot, Vector3 scale)
        {
            if (PositionInLocalSpace) transform.localPosition = pos;
            else transform.position = pos;

            if (RotationInLocalSpace) transform.localRotation = rot;
            else transform.rotation = rot;

            transform.localScale = scale;
        }

        protected internal void ApplyAuthoritativeState()
        {
            if (m_HasRemoteTarget)
            {
                ApplyTransformValues(m_TargetPos, m_TargetRot, m_TargetScale);
            }
        }

        protected NetworkDeltaPosition GetHalfPositionState()
        {
            int tick = NetworkManager != null ? NetworkManager.LocalTime.Tick : 0;
            return new NetworkDeltaPosition(GetSpaceRelativePosition(false), tick);
        }

        protected int GetStateId(ref NetworkTransformState state) => state.NetworkTick;

        protected override void OnSynchronize<T>(ref BufferSerializer<T> serializer)
        {
            base.OnSynchronize(ref serializer);
            Vector3 pos = GetSpaceRelativePosition(false);
            Quaternion rot = GetSpaceRelativeRotation(false);
            Vector3 scale = GetScale(false);
            serializer.SerializeValue(ref pos);
            serializer.SerializeValue(ref rot);
            serializer.SerializeValue(ref scale);
            if (serializer.IsReader)
            {
                ApplyTransformValues(pos, rot, scale);
                m_TargetPos = pos;
                m_TargetRot = rot;
                m_TargetScale = scale;
                m_HasRemoteTarget = true;
            }
        }

        protected virtual void OnInitialize(ref NetworkTransformState replicatedState) { }
        protected virtual void OnInitialize(ref NetworkVariable<NetworkTransformState> replicatedState) { }
        protected virtual void OnAuthorityPushTransformState(ref NetworkTransformState networkTransformState) { }
        protected virtual void OnBeforeUpdateTransformState() { }
        protected virtual void OnNetworkTransformStateUpdated(ref NetworkTransformState oldState, ref NetworkTransformState newState) { }
        protected virtual void OnTransformUpdated() { }
        public virtual void OnUpdate() { }
        public virtual void OnFixedUpdate() { }
    }
}
