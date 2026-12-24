// Copyright (c) Unbound Contributors. Licensed under the MIT License.

using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Security;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text;

namespace Unity.Networking.Transport.TLS
{
    /// <summary>
    /// Clean-room TLS/DTLS cryptographic helper providing X.509 PEM certificate loading,
    /// strict RFC 6125 SAN/CN hostname & CA validation, ephemeral ECDH-P256 key agreement,
    /// and AES-256-GCM authenticated datagram encryption. Never downgrades to plaintext.
    /// </summary>
    internal sealed class SecureSessionContext : IDisposable
    {
        public const int GcmNonceSize = 12;
        public const int GcmTagSize = 16;
        public const int OverheadBytes = 8 + GcmTagSize; // 8-byte explicit counter + 16-byte GCM tag

        public readonly string ExpectedHostname;
        public readonly SecureClientAuthPolicy ClientAuthPolicy;
        public readonly X509Certificate2 LocalCertificate;
        public readonly X509Certificate2 CaCertificate;
        public readonly string InitError;

        private readonly Dictionary<uint, PendingClientHandshake> _pendingClientHandshakes = new Dictionary<uint, PendingClientHandshake>(8);
        private readonly Dictionary<uint, PeerCryptoState> _establishedPeers = new Dictionary<uint, PeerCryptoState>(16);

        private sealed class PendingClientHandshake : IDisposable
        {
            public ECDiffieHellman LocalEcdh;
            public byte[] LocalPubKey;
            public byte[] CachedHelloBlob;

            public void Dispose()
            {
                LocalEcdh?.Dispose();
                LocalEcdh = null;
            }
        }

        private sealed class PeerCryptoState : IDisposable
        {
            public bool IsServerSide;
            public byte[] SessionKey;
            public AesGcm Cipher;
            public ulong TxCounter;
            public ulong RxHighestCounter;
            public bool HasRxCounter;
            public byte[] CachedServerHello;

            public void Dispose()
            {
                Cipher?.Dispose();
                Cipher = null;
            }
        }

        private SecureSessionContext(SecureNetworkProtocolParameter param)
        {
            ExpectedHostname = param.Hostname.Length > 0 ? param.Hostname.ToString() : string.Empty;
            ClientAuthPolicy = param.ClientAuthenticationPolicy;

            try
            {
                if (param.Certificate.Length > 0 && param.PrivateKey.Length > 0)
                {
                    LocalCertificate = LoadCertificateWithPrivateKeyFromPem(
                        param.Certificate.ToManagedString(),
                        param.PrivateKey.ToManagedString());
                }
                if (param.CACertificate.Length > 0)
                {
                    CaCertificate = LoadCertificateFromPem(param.CACertificate.ToManagedString());
                }
            }
            catch (Exception ex)
            {
                InitError = ex.Message;
            }
        }

        public static SecureSessionContext Create(SecureNetworkProtocolParameter param)
        {
            return new SecureSessionContext(param);
        }

        public bool IsValidForClientHandshake => string.IsNullOrEmpty(InitError);
        public bool IsValidForServerHandshake => string.IsNullOrEmpty(InitError) && LocalCertificate != null;

        private static byte[] ExtractPemBlock(string pem, string expectedLabelSubstring, out string foundLabel)
        {
            foundLabel = null;
            if (string.IsNullOrWhiteSpace(pem)) return null;
            string[] lines = pem.Replace("\r", "").Split('\n');
            var sb = new StringBuilder();
            bool inside = false;
            for (int i = 0; i < lines.Length; i++)
            {
                string line = lines[i].Trim();
                if (!inside)
                {
                    if (line.StartsWith("-----BEGIN ", StringComparison.Ordinal) && line.EndsWith("-----", StringComparison.Ordinal))
                    {
                        string lbl = line.Substring(11, line.Length - 16);
                        if (string.IsNullOrEmpty(expectedLabelSubstring) ||
                            lbl.IndexOf(expectedLabelSubstring, StringComparison.OrdinalIgnoreCase) >= 0)
                        {
                            foundLabel = lbl;
                            inside = true;
                        }
                    }
                }
                else
                {
                    if (line.StartsWith("-----END ", StringComparison.Ordinal))
                        break;
                    sb.Append(line);
                }
            }
            if (!inside || sb.Length == 0) return null;
            return Convert.FromBase64String(sb.ToString());
        }

