// Copyright (c) Unbound Contributors. Licensed under the MIT License.

using System;
using UnityEngine;

namespace Unity.Notifications.iOS
{
    public enum QueryLastRespondedNotificationState
    {
        Pending = 0,
        NoRespondedNotification = 1,
        HaveRespondedNotification = 2,
    }

    public class QueryLastRespondedNotificationOp : CustomYieldInstruction
    {
        private readonly int m_CreatedFrame;
        private readonly bool m_CreatedInPlayMode;
        private QueryLastRespondedNotificationState m_State = QueryLastRespondedNotificationState.Pending;
        private iOSNotification m_Notification;
        private string m_ActionId;
        private string m_UserText;

        internal QueryLastRespondedNotificationOp()
        {
            m_CreatedInPlayMode = Application.isPlaying;
            m_CreatedFrame = m_CreatedInPlayMode ? Time.frameCount : -1;
        }

        internal void Complete(iOSNotification notification, string actionId, string userText)
        {
            m_Notification = notification;
            m_ActionId = actionId;
            m_UserText = userText;
            m_State = notification != null
                ? QueryLastRespondedNotificationState.HaveRespondedNotification
                : QueryLastRespondedNotificationState.NoRespondedNotification;
        }

        private void AdvanceEditorPlayModeFallback()
        {
#if !UNITY_IOS || UNITY_EDITOR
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

        public iOSNotification Notification
        {
            get
            {
                if (State == QueryLastRespondedNotificationState.Pending)
                    throw new InvalidOperationException("Operation has not completed yet");
                return m_Notification;
            }
        }

        public string ActionId
        {
            get
            {
                if (State == QueryLastRespondedNotificationState.Pending)
                    throw new InvalidOperationException("Operation has not completed yet");
                return m_ActionId;
            }
        }

        public string UserText
        {
            get
            {
                if (State == QueryLastRespondedNotificationState.Pending)
                    throw new InvalidOperationException("Operation has not completed yet");
                return m_UserText;
            }
        }
    }
}
