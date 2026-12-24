using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Unity.Services.Core.Internal;
using UnityEngine.Scripting;

namespace Unity.Services.Qos.Internal
{
    [RequireImplementors]
    public interface IQosResults : IServiceComponent
    {
        Task<IList<QosResult>> GetSortedQosResultsAsync(string service, IList<string> regions);
    }

    public struct QosResult
    {
        public string Region;
        public int AverageLatencyMs;
        public float PacketLossPercent;
    }
}

namespace Unity.Services.Vivox.Internal
{
    [RequireImplementors]
    public interface IVivox : IServiceComponent
    {
        void RegisterTokenProvider(IVivoxTokenProviderInternal tokenProvider);
    }

    public interface IVivoxTokenProviderInternal
    {
        Task<string> GetTokenAsync(
            string issuer = null,
            TimeSpan? expiration = null,
            string userUri = null,
            string action = null,
            string conferenceUri = null,
            string fromUserUri = null,
            string realm = null);
    }
}

namespace Unity.Services.Wire.Internal
{
    public struct ChannelToken
    {
        public string ChannelName;
        public string Token;
    }

    public interface IChannel : IDisposable
    {
        event Action<string> MessageReceived;
        event Action<byte[]> BinaryMessageReceived;
        event Action KickReceived;
        event Action<SubscriptionState> NewStateReceived;
        event Action<string> ErrorReceived;

        Task SubscribeAsync();
        Task UnsubscribeAsync();
    }

    public interface IChannelTokenProvider
    {
        Task<ChannelToken> GetTokenAsync();
    }

    [RequireImplementors]
    public interface IWire : IServiceComponent
    {
        IChannel CreateChannel(IChannelTokenProvider tokenProvider);
    }

    public enum SubscriptionState
    {
        Unsubscribed = 0,
        Synced = 1,
        Unsynced = 2,
        Error = 3,
        Subscribing = 4
    }
}
