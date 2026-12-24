// Clean-room Unbound implementation of Purchasing.Utilities (MIT License)

using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Threading;
using UnityEngine;

[assembly: InternalsVisibleTo("Unity.Purchasing")]
[assembly: InternalsVisibleTo("Unity.Purchasing.Stores")]
[assembly: InternalsVisibleTo("Unity.Purchasing.Codeless")]

namespace Purchasing.Utilities
{
    public static class StoreKitSelector
    {
        public static bool forceStoreKit1;
        private static bool? s_CachedUseStoreKit1;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticState()
        {
            s_CachedUseStoreKit1 = null;
        }

        public static bool UseStoreKit1()
        {
            if (s_CachedUseStoreKit1.HasValue)
                return s_CachedUseStoreKit1.Value;

            bool useSk1 = forceStoreKit1;
#if UNITY_IOS && !UNITY_EDITOR
            // StoreKit 2 requires iOS 15.0+; fallback to StoreKit 1 on older OS versions.
            if (!useSk1)
            {
                string os = SystemInfo.operatingSystem ?? string.Empty;
                int major = ParseIosMajorVersion(os);
                if (major > 0 && major < 15)
                    useSk1 = true;
            }
#endif
            s_CachedUseStoreKit1 = useSk1;
            return useSk1;
        }

#if UNITY_IOS && !UNITY_EDITOR
        private static int ParseIosMajorVersion(string os)
        {
            for (int i = 0; i < os.Length; i++)
            {
                if (char.IsDigit(os[i]))
                {
                    int val = 0;
                    while (i < os.Length && char.IsDigit(os[i]))
                    {
                        val = val * 10 + (os[i] - '0');
                        i++;
                    }
                    return val;
                }
            }
            return 0;
        }
#endif
    }

    internal class MonoBehaviourUtil : MonoBehaviour
    {
        private static readonly object s_Lock = new object();
        private static readonly Queue<Action> s_MainThreadQueue = new Queue<Action>();
        private static volatile MonoBehaviourUtil s_Instance;
        private static volatile int s_MainThreadId = -1;
        private static volatile SynchronizationContext s_MainSyncContext;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            lock (s_Lock)
            {
                s_MainThreadQueue.Clear();
            }
            s_Instance = null;
            s_MainThreadId = Thread.CurrentThread.ManagedThreadId;
            s_MainSyncContext = SynchronizationContext.Current;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void EnsureDispatcherOnMainThread()
        {
            s_MainThreadId = Thread.CurrentThread.ManagedThreadId;
            if (s_MainSyncContext == null)
                s_MainSyncContext = SynchronizationContext.Current;

            if (s_Instance == null && Application.isPlaying)
            {
                var go = new GameObject("UnboundPurchasingDispatcher");
                go.hideFlags = HideFlags.HideAndDontSave;
                DontDestroyOnLoad(go);
                s_Instance = go.AddComponent<MonoBehaviourUtil>();
            }
        }

        internal static void RunOnMainThread(Action action)
        {
            if (action == null)
                return;

            // If already on the main thread and no queued work precedes us, run synchronously.
            if (s_MainThreadId != -1 && Thread.CurrentThread.ManagedThreadId == s_MainThreadId)
            {
                DrainQueue();
                try
                {
                    action();
                }
                catch (Exception ex)
                {
                    Debug.LogException(ex);
                }
                return;
            }

            if (!ReferenceEquals(s_Instance, null))
            {
                lock (s_Lock)
                {
                    s_MainThreadQueue.Enqueue(action);
                }
                return;
            }

            // Fallback when not playing (e.g. EditMode tests) or before BeforeSceneLoad: post to captured SynchronizationContext.
            var syncCtx = s_MainSyncContext;
            if (syncCtx != null)
            {
                syncCtx.Post(state =>
                {
                    try { ((Action)state)(); }
                    catch (Exception ex) { Debug.LogException(ex); }
                }, action);
                return;
            }

            lock (s_Lock)
            {
                s_MainThreadQueue.Enqueue(action);
            }
        }

        private static void DrainQueue()
        {
            while (true)
            {
                Action next = null;
                lock (s_Lock)
                {
                    if (s_MainThreadQueue.Count > 0)
                        next = s_MainThreadQueue.Dequeue();
                }
                if (next == null)
                    break;
                try
                {
                    next();
                }
                catch (Exception ex)
                {
                    Debug.LogException(ex);
                }
            }
        }

        private void Update()
        {
            DrainQueue();
        }

        private void OnDestroy()
        {
            if (ReferenceEquals(s_Instance, this))
                s_Instance = null;
        }
    }
}
