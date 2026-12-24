// Copyright (c) Unbound Contributors. Licensed under the MIT License.

#if ENABLE_CLOUD_SERVICES_ANALYTICS
using System;

namespace UnityEngine.Analytics
{
    public class DataPrivacy
    {
        [Serializable]
        internal struct UserPostData
        {
            public string appid;
            public string userid;
            public long sessionid;
            public string platform;
            public uint platformid;
            public string sdk_ver;
            public bool debug_device;
            public string deviceid;
            public string plugin_ver;
        }

        [Serializable]
        internal struct TokenData
        {
            public string url;
            public string token;
        }

        public DataPrivacy()
        {
        }

        public static void FetchPrivacyUrl(Action<string> success, Action<string> failure = null)
        {
            // Clean-room offline-safe implementation: does not transmit telemetry to proprietary cloud endpoints.
            if (failure != null)
                failure("Data privacy URL service is unavailable in offline clean-room mode.");
        }
    }
}
#endif
