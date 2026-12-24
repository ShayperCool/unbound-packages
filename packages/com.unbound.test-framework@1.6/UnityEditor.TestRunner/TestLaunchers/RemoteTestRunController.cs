// MIT License - Copyright (c) 2026 Unbound Contributors

using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Networking.PlayerConnection;

namespace UnityEditor.TestRunner.TestLaunchers
{
    internal class RemoteTestRunController : ScriptableSingleton<RemoteTestRunController>
    {
        internal enum MessageType
        {
            RunStarted = 0,
            RunFinished = 1,
            TestStarted = 2,
            TestFinished = 3,
            PlayerHeartbeat = 4
        }

        [Serializable]
        internal class Message
        {
            public MessageType Type;

            [NonSerialized]
            public MessageEventArgs MessageArgs;
        }

        [SerializeField]
        private bool isRunning;

        [SerializeField]
        private bool m_RegisteredConnectionCallbacks;

        [SerializeField]
        private int m_HearbeatTimeOut;

        [SerializeField]
        private List<Message> m_IncomingMessages = new List<Message>();

        [SerializeField]
        private bool m_RegisteredMessageCallback;

        internal bool IsRunning
        {
            get => isRunning;
            set => isRunning = value;
        }

        internal int HeartbeatTimeout
        {
            get => m_HearbeatTimeOut;
            set => m_HearbeatTimeOut = value;
        }

        internal void EnqueueMessage(MessageType type, MessageEventArgs args)
        {
            m_IncomingMessages.Add(new Message { Type = type, MessageArgs = args });
        }

        internal void ClearMessages()
        {
            m_IncomingMessages.Clear();
        }

        internal void MarkCallbacksRegistered(bool connectionRegistered, bool messageRegistered)
        {
            m_RegisteredConnectionCallbacks = connectionRegistered;
            m_RegisteredMessageCallback = messageRegistered;
        }
    }
}