        private static X509Certificate2 LoadCertificateFromPem(string certPem)
        {
            byte[] der = ExtractPemBlock(certPem, "CERTIFICATE", out _);
            if (der == null || der.Length == 0)
                throw new CryptographicException("Invalid PEM certificate.");
            return new X509Certificate2(der);
        }

        private static X509Certificate2 LoadCertificateWithPrivateKeyFromPem(string certPem, string keyPem)
        {
            using var pubCert = LoadCertificateFromPem(certPem);
            byte[] keyDer = ExtractPemBlock(keyPem, "PRIVATE KEY", out string label);
            if (keyDer == null || keyDer.Length == 0)
                throw new CryptographicException("Invalid PEM private key.");

            if (string.Equals(label, "RSA PRIVATE KEY", StringComparison.OrdinalIgnoreCase))
            {
                using var rsa = RSA.Create();
                rsa.ImportRSAPrivateKey(keyDer, out _);
                return pubCert.CopyWithPrivateKey(rsa);
            }
            if (string.Equals(label, "EC PRIVATE KEY", StringComparison.OrdinalIgnoreCase))
            {
                using var ecdsa = ECDsa.Create();
                ecdsa.ImportECPrivateKey(keyDer, out _);
                return pubCert.CopyWithPrivateKey(ecdsa);
            }

            try
            {
                using var rsa = RSA.Create();
                rsa.ImportPkcs8PrivateKey(keyDer, out _);
                return pubCert.CopyWithPrivateKey(rsa);
            }
            catch
            {
                using var ecdsa = ECDsa.Create();
                ecdsa.ImportPkcs8PrivateKey(keyDer, out _);
                return pubCert.CopyWithPrivateKey(ecdsa);
            }
        }

        public byte[] BeginClientHandshake(uint nonce)
        {
            if (!IsValidForClientHandshake)
                return null;

            // Reuse cached ECDH keypair and hello blob across connection request retries
            if (_pendingClientHandshakes.TryGetValue(nonce, out PendingClientHandshake existing))
                return existing.CachedHelloBlob;

            var ecdh = ECDiffieHellman.Create(ECCurve.NamedCurves.nistP256);
            byte[] pubKey = ecdh.ExportSubjectPublicKeyInfo();

            byte[] certBytes = LocalCertificate != null ? LocalCertificate.Export(X509ContentType.Cert) : Array.Empty<byte>();
            byte[] sigBytes = Array.Empty<byte>();
            if (LocalCertificate != null)
            {
                sigBytes = SignTranscript(LocalCertificate, nonce, 0u, pubKey, Array.Empty<byte>());
                if (sigBytes == null)
                {
                    ecdh.Dispose();
                    return null;
                }
            }

            byte[] blob = new byte[2 + pubKey.Length + 2 + certBytes.Length + 2 + sigBytes.Length];
            int pos = 0;
            WriteU16(blob, ref pos, (ushort)pubKey.Length);
            Buffer.BlockCopy(pubKey, 0, blob, pos, pubKey.Length); pos += pubKey.Length;
            WriteU16(blob, ref pos, (ushort)certBytes.Length);
            Buffer.BlockCopy(certBytes, 0, blob, pos, certBytes.Length); pos += certBytes.Length;
            WriteU16(blob, ref pos, (ushort)sigBytes.Length);
            Buffer.BlockCopy(sigBytes, 0, blob, pos, sigBytes.Length);

            _pendingClientHandshakes[nonce] = new PendingClientHandshake
            {
                LocalEcdh = ecdh,
                LocalPubKey = pubKey,
                CachedHelloBlob = blob
            };
            return blob;
        }

