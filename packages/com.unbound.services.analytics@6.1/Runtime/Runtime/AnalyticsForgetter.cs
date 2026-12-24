// Copyright (c) Unbound Contributors. Licensed under the MIT License.

using System;
using System.Text;

namespace Unity.Services.Analytics.Internal
{
    internal sealed class AnalyticsForgetter : IDisposable
    {
        private const string PendingDeletionPrefsKey = "com.unbound.services.analytics.pending_deletion_user";

        private readonly PlayerPrefsPersistence _persistence;
        private readonly WebRequestHelper _webRequestHelper;
        private readonly string _endpointUrl;
        private bool _deletionRequested;

        public AnalyticsForgetter(
            PlayerPrefsPersistence persistence,
            WebRequestHelper webRequestHelper,
            string endpointUrl)
        {
            _persistence = persistence;
            _webRequestHelper = webRequestHelper;
            _endpointUrl = endpointUrl;
            _deletionRequested = !string.IsNullOrEmpty(_persistence?.GetString(PendingDeletionPrefsKey, null));
        }

        public bool DeletionInProgress => _deletionRequested;

        public void AttemptToForget(string userId, string sessionId)
        {
            _deletionRequested = true;
            string safeUserId = userId ?? string.Empty;
            _persistence?.SetString(PendingDeletionPrefsKey, safeUserId);
            _persistence?.Save();

            if (!string.IsNullOrEmpty(_endpointUrl) && _webRequestHelper != null && !_webRequestHelper.IsBusy)
            {
                string payloadJson = "{\"eventList\":[{\"eventName\":\"ddnaForgetMe\",\"userID\":\"" +
                    EscapeSimple(safeUserId) + "\",\"sessionID\":\"" + EscapeSimple(sessionId ?? string.Empty) + "\"}]}";
                byte[] bytes = Encoding.UTF8.GetBytes(payloadJson);
                _webRequestHelper.SendJsonPost(_endpointUrl, bytes, bytes.Length, (success, _) =>
                {
                    if (success)
                    {
                        ResetStatus();
                    }
                });
            }
        }

        public void ResetStatus()
        {
            _deletionRequested = false;
            _persistence?.DeleteKey(PendingDeletionPrefsKey);
            _persistence?.Save();
        }

        public void Dispose()
        {
            _webRequestHelper?.Dispose();
        }

        private static string EscapeSimple(string value)
        {
            var sb = new StringBuilder(value.Length + 8);
            for (int i = 0; i < value.Length; i++)
            {
                char c = value[i];
                switch (c)
                {
                    case '\\': sb.Append("\\\\"); break;
                    case '"': sb.Append("\\\""); break;
                    case '\b': sb.Append("\\b"); break;
                    case '\f': sb.Append("\\f"); break;
                    case '\n': sb.Append("\\n"); break;
                    case '\r': sb.Append("\\r"); break;
                    case '\t': sb.Append("\\t"); break;
                    default:
                        if (c < 0x20)
                        {
                            sb.Append("\\u");
                            sb.Append(((int)c).ToString("x4"));
                        }
                        else
                        {
                            sb.Append(c);
                        }
                        break;
                }
            }
            return sb.ToString();
        }
    }
}
