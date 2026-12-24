// MIT License - Copyright (c) 2026 Unbound Contributors

using System;
using System.Collections.Generic;
using UnityEngine;

namespace UnityEditor.TestTools.TestRunner.Api
{
    internal class CallbacksHolder : ScriptableSingleton<CallbacksHolder>
    {
        internal struct CallbackEntry
        {
            public ICallbacks Callback;
            public int Priority;
            public long Sequence;
        }

        private readonly List<CallbackEntry> m_Callbacks = new List<CallbackEntry>(8);
        private CallbackEntry[] m_Snapshot = Array.Empty<CallbackEntry>();
        private long m_NextSequence;

        public void Add(ICallbacks callback, int priority)
        {
            if (callback == null)
                return;

            for (int i = 0; i < m_Callbacks.Count; i++)
            {
                if (ReferenceEquals(m_Callbacks[i].Callback, callback))
                {
                    m_Callbacks[i] = new CallbackEntry
                    {
                        Callback = callback,
                        Priority = priority,
                        Sequence = m_Callbacks[i].Sequence
                    };
                    RebuildSnapshot();
                    return;
                }
            }

            m_Callbacks.Add(new CallbackEntry
            {
                Callback = callback,
                Priority = priority,
                Sequence = m_NextSequence++
            });
            RebuildSnapshot();
        }

        public void Remove(ICallbacks callback)
        {
            if (callback == null)
                return;

            bool removed = false;
            for (int i = m_Callbacks.Count - 1; i >= 0; i--)
            {
                if (ReferenceEquals(m_Callbacks[i].Callback, callback))
                {
                    m_Callbacks.RemoveAt(i);
                    removed = true;
                }
            }

            if (removed)
                RebuildSnapshot();
        }

        public void Clear()
        {
            m_Callbacks.Clear();
            m_Snapshot = Array.Empty<CallbackEntry>();
        }

        private void RebuildSnapshot()
        {
            if (m_Callbacks.Count == 0)
            {
                m_Snapshot = Array.Empty<CallbackEntry>();
                return;
            }

            // Stable descending priority order (ties broken by registration sequence ascending)
            m_Callbacks.Sort((a, b) =>
            {
                int cmp = b.Priority.CompareTo(a.Priority);
                return cmp != 0 ? cmp : a.Sequence.CompareTo(b.Sequence);
            });
            m_Snapshot = m_Callbacks.ToArray();
        }

        public void NotifyRunStarted(ITestAdaptor testsToRun)
        {
            var snapshot = m_Snapshot;
            for (int i = 0; i < snapshot.Length; i++)
            {
                try { snapshot[i].Callback.RunStarted(testsToRun); }
                catch (Exception ex) { Debug.LogException(ex); }
            }
        }

        public void NotifyRunFinished(ITestResultAdaptor result)
        {
            var snapshot = m_Snapshot;
            for (int i = 0; i < snapshot.Length; i++)
            {
                try { snapshot[i].Callback.RunFinished(result); }
                catch (Exception ex) { Debug.LogException(ex); }
            }
        }

        public void NotifyTestStarted(ITestAdaptor test)
        {
            var snapshot = m_Snapshot;
            for (int i = 0; i < snapshot.Length; i++)
            {
                try { snapshot[i].Callback.TestStarted(test); }
                catch (Exception ex) { Debug.LogException(ex); }
            }
        }

        public void NotifyTestFinished(ITestResultAdaptor result)
        {
            var snapshot = m_Snapshot;
            for (int i = 0; i < snapshot.Length; i++)
            {
                try { snapshot[i].Callback.TestFinished(result); }
                catch (Exception ex) { Debug.LogException(ex); }
            }
        }

        public void NotifyError(string message)
        {
            var snapshot = m_Snapshot;
            for (int i = 0; i < snapshot.Length; i++)
            {
                if (snapshot[i].Callback is IErrorCallbacks errCb)
                {
                    try { errCb.OnError(message); }
                    catch (Exception ex) { Debug.LogException(ex); }
                }
            }
        }
    }
}