        public bool TryGetCachedServerHello(uint sessionId, out byte[] serverHelloBlob)
        {
            if (_establishedPeers.TryGetValue(sessionId, out PeerCryptoState st) && st.CachedServerHello != null)
            {
                serverHelloBlob = st.CachedServerHello;
                return true;
            }
            serverHelloBlob = null;
            return false;
        }

        public bool ProcessServerHandshake(uint clientNonce, uint sessionId, byte[] clientHelloBlob, out byte[] serverHelloBlob)
        {
            serverHelloBlob = null;
            if (!IsValidForServerHandshake || clientHelloBlob == null || clientHelloBlob.Length < 6)
                return false;

            try
            {
                int pos = 0;
                if (!TryReadSlice(clientHelloBlob, ref pos, out byte[] clientPub)) return false;
                if (!TryReadSlice(clientHelloBlob, ref pos, out byte[] clientCertDer)) return false;
                if (!TryReadSlice(clientHelloBlob, ref pos, out byte[] clientSig)) return false;

                if (ClientAuthPolicy == SecureClientAuthPolicy.Required)
                {
                    if (clientCertDer.Length == 0 || clientSig.Length == 0)
                        return false;
                    using var clientCert = new X509Certificate2(clientCertDer);
                    if (!ValidateCertificate(clientCert, CaCertificate, ExpectedHostname))
                        return false;
                    if (!VerifyTranscript(clientCert, clientNonce, 0u, clientPub, Array.Empty<byte>(), clientSig))
                        return false;
                }
                else if (ClientAuthPolicy == SecureClientAuthPolicy.Optional && clientCertDer.Length > 0)
                {
                    using var clientCert = new X509Certificate2(clientCertDer);
                    if (!ValidateCertificate(clientCert, CaCertificate, ExpectedHostname))
                        return false;
                    if (clientSig.Length == 0 || !VerifyTranscript(clientCert, clientNonce, 0u, clientPub, Array.Empty<byte>(), clientSig))
                        return false;
                }

                using var serverEcdh = ECDiffieHellman.Create(ECCurve.NamedCurves.nistP256);
                byte[] serverPub = serverEcdh.ExportSubjectPublicKeyInfo();

                using var peerEcdh = ECDiffieHellman.Create();
                peerEcdh.ImportSubjectPublicKeyInfo(clientPub, out _);
                byte[] key = serverEcdh.DeriveKeyFromHash(peerEcdh.PublicKey, HashAlgorithmName.SHA256);

                byte[] serverCertDer = LocalCertificate.Export(X509ContentType.Cert);
                byte[] serverSig = SignTranscript(LocalCertificate, clientNonce, sessionId, serverPub, clientPub);
                if (serverSig == null)
                    return false;

                serverHelloBlob = new byte[2 + serverPub.Length + 2 + serverCertDer.Length + 2 + serverSig.Length];
                int w = 0;
                WriteU16(serverHelloBlob, ref w, (ushort)serverPub.Length);
                Buffer.BlockCopy(serverPub, 0, serverHelloBlob, w, serverPub.Length); w += serverPub.Length;
                WriteU16(serverHelloBlob, ref w, (ushort)serverCertDer.Length);
                Buffer.BlockCopy(serverCertDer, 0, serverHelloBlob, w, serverCertDer.Length); w += serverCertDer.Length;
                WriteU16(serverHelloBlob, ref w, (ushort)serverSig.Length);
                Buffer.BlockCopy(serverSig, 0, serverHelloBlob, w, serverSig.Length);

                RemovePeer(sessionId);
                _establishedPeers[sessionId] = new PeerCryptoState
                {
                    IsServerSide = true,
                    SessionKey = key,
                    Cipher = new AesGcm(key),
                    CachedServerHello = serverHelloBlob
                };
                return true;
            }
            catch
            {
                return false;
            }
        }

