using System;
using System.Collections.Generic;
using UnityEngine;

namespace Unity.Netcode.Components
{
    public class ComponentController : NetworkBehaviour
    {
        [Serializable]
        internal class ComponentEntry
        {
            public string name;
            public bool InvertEnabled;
            public float EnableDelay;
            public float DisableDelay;
            public UnityEngine.Object Component;
        }

        [SerializeField] public bool StartEnabled = true;
        [SerializeField] internal List<ComponentEntry> Components = new List<ComponentEntry>();

        private bool m_EnabledState = true;

        public bool EnabledState => m_EnabledState;

        public ComponentController() { }

        private void Awake()
        {
            m_EnabledState = StartEnabled;
            OnAwake();
        }

        protected virtual void OnAwake() { }
        protected virtual void OnValidate() { }
        protected virtual bool OnHasAuthority() => HasAuthority;

        public override void OnNetworkSpawn()
        {
            base.OnNetworkSpawn();
            ApplyEnabledState(m_EnabledState);
        }

        protected override void OnNetworkPostSpawn()
        {
            base.OnNetworkPostSpawn();
        }

        public override void OnDestroy()
        {
            base.OnDestroy();
        }

        public void SetEnabled(bool isEnabled)
        {
            m_EnabledState = isEnabled;
            ApplyEnabledState(isEnabled);
        }

        private void ApplyEnabledState(bool isEnabled)
        {
            if (Components == null) return;
            for (int i = 0; i < Components.Count; i++)
            {
                var entry = Components[i];
                if (entry == null || entry.Component == null) continue;
                bool target = entry.InvertEnabled ? !isEnabled : isEnabled;
                if (entry.Component is Behaviour b) b.enabled = target;
#if COM_UNITY_MODULES_PHYSICS
                else if (entry.Component is Collider c) c.enabled = target;
#endif
                else if (entry.Component is Renderer r) r.enabled = target;
            }
        }

        protected override void OnSynchronize<T>(ref BufferSerializer<T> serializer)
        {
            base.OnSynchronize(ref serializer);
            serializer.SerializeValue(ref m_EnabledState);
            if (serializer.IsReader)
            {
                ApplyEnabledState(m_EnabledState);
            }
        }
    }
}
