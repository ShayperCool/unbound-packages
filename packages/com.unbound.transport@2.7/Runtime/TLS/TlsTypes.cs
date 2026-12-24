// Copyright (c) Unbound Contributors. Licensed under the MIT License.

using System;
using Unity.Collections;
using Unity.Collections.LowLevel.Unsafe;
using UnityEngine;

namespace Unity.Networking.Transport.TLS
{
    [Serializable]
    public unsafe struct FixedPEMString
    {
        public const int MaxLength = 16383;

        [SerializeField]
        private int m_Length;
        private fixed byte m_Bytes[MaxLength + 1];

        public int Length => m_Length;

        public FixedPEMString(string pem)
        {
            m_Length = 0;
            if (string.IsNullOrEmpty(pem))
                return;

            int len = pem.Length;
            if (len > MaxLength)
                throw new ArgumentException($"PEM string length ({len}) exceeds MaxLength ({MaxLength}).", nameof(pem));

            for (int i = 0; i < len; i++)
                m_Bytes[i] = (byte)(pem[i] & 0x7F);
            m_Bytes[len] = 0;
            m_Length = len;
        }

        internal static FixedPEMString FromFixedString(ref FixedString4096Bytes fs)
        {
            FixedPEMString result = default;
            int len = fs.Length;
            if (len > 0)
            {
                if (len > MaxLength) len = MaxLength;
                UnsafeUtility.MemCpy(result.m_Bytes, fs.GetUnsafePtr(), len);
                result.m_Bytes[len] = 0;
                result.m_Length = len;
            }
            return result;
        }

        internal string ToManagedString()
        {
            if (m_Length <= 0) return string.Empty;
            fixed (byte* p = m_Bytes)
            {
                return System.Text.Encoding.ASCII.GetString(p, m_Length);
            }
        }
    }

    public enum SecureClientAuthPolicy : uint
    {
        None = 0,
        Optional = 1,
        Required = 2
    }

    [Serializable]
    public struct SecureNetworkProtocolParameter : INetworkParameter
    {
        public FixedString512Bytes Hostname;
        public FixedPEMString CACertificate;
        public FixedPEMString Certificate;
        public FixedPEMString PrivateKey;
        public SecureClientAuthPolicy ClientAuthenticationPolicy;

        public bool Validate()
        {
            // Either client config (Hostname non-empty) or server config (Certificate & PrivateKey non-empty)
            if (Certificate.Length > 0 || PrivateKey.Length > 0)
                return Certificate.Length > 0 && PrivateKey.Length > 0;
            return Hostname.Length > 0;
        }
    }

    public static class SecureParameterExtensions
    {
        public static SecureNetworkProtocolParameter GetSecureParameters(this ref NetworkSettings settings)
        {
            if (settings.TryGet(out SecureNetworkProtocolParameter param))
                return param;
            return default;
        }

        public static ref NetworkSettings WithSecureClientParameters(
            this ref NetworkSettings settings,
            string serverName)
        {
            var param = new SecureNetworkProtocolParameter
            {
                Hostname = new FixedString512Bytes(serverName ?? string.Empty)
            };
            settings.AddRawParameterStruct(ref param);
            return ref settings;
        }

        public static ref NetworkSettings WithSecureClientParameters(
            this ref NetworkSettings settings,
            string caCertificate,
            string serverName)
        {
            var param = new SecureNetworkProtocolParameter
            {
                Hostname = new FixedString512Bytes(serverName ?? string.Empty),
                CACertificate = new FixedPEMString(caCertificate)
            };
            settings.AddRawParameterStruct(ref param);
            return ref settings;
        }

        public static ref NetworkSettings WithSecureClientParameters(
            this ref NetworkSettings settings,
            string certificate,
            string privateKey,
            string caCertificate,
            string serverName)
        {
            var param = new SecureNetworkProtocolParameter
            {
                Hostname = new FixedString512Bytes(serverName ?? string.Empty),
                CACertificate = new FixedPEMString(caCertificate),
                Certificate = new FixedPEMString(certificate),
                PrivateKey = new FixedPEMString(privateKey)
            };
            settings.AddRawParameterStruct(ref param);
            return ref settings;
        }

        public static ref NetworkSettings WithSecureClientParameters(
            this ref NetworkSettings settings,
            ref FixedString512Bytes serverName)
        {
            var param = new SecureNetworkProtocolParameter
            {
                Hostname = serverName
            };
            settings.AddRawParameterStruct(ref param);
            return ref settings;
        }

        public static ref NetworkSettings WithSecureClientParameters(
            this ref NetworkSettings settings,
            ref FixedString4096Bytes caCertificate,
            ref FixedString512Bytes serverName)
        {
            var param = new SecureNetworkProtocolParameter
            {
                Hostname = serverName,
                CACertificate = FixedPEMString.FromFixedString(ref caCertificate)
            };
            settings.AddRawParameterStruct(ref param);
            return ref settings;
        }

