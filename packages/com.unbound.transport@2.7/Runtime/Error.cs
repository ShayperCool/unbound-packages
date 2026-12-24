// Copyright (c) Unbound Contributors. Licensed under the MIT License.

namespace Unity.Networking.Transport.Error
{
    public enum DisconnectReason : byte
    {
        Default = 0,
        Timeout = 1,
        MaxConnectionAttempts = 2,
        ClosedByRemote = 3,
        AuthenticationFailure = 6,
        ProtocolError = 7,
        Count = 8,
        HostNotFound = 9
    }

    public enum StatusCode : int
    {
        Success = 0,
        NetworkIdMismatch = -1,
        NetworkVersionMismatch = -2,
        NetworkStateMismatch = -3,
        NetworkPacketOverflow = -4,
        NetworkSendQueueFull = -5,
        NetworkHeaderInvalid = -6,
        NetworkDriverParallelForErr = -7,
        NetworkSendHandleInvalid = -8,
        NetworkArgumentMismatch = -9,
        NetworkReceiveQueueFull = -10,
        NetworkSocketError = -11
    }
}