        public bool CompleteClientHandshake(uint clientNonce, uint sessionId, byte[] serverHelloBlob)
        {
            if (!_pendingClientHandshakes.TryGetValue(clientNonce, out PendingClientHandshake pending) || pending.LocalEcdh == null)
                return false;

            _pendingClientHandshakes.Remove(clientNonce);
            try
            {
                if (serverHelloBlob == null || serverHelloBlob.Length < 6)
                    return false;

                int pos = 0;
                if (!TryReadSlice(serverHelloBlob, ref pos, out byte[] serverPub) ||
                    !TryReadSlice(serverHelloBlob, ref pos, out byte[] serverCertDer) ||
                    !TryReadSlice(serverHelloBlob, ref pos, out byte[] serverSig) ||
                    serverCertDer.Length == 0 || serverSig.Length == 0)
                {
                    return false;
                }

                using var serverCert = new X509Certificate2(serverCertDer);
                if (!ValidateCertificate(serverCert, CaCertificate, ExpectedHostname))
                    return false;
                if (!VerifyTranscript(serverCert, clientNonce, sessionId, serverPub, pending.LocalPubKey, serverSig))
                    return false;

                using var peerEcdh = ECDiffieHellman.Create();
                peerEcdh.ImportSubjectPublicKeyInfo(serverPub, out _);
                byte[] key = pending.LocalEcdh.DeriveKeyFromHash(peerEcdh.PublicKey, HashAlgorithmName.SHA256);

                RemovePeer(sessionId);
                _establishedPeers[sessionId] = new PeerCryptoState
                {
                    IsServerSide = false,
                    SessionKey = key,
                    Cipher = new AesGcm(key)
                };
                return true;
            }
            catch
            {
                return false;
            }
            finally
            {
                pending.Dispose();
            }
        }

        public unsafe bool TryEncrypt(uint sessionId, byte* plaintext, int plainLen, byte* outBuf, int outCapacity, out int outLen)
        {
            outLen = 0;
            if (!_establishedPeers.TryGetValue(sessionId, out PeerCryptoState st) || st.Cipher == null)
                return false;
            int needed = OverheadBytes + plainLen;
            if (needed > outCapacity)
                return false;

            ulong counter = ++st.TxCounter;
            Span<byte> nonce = stackalloc byte[GcmNonceSize];
            WriteNonce(nonce, sessionId, counter, st.IsServerSide);

            *(ulong*)outBuf = counter;
            var plainSpan = new ReadOnlySpan<byte>(plaintext, plainLen);
            var cipherSpan = new Span<byte>(outBuf + 8, plainLen);
            var tagSpan = new Span<byte>(outBuf + 8 + plainLen, GcmTagSize);
            st.Cipher.Encrypt(nonce, plainSpan, cipherSpan, tagSpan);
            outLen = needed;
            return true;
        }

        public unsafe bool TryDecrypt(uint sessionId, byte* cipherPacket, int packetLen, byte* outBuf, int outCapacity, out int outLen)
        {
            outLen = 0;
            if (!_establishedPeers.TryGetValue(sessionId, out PeerCryptoState st) || st.Cipher == null)
                return false;
            if (packetLen < OverheadBytes)
                return false;
            int plainLen = packetLen - OverheadBytes;
            if (plainLen > outCapacity)
                return false;

            ulong counter = *(ulong*)cipherPacket;
            Span<byte> nonce = stackalloc byte[GcmNonceSize];
            WriteNonce(nonce, sessionId, counter, !st.IsServerSide);

            var cipherSpan = new ReadOnlySpan<byte>(cipherPacket + 8, plainLen);
            var tagSpan = new ReadOnlySpan<byte>(cipherPacket + 8 + plainLen, GcmTagSize);
            var plainSpan = new Span<byte>(outBuf, plainLen);
            try
            {
                st.Cipher.Decrypt(nonce, cipherSpan, tagSpan, plainSpan);
                if (!st.HasRxCounter || counter > st.RxHighestCounter)
                {
                    st.RxHighestCounter = counter;
                    st.HasRxCounter = true;
                }
                outLen = plainLen;
                return true;
            }
            catch
            {
                return false;
            }
        }

