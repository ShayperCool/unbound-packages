// Copyright (c) Unbound Contributors. Licensed under the MIT License.

using System;
using System.Collections.Generic;
using System.Threading;

namespace Unity.Notifications.iOS
{
    public class AuthorizationRequest : IDisposable
    {
#if UNITY_IOS && !UNITY_EDITOR
        private static readonly object s_Lock = new object();
        private static readonly Dictionary<int, AuthorizationRequest> s_Pending = new Dictionary<int, AuthorizationRequest>();
        private static int s_NextRequestId;

        private readonly int m_RequestId;
#endif
        private bool m_Disposed;
        private bool m_IsFinished;

        public bool IsFinished
        {
            get => Volatile.Read(ref m_IsFinished);
            internal set => Volatile.Write(ref m_IsFinished, value);
        }

        public bool Granted { get; internal set; }
        public string Error { get; internal set; }
        public string DeviceToken { get; internal set; }

        public static bool RegisteredForRemoteNotifications
        {
            get
            {
#if UNITY_IOS && !UNITY_EDITOR
                return iOSNotificationsWrapper.IsRegisteredForRemoteNotifications();
#else
                return false;
#endif
            }
        }

        public AuthorizationRequest(AuthorizationOption authorizationOption, bool registerForRemoteNotifications)
        {
            Volatile.Write(ref m_IsFinished, false);
            Granted = false;
            Error = null;
            DeviceToken = null;

#if UNITY_IOS && !UNITY_EDITOR
            m_RequestId = Interlocked.Increment(ref s_NextRequestId);
            lock (s_Lock)
            {
                s_Pending[m_RequestId] = this;
            }
            iOSNotificationsWrapper.EnsureCallbacksRegistered();
            iOSNotificationsWrapper.RequestAuthorization(
                m_RequestId,
                (int)authorizationOption,
                registerForRemoteNotifications);
#endif
        }

#if UNITY_IOS && !UNITY_EDITOR
        internal static void CompleteRequest(int requestId, bool granted, string error, string deviceToken)
        {
            AuthorizationRequest req;
            lock (s_Lock)
            {
                if (!s_Pending.TryGetValue(requestId, out req))
                    return;
                s_Pending.Remove(requestId);
            }

            if (req == null || req.m_Disposed)
                return;

            req.Granted = granted;
            req.Error = error;
            req.DeviceToken = deviceToken;
            Volatile.Write(ref req.m_IsFinished, true);
        }

        internal static void ResetStaticState()
        {
            lock (s_Lock)
            {
                s_Pending.Clear();
            }
        }
#endif

        public static void UnregisterForRemoteNotifications()
        {
#if UNITY_IOS && !UNITY_EDITOR
            iOSNotificationsWrapper.UnregisterForRemoteNotifications();
#endif
        }

        ~AuthorizationRequest()
        {
            Dispose(false);
        }

        public void Dispose()
        {
            Dispose(true);
            GC.SuppressFinalize(this);
        }

        private void Dispose(bool disposing)
        {
            if (m_Disposed)
                return;
            m_Disposed = true;

#if UNITY_IOS && !UNITY_EDITOR
            lock (s_Lock)
            {
                s_Pending.Remove(m_RequestId);
            }
#endif
        }
    }
}
