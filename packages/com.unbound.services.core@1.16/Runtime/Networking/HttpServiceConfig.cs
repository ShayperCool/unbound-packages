using System;
using Unity.Services.Core.Networking.Internal;

namespace Unity.Services.Core.Networking
{
    [Serializable]
    internal struct HttpServiceConfig
    {
        public string ServiceId;
        public string BaseUrl;

        [NonSerialized]
        public HttpOptions DefaultOptions;
    }
}
