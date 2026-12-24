// Copyright (c) Unbound Contributors. Licensed under the MIT License.

using System;

namespace Unity.Services.Analytics.Internal
{
    internal sealed class SessionManager
    {
        private string _sessionId;

        public SessionManager()
        {
            _sessionId = Guid.NewGuid().ToString("D");
        }

        public string SessionId => _sessionId;

        public void StartNewSession()
        {
            _sessionId = Guid.NewGuid().ToString("D");
        }
    }
}