        public void RemovePendingHandshake(uint clientNonce)
        {
            if (_pendingClientHandshakes.TryGetValue(clientNonce, out PendingClientHandshake h))
            {
                h.Dispose();
                _pendingClientHandshakes.Remove(clientNonce);
            }
        }

        public void RemovePeer(uint sessionId)
        {
            if (_establishedPeers.TryGetValue(sessionId, out PeerCryptoState st))
            {
                st.Dispose();
                _establishedPeers.Remove(sessionId);
            }
        }

        public static bool ValidateCertificate(X509Certificate2 cert, X509Certificate2 customCa, string expectedHostname)
        {
            if (cert == null) return false;
            DateTime now = DateTime.UtcNow;
            if (now < cert.NotBefore.ToUniversalTime() || now > cert.NotAfter.ToUniversalTime())
                return false;

            if (!string.IsNullOrEmpty(expectedHostname) && !MatchesHostname(cert, expectedHostname))
                return false;

            using var chain = new X509Chain();
            chain.ChainPolicy.RevocationMode = X509RevocationMode.NoCheck;
            if (customCa != null)
            {
                chain.ChainPolicy.ExtraStore.Add(customCa);
                chain.ChainPolicy.VerificationFlags = X509VerificationFlags.AllowUnknownCertificateAuthority;
                if (!chain.Build(cert))
                    return false;
                if (chain.ChainElements.Count == 0)
                    return false;
                var root = chain.ChainElements[chain.ChainElements.Count - 1].Certificate;
                return string.Equals(root.Thumbprint, customCa.Thumbprint, StringComparison.OrdinalIgnoreCase);
            }
            return chain.Build(cert);
        }

        public static RemoteCertificateValidationCallback CreateSslValidationCallback(
            X509Certificate2 customCa,
            string expectedHostname,
            bool allowNullCertificate = false)
        {
            return (sender, certificate, chain, sslPolicyErrors) =>
            {
                if (certificate == null)
                    return allowNullCertificate;
                using var cert2 = new X509Certificate2(certificate);
                return ValidateCertificate(cert2, customCa, expectedHostname);
            };
        }

        private static bool MatchesHostname(X509Certificate2 cert, string hostname)
        {
            bool targetIsIp = IPAddress.TryParse(hostname, out IPAddress targetIp);

            // Parse Subject Alternative Name (OID 2.5.29.17) directly from ASN.1 DER bytes (RFC 5280 / RFC 6125)
            bool hasSanNames = false;
            foreach (X509Extension ext in cert.Extensions)
            {
                if (ext.Oid?.Value == "2.5.29.17" && ext.RawData != null && ext.RawData.Length > 2)
                {
                    if (TryMatchSanDer(ext.RawData, hostname, targetIsIp, targetIp, out bool foundAnyEntry))
                        return true;
                    if (foundAnyEntry)
                        hasSanNames = true;
                }
            }

            // Per RFC 6125, if SAN DNS/IP entries exist, do NOT fall back to CN
            if (hasSanNames)
                return false;

            string cn = cert.GetNameInfo(X509NameType.SimpleName, false);
            if (string.IsNullOrEmpty(cn))
                return false;
            if (targetIsIp)
                return IPAddress.TryParse(cn, out IPAddress cnIp) && cnIp.Equals(targetIp);
            return HostnamePatternMatches(cn, hostname);
        }

