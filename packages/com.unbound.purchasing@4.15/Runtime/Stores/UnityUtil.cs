// Clean-room Unbound implementation of UnityEngine.Purchasing.Extension.UnityUtil (MIT License)

using System;
using System.Collections;
using System.Collections.Generic;

namespace UnityEngine.Purchasing.Extension
{
    [HideInInspector]
    [AddComponentMenu("")]
    internal class UnityUtil : MonoBehaviour
    {
        private readonly List<Action> m_Scheduled = new List<Action>();
        private readonly List<Action> m_Active = new List<Action>();
        private readonly object m_Lock = new object();
        private volatile bool m_HasWork;

        public void RunOnMainThread(Action runnable)
        {
            if (runnable == null)
                return;
            lock (m_Lock)
            {
                m_Scheduled.Add(runnable);
                m_HasWork = true;
            }
        }

        public void InitiateCoroutine(IEnumerator start)
        {
            if (start != null)
                StartCoroutine(start);
        }

        private void Update()
        {
            if (!m_HasWork)
                return;

            lock (m_Lock)
            {
                m_Active.Clear();
                m_Active.AddRange(m_Scheduled);
                m_Scheduled.Clear();
                m_HasWork = false;
            }

            for (int i = 0; i < m_Active.Count; i++)
            {
                try
                {
                    m_Active[i]?.Invoke();
                }
                catch (Exception ex)
                {
                    Debug.LogException(ex);
                }
            }
            m_Active.Clear();
        }
    }
}