        public static ref NetworkSettings WithSecureClientParameters(
            this ref NetworkSettings settings,
            ref FixedString4096Bytes certificate,
            ref FixedString4096Bytes privateKey,
            ref FixedString4096Bytes caCertificate,
            ref FixedString512Bytes serverName)
        {
            var param = new SecureNetworkProtocolParameter
            {
                Hostname = serverName,
                CACertificate = FixedPEMString.FromFixedString(ref caCertificate),
                Certificate = FixedPEMString.FromFixedString(ref certificate),
                PrivateKey = FixedPEMString.FromFixedString(ref privateKey)
            };
            settings.AddRawParameterStruct(ref param);
            return ref settings;
        }

        public static ref NetworkSettings WithSecureClientParameters(
            this ref NetworkSettings settings,
            ref FixedPEMString caCertificate,
            ref FixedString512Bytes serverName)
        {
            var param = new SecureNetworkProtocolParameter
            {
                Hostname = serverName,
                CACertificate = caCertificate
            };
            settings.AddRawParameterStruct(ref param);
            return ref settings;
        }

        public static ref NetworkSettings WithSecureClientParameters(
            this ref NetworkSettings settings,
            ref FixedPEMString certificate,
            ref FixedPEMString privateKey,
            ref FixedPEMString caCertificate,
            ref FixedString512Bytes serverName)
        {
            var param = new SecureNetworkProtocolParameter
            {
                Hostname = serverName,
                CACertificate = caCertificate,
                Certificate = certificate,
                PrivateKey = privateKey
            };
            settings.AddRawParameterStruct(ref param);
            return ref settings;
        }

        public static ref NetworkSettings WithSecureServerParameters(
            this ref NetworkSettings settings,
            string certificate,
            string privateKey)
        {
            var param = new SecureNetworkProtocolParameter
            {
                Certificate = new FixedPEMString(certificate),
                PrivateKey = new FixedPEMString(privateKey),
                ClientAuthenticationPolicy = SecureClientAuthPolicy.None
            };
            settings.AddRawParameterStruct(ref param);
            return ref settings;
        }

        public static ref NetworkSettings WithSecureServerParameters(
            this ref NetworkSettings settings,
            string certificate,
            string privateKey,
            string caCertificate,
            string clientName,
            SecureClientAuthPolicy clientAuthenticationPolicy = SecureClientAuthPolicy.Required)
        {
            var param = new SecureNetworkProtocolParameter
            {
                Hostname = new FixedString512Bytes(clientName ?? string.Empty),
                CACertificate = new FixedPEMString(caCertificate),
                Certificate = new FixedPEMString(certificate),
                PrivateKey = new FixedPEMString(privateKey),
                ClientAuthenticationPolicy = clientAuthenticationPolicy
            };
            settings.AddRawParameterStruct(ref param);
            return ref settings;
        }

        public static ref NetworkSettings WithSecureServerParameters(
            this ref NetworkSettings settings,
            ref FixedString4096Bytes certificate,
            ref FixedString4096Bytes privateKey)
        {
            var param = new SecureNetworkProtocolParameter
            {
                Certificate = FixedPEMString.FromFixedString(ref certificate),
                PrivateKey = FixedPEMString.FromFixedString(ref privateKey),
                ClientAuthenticationPolicy = SecureClientAuthPolicy.None
            };
            settings.AddRawParameterStruct(ref param);
            return ref settings;
        }

        public static ref NetworkSettings WithSecureServerParameters(
            this ref NetworkSettings settings,
            ref FixedString4096Bytes certificate,
            ref FixedString4096Bytes privateKey,
            ref FixedString4096Bytes caCertificate,
            ref FixedString512Bytes clientName,
            SecureClientAuthPolicy clientAuthenticationPolicy = SecureClientAuthPolicy.Required)
        {
            var param = new SecureNetworkProtocolParameter
            {
                Hostname = clientName,
                CACertificate = FixedPEMString.FromFixedString(ref caCertificate),
                Certificate = FixedPEMString.FromFixedString(ref certificate),
                PrivateKey = FixedPEMString.FromFixedString(ref privateKey),
                ClientAuthenticationPolicy = clientAuthenticationPolicy
            };
            settings.AddRawParameterStruct(ref param);
            return ref settings;
        }

        public static ref NetworkSettings WithSecureServerParameters(
            this ref NetworkSettings settings,
            ref FixedPEMString certificate,
            ref FixedPEMString privateKey)
        {
            var param = new SecureNetworkProtocolParameter
            {
                Certificate = certificate,
                PrivateKey = privateKey,
                ClientAuthenticationPolicy = SecureClientAuthPolicy.None
            };
            settings.AddRawParameterStruct(ref param);
            return ref settings;
        }

        public static ref NetworkSettings WithSecureServerParameters(
            this ref NetworkSettings settings,
            ref FixedPEMString certificate,
            ref FixedPEMString privateKey,
            ref FixedPEMString caCertificate,
            ref FixedString512Bytes clientName,
            SecureClientAuthPolicy clientAuthenticationPolicy = SecureClientAuthPolicy.Required)
        {
            var param = new SecureNetworkProtocolParameter
            {
                Hostname = clientName,
                CACertificate = caCertificate,
                Certificate = certificate,
                PrivateKey = privateKey,
                ClientAuthenticationPolicy = clientAuthenticationPolicy
            };
            settings.AddRawParameterStruct(ref param);
            return ref settings;
        }
    }
}