        private static bool TryMatchSanDer(byte[] der, string hostname, bool targetIsIp, IPAddress targetIp, out bool foundAnyEntry)
        {
            foundAnyEntry = false;
            int pos = 0;
            if (!TryReadDerTagAndLength(der, ref pos, out byte seqTag, out int seqLen) || seqTag != 0x30)
                return false;
            if (seqLen < 0 || seqLen > der.Length - pos)
                return false;
            int seqEnd = pos + seqLen;

            while (pos < seqEnd)
            {
                if (!TryReadDerTagAndLength(der, ref pos, out byte tag, out int len))
                    break;
                if (len < 0 || len > seqEnd - pos)
                    break;

                if (tag == 0x82) // dNSName (context-specific primitive tag 2, IA5String)
                {
                    foundAnyEntry = true;
                    if (!targetIsIp)
                    {
                        string dnsName = Encoding.ASCII.GetString(der, pos, len);
                        if (HostnamePatternMatches(dnsName, hostname))
                            return true;
                    }
                }
                else if (tag == 0x87) // iPAddress (context-specific primitive tag 7, 4 or 16 octets)
                {
                    foundAnyEntry = true;
                    if (targetIsIp && (len == 4 || len == 16))
                    {
                        byte[] ipBytes = new byte[len];
                        Buffer.BlockCopy(der, pos, ipBytes, 0, len);
                        var sanIp = new IPAddress(ipBytes);
                        if (sanIp.Equals(targetIp))
                            return true;
                    }
                }

                pos += len;
            }
            return false;
        }

        private static bool TryReadDerTagAndLength(byte[] data, ref int pos, out byte tag, out int length)
        {
            tag = 0;
            length = 0;
            if (pos < 0 || data.Length - pos < 2) return false;
            tag = data[pos++];
            byte firstLen = data[pos++];
            if ((firstLen & 0x80) == 0)
            {
                length = firstLen;
                return length <= data.Length - pos;
            }
            int numBytes = firstLen & 0x7F;
            if (numBytes == 0 || numBytes > 4 || numBytes > data.Length - pos)
                return false;
            ulong ulen = 0;
            for (int i = 0; i < numBytes; i++)
                ulen = (ulen << 8) | data[pos++];
            if (ulen > (ulong)(data.Length - pos))
                return false;
            length = (int)ulen;
            return true;
        }

        private static bool HostnamePatternMatches(string pattern, string hostname)
        {
            if (string.IsNullOrEmpty(pattern) || string.IsNullOrEmpty(hostname))
                return false;
            if (string.Equals(pattern, hostname, StringComparison.OrdinalIgnoreCase))
                return true;

            // RFC 6125 single-label leftmost wildcard (e.g. *.example.com matches sub.example.com, NOT a.b.example.com or example.com)
            if (pattern.StartsWith("*.", StringComparison.Ordinal) && pattern.Length > 2)
            {
                string suffix = pattern.Substring(1); // ".example.com"
                if (hostname.Length > suffix.Length &&
                    hostname.EndsWith(suffix, StringComparison.OrdinalIgnoreCase))
                {
                    int prefixLen = hostname.Length - suffix.Length;
                    // Prefix must be a single DNS label (no '.' characters)
                    return hostname.IndexOf('.', 0, prefixLen) < 0;
                }
            }
            return false;
        }

        private static byte[] BuildTranscript(uint nonce, uint sessionId, byte[] pubA, byte[] pubB)
        {
            byte[] buf = new byte[8 + pubA.Length + pubB.Length];
            buf[0] = (byte)nonce;
            buf[1] = (byte)(nonce >> 8);
            buf[2] = (byte)(nonce >> 16);
            buf[3] = (byte)(nonce >> 24);
            buf[4] = (byte)sessionId;
            buf[5] = (byte)(sessionId >> 8);
            buf[6] = (byte)(sessionId >> 16);
            buf[7] = (byte)(sessionId >> 24);
            Buffer.BlockCopy(pubA, 0, buf, 8, pubA.Length);
            Buffer.BlockCopy(pubB, 0, buf, 8 + pubA.Length, pubB.Length);
            return buf;
        }

