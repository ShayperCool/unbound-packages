// Copyright (c) Unbound Contributors. Licensed under the MIT License.

using System.Collections.Generic;
using System.Threading;
using UnityEngine;

namespace Unity.Notifications.Android
{
    public class AndroidReceivedNotificationMainThreadDispatcher : MonoBehaviour
    {
        private static readonly object s_QueueLock = new object();
        private static List<AndroidNotificationIntentData> s_PendingQueue = new List<AndroidNotificationIntentData>();
        private static List<AndroidNotificationIntentData> s_DispatchBuffer = new List<AndroidNotificationIntentData>();
        private static int s_PendingCount;
        private static AndroidReceivedNotificationMainThreadDispatcher s_Instance;

        internal static AndroidReceivedNotificationMainThreadDispatcher Instance => s_Instance;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticState()
        {
            lock (s_QueueLock)
            {
                s_PendingQueue.Clear();
                s_DispatchBuffer.Clear();
                Volatile.Write(ref s_PendingCount, 0);
            }
            s_Instance = null;
        }

        internal static void EnsureInstance()
        {
            if (s_Instance != null)
                return;

            var go = new GameObject("AndroidReceivedNotificationMainThreadDispatcher");
            go.hideFlags = HideFlags.HideAndDontSave;
            DontDestroyOnLoad(go);
            s_Instance = go.AddComponent<AndroidReceivedNotificationMainThreadDispatcher>();
        }

        internal static void EnqueueNotification(AndroidNotificationIntentData data)
        {
            if (data == null)
                return;

            lock (s_QueueLock)
            {
                s_PendingQueue.Add(data);
                Volatile.Write(ref s_PendingCount, s_PendingQueue.Count);
            }
        }

        private void Awake()
        {
            if (s_Instance == null)
                s_Instance = this;
        }

        private void OnDestroy()
        {
            if (s_Instance == this)
                s_Instance = null;
        }

        public void Update()
        {
            if (Volatile.Read(ref s_PendingCount) == 0)
                return;

            List<AndroidNotificationIntentData> toDispatch;
            lock (s_QueueLock)
            {
                if (s_PendingQueue.Count == 0)
                {
                    Volatile.Write(ref s_PendingCount, 0);
                    return;
                }

                toDispatch = s_PendingQueue;
                s_PendingQueue = s_DispatchBuffer;
                s_DispatchBuffer = toDispatch;
                s_PendingQueue.Clear();
                Volatile.Write(ref s_PendingCount, 0);
            }

            try
            {
                int count = toDispatch.Count;
                for (int i = 0; i < count; i++)
                {
                    AndroidNotificationCenter.DispatchReceivedNotification(toDispatch[i]);
                }
            }
            finally
            {
                toDispatch.Clear();
            }
        }
    }
}
