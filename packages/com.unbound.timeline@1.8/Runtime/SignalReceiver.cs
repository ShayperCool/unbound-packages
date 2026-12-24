// Copyright (c) Unbound Contributors. Licensed under the MIT License.
using System;
using System.Collections.Generic;
using UnityEngine.Events;
using UnityEngine.Playables;

namespace UnityEngine.Timeline
{
    [TimelineHelpURL(typeof(SignalReceiver))]
    public class SignalReceiver : MonoBehaviour, INotificationReceiver
    {
        [Serializable]
        private class EventKeyValue
        {
            [SerializeField]
            private List<SignalAsset> m_Signals = new List<SignalAsset>();

            [SerializeField]
            private List<UnityEvent> m_Events = new List<UnityEvent>();

            public List<SignalAsset> signals => m_Signals ?? (m_Signals = new List<SignalAsset>());
            public List<UnityEvent> events => m_Events ?? (m_Events = new List<UnityEvent>());

            public bool TryGetValue(SignalAsset key, out UnityEvent value)
            {
                if (m_Signals != null && m_Events != null)
                {
                    int count = m_Signals.Count;
                    for (int i = 0; i < count; i++)
                    {
                        if (ReferenceEquals(m_Signals[i], key))
                        {
                            value = i < m_Events.Count ? m_Events[i] : null;
                            return true;
                        }
                    }
                }
                value = null;
                return false;
            }

            public int IndexOf(SignalAsset key)
            {
                if (m_Signals == null)
                    return -1;
                int count = m_Signals.Count;
                for (int i = 0; i < count; i++)
                {
                    if (ReferenceEquals(m_Signals[i], key))
                        return i;
                }
                return -1;
            }

            public void Append(SignalAsset key, UnityEvent value)
            {
                signals.Add(key);
                events.Add(value);
            }

            public void RemoveAt(int idx)
            {
                signals.RemoveAt(idx);
                events.RemoveAt(idx);
            }
        }

        [SerializeField]
        private EventKeyValue m_Events = new EventKeyValue();

        private EventKeyValue Events => m_Events ?? (m_Events = new EventKeyValue());

        public void OnNotify(Playable origin, INotification notification, object context)
        {
            if (notification is SignalEmitter emitter)
            {
                var signal = emitter.asset;
                if (signal != null && m_Events != null && m_Events.TryGetValue(signal, out var reaction) && reaction != null)
                {
                    reaction.Invoke();
                }
            }
        }

        public void AddReaction(SignalAsset asset, UnityEvent reaction)
        {
            if (asset == null)
                throw new ArgumentNullException(nameof(asset), "An empty key cannot be added to a SignalReceiver.");

            var ev = Events;
            if (ev.IndexOf(asset) >= 0)
                throw new ArgumentException($"SignalAsset '{asset.name}' is already registered in this SignalReceiver.", nameof(asset));

            ev.Append(asset, reaction);
        }

        public int AddEmptyReaction(UnityEvent reaction)
        {
            var ev = Events;
            ev.Append(null, reaction);
            return ev.events.Count - 1;
        }

        public void Remove(SignalAsset asset)
        {
            var ev = Events;
            int idx = ev.IndexOf(asset);
            if (idx < 0)
                throw new ArgumentException("The SignalAsset is not registered with this receiver.", nameof(asset));
            ev.RemoveAt(idx);
        }

        public IEnumerable<SignalAsset> GetRegisteredSignals()
        {
            return Events.signals;
        }

        public UnityEvent GetReaction(SignalAsset key)
        {
            if (key == null || m_Events == null)
                return null;
            return m_Events.TryGetValue(key, out var reaction) ? reaction : null;
        }

        public int Count()
        {
            return Events.signals.Count;
        }

        public void ChangeSignalAtIndex(int idx, SignalAsset newKey)
        {
            var ev = Events;
            if (idx < 0 || idx >= ev.signals.Count)
                throw new IndexOutOfRangeException();

            if (ReferenceEquals(ev.signals[idx], newKey))
                return;

            if (newKey != null)
            {
                int existing = ev.IndexOf(newKey);
                if (existing >= 0 && existing != idx)
                    throw new ArgumentException($"SignalAsset '{newKey.name}' is already registered in this SignalReceiver.", nameof(newKey));
            }

            ev.signals[idx] = newKey;
        }

        public void RemoveAtIndex(int idx)
        {
            var ev = Events;
            if (idx < 0 || idx >= ev.signals.Count)
                throw new IndexOutOfRangeException();
            ev.RemoveAt(idx);
        }

        public void ChangeReactionAtIndex(int idx, UnityEvent reaction)
        {
            var ev = Events;
            if (idx < 0 || idx >= ev.events.Count)
                throw new IndexOutOfRangeException();
            ev.events[idx] = reaction;
        }

        public UnityEvent GetReactionAtIndex(int idx)
        {
            var ev = Events;
            if (idx < 0 || idx >= ev.events.Count)
                throw new IndexOutOfRangeException();
            return ev.events[idx];
        }

        public SignalAsset GetSignalAssetAtIndex(int idx)
        {
            var ev = Events;
            if (idx < 0 || idx >= ev.signals.Count)
                throw new IndexOutOfRangeException();
            return ev.signals[idx];
        }
    }
}