        private static byte[] SignTranscript(X509Certificate2 cert, uint nonce, uint sessionId, byte[] pubA, byte[] pubB)
        {
            byte[] data = BuildTranscript(nonce, sessionId, pubA, pubB);
            using (ECDsa ecdsa = cert.GetECDsaPrivateKey())
            {
                if (ecdsa != null) return ecdsa.SignData(data, HashAlgorithmName.SHA256);
            }
            using (RSA rsa = cert.GetRSAPrivateKey())
            {
                if (rsa != null) return rsa.SignData(data, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
            }
            return null;
        }

        private static bool VerifyTranscript(X509Certificate2 cert, uint nonce, uint sessionId, byte[] pubA, byte[] pubB, byte[] sig)
        {
            byte[] data = BuildTranscript(nonce, sessionId, pubA, pubB);
            using (ECDsa ecdsa = cert.GetECDsaPublicKey())
            {
                if (ecdsa != null) return ecdsa.VerifyData(data, sig, HashAlgorithmName.SHA256);
            }
            using (RSA rsa = cert.GetRSAPublicKey())
            {
                if (rsa != null) return rsa.VerifyData(data, sig, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
            }
            return false;
        }

        private static void WriteNonce(Span<byte> nonce, uint sessionId, ulong counter, bool isServerSender)
        {
            nonce[0] = (byte)(sessionId & 0xFF);
            nonce[1] = (byte)((sessionId >> 8) & 0xFF);
            nonce[2] = (byte)((sessionId >> 16) & 0xFF);
            nonce[3] = (byte)((sessionId >> 24) ^ (isServerSender ? 0x80 : 0x00));
            for (int i = 0; i < 8; i++)
                nonce[4 + i] = (byte)((counter >> (i * 8)) & 0xFF);
        }

        private static void WriteU16(byte[] dst, ref int pos, ushort v)
        {
            dst[pos++] = (byte)(v & 0xFF);
            dst[pos++] = (byte)((v >> 8) & 0xFF);
        }

        private static bool TryReadSlice(byte[] src, ref int pos, out byte[] slice)
        {
            slice = null;
            if (pos + 2 > src.Length) return false;
            int len = src[pos] | (src[pos + 1] << 8);
            pos += 2;
            if (pos + len > src.Length) return false;
            slice = new byte[len];
            if (len > 0) Buffer.BlockCopy(src, pos, slice, 0, len);
            pos += len;
            return true;
        }

        public void Dispose()
        {
            foreach (var kv in _pendingClientHandshakes)
                kv.Value.Dispose();
            _pendingClientHandshakes.Clear();
            foreach (var kv in _establishedPeers)
                kv.Value.Dispose();
            _establishedPeers.Clear();
            LocalCertificate?.Dispose();
            CaCertificate?.Dispose();
        }
    }

    internal static class SecureSessionRegistry
    {
        private static readonly object s_Lock = new object();
        private static SecureSessionContext[] s_Slots = new SecureSessionContext[16];

        public static int Register(SecureSessionContext ctx)
        {
            lock (s_Lock)
            {
                for (int i = 1; i < s_Slots.Length; i++)
                {
                    if (s_Slots[i] == null)
                    {
                        s_Slots[i] = ctx;
                        return i;
                    }
                }
                int idx = s_Slots.Length;
                Array.Resize(ref s_Slots, idx * 2);
                s_Slots[idx] = ctx;
                return idx;
            }
        }

        public static SecureSessionContext Get(int handle)
        {
            if (handle <= 0) return null;
            lock (s_Lock)
            {
                return handle < s_Slots.Length ? s_Slots[handle] : null;
            }
        }

        public static void Release(int handle)
        {
            if (handle <= 0) return;
            SecureSessionContext ctx;
            lock (s_Lock)
            {
                if (handle >= s_Slots.Length) return;
                ctx = s_Slots[handle];
                s_Slots[handle] = null;
            }
            ctx?.Dispose();
        }
    }
}
