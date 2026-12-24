// Copyright (c) Unbound Contributors. Licensed under the MIT License.

using System;
using UnityEngine;
#if UNITY_ANDROID
using Unity.Notifications.Android;
#else
using Unity.Notifications.iOS;
#endif

namespace Unity.Notifications
{
    public enum QueryLastRespondedNotificationState
    {
        Pending = 0,
        NoRespondedNotification = 1,
        HaveRespondedNotification = 2,
    }

    public class QueryLastRespondedNotificationOp : CustomYieldInstruction
    {
#if UNITY_ANDROID
        private readonly int m_CreatedFrame;
        private readonly bool m_CreatedInPlayMode;
        private QueryLastRespondedNotificationState m_State = QueryLastRespondedNotificationState.Pending;
        private Notification m_Notification;

        internal QueryLastRespondedNotificationOp()
        {
            m_CreatedInPlayMode = Application.isPlaying;
            m_CreatedFrame = m_CreatedInPlayMode ? Time.frameCount : -1;
#if !UNITY_EDITOR
            var intent = AndroidNotificationCenter.GetLastNotificationIntent();
            if (intent != null)
            {
                m_Notification = Notification.FromAndroid(intent);
                m_State = QueryLastRespondedNotificationState.HaveRespondedNotification;
            }
            else
            {
                m_State = QueryLastRespondedNotificationState.NoRespondedNotification;
            }
#endif
        }

        private void AdvanceEditorPlayModeFallback()
        {
#if UNITY_EDITOR
            if (m_State == QueryLastRespondedNotificationState.Pending &&
                m_CreatedInPlayMode &&
                Application.isPlaying &&
                Time.frameCount != m_CreatedFrame)
            {
                m_State = QueryLastRespondedNotificationState.NoRespondedNotification;
            }
#endif
        }

        public QueryLastRespondedNotificationState State
        {
            get
            {
                AdvanceEditorPlayModeFallback();
                return m_State;
            }
        }

        public override bool keepWaiting
        {
            get
            {
                AdvanceEditorPlayModeFallback();
                return m_State == QueryLastRespondedNotificationState.Pending;
            }
        }

        public Notification Notification
        {
            get
            {
                if (State != QueryLastRespondedNotificationState.HaveRespondedNotification)
                    throw new InvalidOperationException("Operation does not have a valid notification");
                return m_Notification;
            }
        }
#else
        private readonly iOS.QueryLastRespondedNotificationOp m_IosOp;

        internal QueryLastRespondedNotificationOp(iOS.QueryLastRespondedNotificationOp iosOp)
        {
            m_IosOp = iosOp;
        }

        public QueryLastRespondedNotificationState State
        {
            get
            {
                if (m_IosOp == null)
                    return QueryLastRespondedNotificationState.NoRespondedNotification;
                return (QueryLastRespondedNotificationState)(int)m_IosOp.State;
            }
        }

        public override bool keepWaiting => m_IosOp != null && m_IosOp.keepWaiting;

        public Notification Notification
        {
            get
            {
                if (State != QueryLastRespondedNotificationState.HaveRespondedNotification)
                    throw new InvalidOperationException("Operation does not have a valid notification");
                return Notification.FromiOS(m_IosOp.Notification);
            }
        }
#endif
    }
}
