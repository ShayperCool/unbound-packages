// Clean-room Unbound implementation of UnityEngine.Purchasing.Security (MIT License)
// Platform-gated to Android, iOS, macOSStandalone, tvOS via UnityEngine.Purchasing.Security.asmdef.

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using UnityEngine.Purchasing.MiniJSON;

namespace LipingShare.LCLib.Asn1Processor
{
    public enum Asn1EndOfIndefiniteLengthNodeType
    {
        EndOfStream = 0,
        EndOfNodeFooter = 1,
        NotEnd = 2,
    }
}

namespace UnityEngine.Purchasing.Security
{
    public enum GooglePurchaseState
    {
        Purchased = 0,
        Cancelled = 1,
        Refunded = 2,
        Deferred = 4,
    }

    public class GooglePlayReceipt : IPurchaseReceipt
    {
        public string productID { get; private set; }
        public string orderID { get; private set; }
        public string packageName { get; private set; }
        public string purchaseToken { get; private set; }
        public DateTime purchaseDate { get; private set; }
        public GooglePurchaseState purchaseState { get; private set; }
        public string transactionID => orderID;

        public GooglePlayReceipt(
            string productID,
            string orderID,
            string packageName,
            string purchaseToken,
            DateTime purchaseTime,
            GooglePurchaseState purchaseState)
        {
            this.productID = productID;
            this.orderID = orderID;
            this.packageName = packageName;
            this.purchaseToken = purchaseToken;
            purchaseDate = purchaseTime;
            this.purchaseState = purchaseState;
        }
    }

    public class GenericValidationException : IAPSecurityException
    {
        public GenericValidationException(string message) : base(message) { }
    }

    public class InvalidBundleIdException : IAPSecurityException
    {
        public InvalidBundleIdException() { }
    }

    public class InvalidPKCS7Data : IAPSecurityException
    {
        public InvalidPKCS7Data() { }
    }

    public class InvalidPublicKeyException : IAPSecurityException
    {
        public InvalidPublicKeyException(string message) : base(message) { }
    }

    public class InvalidReceiptDataException : IAPSecurityException
    {
        public InvalidReceiptDataException() { }
    }

    public class InvalidRSAData : IAPSecurityException
    {
        public InvalidRSAData() { }
    }

    public class InvalidTimeFormat : IAPSecurityException
    {
        public InvalidTimeFormat() { }
    }

    public class InvalidX509Data : IAPSecurityException
    {
        public InvalidX509Data() { }
    }

    public class MissingStoreSecretException : IAPSecurityException
    {
        public MissingStoreSecretException(string message) : base(message) { }
    }

    public class StoreNotSupportedException : IAPSecurityException
    {
        public StoreNotSupportedException(string message) : base(message) { }
    }

    public class UnsupportedSignerInfoVersion : IAPSecurityException
    {
        public UnsupportedSignerInfoVersion() { }
    }

    public static class Obfuscator
    {
        private const int ChunkSize = 20;

        public static byte[] DeObfuscate(byte[] data, int[] order, int key)
        {
            if (data == null)
                return null;
            if (data.Length == 0)
                return Array.Empty<byte>();
            if (order == null || order.Length == 0)
                throw new ArgumentException("Invalid tangle order array.", nameof(order));

            byte xorKey = (byte)(key & 0xFF);
            var output = new byte[data.Length];

            if (order.Length == 1 && data.Length <= ChunkSize)
            {
                if (order[0] != 0)
                    throw new ArgumentException("Tangle order index out of range.", nameof(order));
                for (int i = 0; i < data.Length; i++)
                    output[i] = (byte)(data[i] ^ xorKey);
                return output;
            }

            int sliceCount = data.Length / ChunkSize + 1;
            if (order.Length < sliceCount)
                throw new ArgumentException("Tangle order array is too short for data length.", nameof(order));

            var seen = new bool[sliceCount];
            int lastSliceIndex = sliceCount - 1;
            int srcOffset = 0;
            for (int i = 0; i < sliceCount; i++)
            {
                int origSlice = order[i];
                if (origSlice < 0 || origSlice >= sliceCount)
                    throw new ArgumentException("Tangle order index out of range.", nameof(order));
                if (seen[origSlice])
                    throw new ArgumentException("Duplicate index in tangle order array.", nameof(order));
                seen[origSlice] = true;

                int dstStart = origSlice * ChunkSize;
                int len = origSlice == lastSliceIndex ? (data.Length - dstStart) : ChunkSize;
                if (len < 0 || srcOffset + len > data.Length)
                    throw new ArgumentException("Tangle slice lengths exceed data length.", nameof(order));

                for (int j = 0; j < len; j++)
                    output[dstStart + j] = (byte)(data[srcOffset + j] ^ xorKey);

                srcOffset += len;
            }

            if (srcOffset != data.Length)
                throw new ArgumentException("Tangle slice lengths did not cover full data buffer.", nameof(order));

            return output;
        }
    }

    internal readonly struct DerNode
    {
        public readonly byte Tag;
        public readonly byte[] Buffer;
        public readonly int StartOffset;
        public readonly int ContentOffset;
        public readonly int ContentLength;
        public readonly int NextOffset;

        public DerNode(byte tag, byte[] buffer, int startOffset, int contentOffset, int contentLength, int nextOffset)
        {
            Tag = tag;
            Buffer = buffer;
            StartOffset = startOffset;
            ContentOffset = contentOffset;
            ContentLength = contentLength;
            NextOffset = nextOffset;
        }

        public byte[] CopyContent()
        {
            var copy = new byte[ContentLength];
            if (ContentLength > 0)
                System.Buffer.BlockCopy(Buffer, ContentOffset, copy, 0, ContentLength);
            return copy;
        }

        public byte[] CopyFullTlv()
        {
            int len = NextOffset - StartOffset;
            var copy = new byte[len];
            if (len > 0)
                System.Buffer.BlockCopy(Buffer, StartOffset, copy, 0, len);
            return copy;
        }

        public byte[] CopyAsDerSet()
        {
            int headerLen;
            if (ContentLength < 0x80) headerLen = 2;
            else if (ContentLength <= 0xFF) headerLen = 3;
            else if (ContentLength <= 0xFFFF) headerLen = 4;
            else if (ContentLength <= 0xFFFFFF) headerLen = 5;
            else headerLen = 6;

            var output = new byte[headerLen + ContentLength];
            output[0] = 0x31;
            if (ContentLength < 0x80)
            {
                output[1] = (byte)ContentLength;
            }
            else
            {
                int lenBytes = headerLen - 2;
                output[1] = (byte)(0x80 | lenBytes);
                for (int i = lenBytes - 1; i >= 0; i--)
                    output[2 + i] = (byte)((ContentLength >> ((lenBytes - 1 - i) * 8)) & 0xFF);
            }
            if (ContentLength > 0)
                System.Buffer.BlockCopy(Buffer, ContentOffset, output, headerLen, ContentLength);
            return output;
        }

        public string ReadUtf8OrAsciiString() => Encoding.UTF8.GetString(Buffer, ContentOffset, ContentLength);

        public long ReadInt64()
        {
            if (ContentLength <= 0 || ContentLength > 8)
                throw new InvalidReceiptDataException();

            long value = (Buffer[ContentOffset] & 0x80) != 0 ? -1L : 0L;
            for (int i = 0; i < ContentLength; i++)
                value = (value << 8) | Buffer[ContentOffset + i];
            return value;
        }

        public List<DerNode> ReadChildren()
        {
            var list = new List<DerNode>();
            int pos = ContentOffset;
            int end = ContentOffset + ContentLength;
            while (pos < end)
            {
                if (pos + 1 < end && Buffer[pos] == 0x00 && Buffer[pos + 1] == 0x00)
                    break;
                DerNode child = DerParser.ReadNode(Buffer, pos, end);
                list.Add(child);
                pos = child.NextOffset;
            }
            return list;
        }
    }

    internal sealed class Pkcs7SignerInfo
    {
        public long Version;
        public byte[] IssuerRaw;
        public byte[] SerialNumberRaw;
        public string DigestAlgorithmOid;
        public DerNode? SignedAttrsNode;
        public byte[] Signature;
    }

    internal sealed class Pkcs7SignedData
    {
        public byte[] Payload;
        public List<byte[]> Certificates = new List<byte[]>();
        public List<Pkcs7SignerInfo> SignerInfos = new List<Pkcs7SignerInfo>();
    }

    internal static class DerParser
    {
        public static DerNode ReadNode(byte[] data, int offset, int limit)
        {
            if (data == null || offset < 0 || offset >= limit || limit > data.Length)
                throw new InvalidReceiptDataException();

            int start = offset;
            byte tag = data[offset++];
            if (offset >= limit)
                throw new InvalidReceiptDataException();

            byte lenByte = data[offset++];
            int length;
            if ((lenByte & 0x80) == 0)
            {
                length = lenByte;
            }
            else
            {
                int count = lenByte & 0x7F;
                if (count == 0)
                {
                    int contentStart = offset;
                    int pos = offset;
                    while (pos + 1 < limit && !(data[pos] == 0x00 && data[pos + 1] == 0x00))
                    {
                        DerNode inner = ReadNode(data, pos, limit);
                        pos = inner.NextOffset;
                    }
                    if (pos + 1 >= limit)
                        throw new InvalidReceiptDataException();
                    return new DerNode(tag, data, start, contentStart, pos - contentStart, pos + 2);
                }
                if (count > 4 || offset + count > limit)
                    throw new InvalidReceiptDataException();

                length = 0;
                for (int i = 0; i < count; i++)
                    length = (length << 8) | data[offset++];
            }

            if (length < 0 || offset + length > limit)
                throw new InvalidReceiptDataException();

            return new DerNode(tag, data, start, offset, length, offset + length);
        }

        public static string ReadOid(DerNode node)
        {
            if (node.Tag != 0x06 || node.ContentLength < 1)
                throw new InvalidPKCS7Data();

            var sb = new StringBuilder();
            byte first = node.Buffer[node.ContentOffset];
            sb.Append(first / 40).Append('.').Append(first % 40);

            long val = 0;
            for (int i = 1; i < node.ContentLength; i++)
            {
                byte b = node.Buffer[node.ContentOffset + i];
                val = (val << 7) | (uint)(b & 0x7F);
                if ((b & 0x80) == 0)
                {
                    sb.Append('.').Append(val);
                    val = 0;
                }
            }
            return sb.ToString();
        }

        public static Pkcs7SignedData ParsePkcs7SignedData(byte[] pkcs7Bytes)
        {
            if (pkcs7Bytes == null || pkcs7Bytes.Length < 4)
                throw new InvalidPKCS7Data();

            DerNode root = ReadNode(pkcs7Bytes, 0, pkcs7Bytes.Length);
            if (root.Tag != 0x30)
                throw new InvalidPKCS7Data();

            List<DerNode> top = root.ReadChildren();
            if (top.Count < 2)
                throw new InvalidPKCS7Data();

            string contentType = ReadOid(top[0]);
            if (contentType != "1.2.840.113549.1.7.2")
                throw new InvalidPKCS7Data();

            List<DerNode> explicitNodes = top[1].ReadChildren();
            if (explicitNodes.Count < 1 || explicitNodes[0].Tag != 0x30)
                throw new InvalidPKCS7Data();

            List<DerNode> signedDataChildren = explicitNodes[0].ReadChildren();
            if (signedDataChildren.Count < 4)
                throw new InvalidPKCS7Data();

            List<DerNode> encapChildren = signedDataChildren[2].ReadChildren();
            if (encapChildren.Count < 2)
                throw new InvalidPKCS7Data();

            List<DerNode> contentWrapper = encapChildren[1].ReadChildren();
            if (contentWrapper.Count < 1)
                throw new InvalidPKCS7Data();

            var result = new Pkcs7SignedData();
            DerNode payloadNode = contentWrapper[0];
            if (payloadNode.Tag == 0x04)
            {
                result.Payload = payloadNode.CopyContent();
            }
            else if (payloadNode.Tag == 0x24)
            {
                var chunks = payloadNode.ReadChildren();
                int total = 0;
                for (int i = 0; i < chunks.Count; i++) total += chunks[i].ContentLength;
                result.Payload = new byte[total];
                int off = 0;
                for (int i = 0; i < chunks.Count; i++)
                {
                    System.Buffer.BlockCopy(chunks[i].Buffer, chunks[i].ContentOffset, result.Payload, off, chunks[i].ContentLength);
                    off += chunks[i].ContentLength;
                }
            }
            else
            {
                throw new InvalidPKCS7Data();
            }

            for (int i = 3; i < signedDataChildren.Count; i++)
            {
                DerNode child = signedDataChildren[i];
                if (child.Tag == 0xA0)
                {
                    List<DerNode> certNodes = child.ReadChildren();
                    for (int c = 0; c < certNodes.Count; c++)
                        result.Certificates.Add(certNodes[c].CopyFullTlv());
                }
                else if (child.Tag == 0x31)
                {
                    List<DerNode> signerNodes = child.ReadChildren();
                    for (int s = 0; s < signerNodes.Count; s++)
                        result.SignerInfos.Add(ParseSignerInfo(signerNodes[s]));
                }
            }

            return result;
        }

        private static Pkcs7SignerInfo ParseSignerInfo(DerNode node)
        {
            if (node.Tag != 0x30)
                throw new InvalidPKCS7Data();

            List<DerNode> fields = node.ReadChildren();
            if (fields.Count < 5)
                throw new InvalidPKCS7Data();

            long version = fields[0].ReadInt64();
            if (version != 1)
                throw new UnsupportedSignerInfoVersion();

            if (fields[1].Tag != 0x30)
                throw new InvalidPKCS7Data();
            List<DerNode> sidFields = fields[1].ReadChildren();
            if (sidFields.Count < 2)
                throw new InvalidPKCS7Data();

            if (fields[2].Tag != 0x30)
                throw new InvalidPKCS7Data();
            List<DerNode> digestAlgFields = fields[2].ReadChildren();
            if (digestAlgFields.Count < 1)
                throw new InvalidPKCS7Data();

            int idx = 3;
            DerNode? signedAttrs = null;
            if (idx < fields.Count && fields[idx].Tag == 0xA0)
            {
                signedAttrs = fields[idx];
                idx++;
            }

            if (idx + 1 >= fields.Count || fields[idx + 1].Tag != 0x04)
                throw new InvalidPKCS7Data();

            return new Pkcs7SignerInfo
            {
                Version = version,
                IssuerRaw = sidFields[0].CopyFullTlv(),
                SerialNumberRaw = sidFields[1].CopyContent(),
                DigestAlgorithmOid = ReadOid(digestAlgFields[0]),
                SignedAttrsNode = signedAttrs,
                Signature = fields[idx + 1].CopyContent(),
            };
        }
    }

    public class AppleReceiptParser
    {
        public AppleReceiptParser() { }

        public static bool ArrayEquals<T>(T[] a, T[] b) where T : IEquatable<T>
        {
            if (ReferenceEquals(a, b)) return true;
            if (a == null || b == null || a.Length != b.Length) return false;
            for (int i = 0; i < a.Length; i++)
            {
                if (!a[i].Equals(b[i])) return false;
            }
            return true;
        }

        public AppleReceipt Parse(byte[] receiptData)
        {
            if (receiptData == null || receiptData.Length == 0)
                throw new InvalidReceiptDataException();

            Pkcs7SignedData signedData;
            try
            {
                signedData = DerParser.ParsePkcs7SignedData(receiptData);
            }
            catch (IAPSecurityException)
            {
                throw;
            }
            catch
            {
                throw new InvalidPKCS7Data();
            }

            return ParseReceiptPayload(signedData.Payload);
        }

        internal static AppleReceipt ParseReceiptPayload(byte[] payload)
        {
            if (payload == null || payload.Length == 0)
                throw new InvalidReceiptDataException();

            DerNode setNode = DerParser.ReadNode(payload, 0, payload.Length);
            if (setNode.Tag != 0x31)
                throw new InvalidReceiptDataException();

            var receipt = new AppleReceipt();
            var iapList = new List<AppleInAppPurchaseReceipt>();

            List<DerNode> attrs = setNode.ReadChildren();
            for (int i = 0; i < attrs.Count; i++)
            {
                DerNode attr = attrs[i];
                if (attr.Tag != 0x30) continue;
                List<DerNode> fields = attr.ReadChildren();
                if (fields.Count < 3) continue;

                long type = fields[0].ReadInt64();
                byte[] valBytes = fields[2].CopyContent();

                switch (type)
                {
                    case 2: receipt.bundleID = ReadInnerString(valBytes); break;
                    case 3: receipt.appVersion = ReadInnerString(valBytes); break;
                    case 4: receipt.opaque = valBytes; break;
                    case 5: receipt.hash = valBytes; break;
                    case 12: receipt.receiptCreationDate = ParseRfc3339(ReadInnerString(valBytes)); break;
                    case 17: iapList.Add(ParseInAppReceipt(valBytes)); break;
                    case 19: receipt.originalApplicationVersion = ReadInnerString(valBytes); break;
                    case 21: receipt.expirationDate = ParseRfc3339(ReadInnerString(valBytes)); break;
                }
            }

            receipt.inAppPurchaseReceipts = iapList.ToArray();
            return receipt;
        }

        private static AppleInAppPurchaseReceipt ParseInAppReceipt(byte[] iapBytes)
        {
            DerNode setNode = DerParser.ReadNode(iapBytes, 0, iapBytes.Length);
            var iap = new AppleInAppPurchaseReceipt();

            List<DerNode> attrs = setNode.ReadChildren();
            for (int i = 0; i < attrs.Count; i++)
            {
                DerNode attr = attrs[i];
                if (attr.Tag != 0x30) continue;
                List<DerNode> fields = attr.ReadChildren();
                if (fields.Count < 3) continue;

                long type = fields[0].ReadInt64();
                byte[] valBytes = fields[2].CopyContent();

                switch (type)
                {
                    case 1701: iap.quantity = (int)ReadInnerInt(valBytes); break;
                    case 1702: iap.productID = ReadInnerString(valBytes); break;
                    case 1703: iap.transactionID = ReadInnerString(valBytes); break;
                    case 1704: iap.purchaseDate = ParseRfc3339(ReadInnerString(valBytes)); break;
                    case 1705: iap.originalTransactionIdentifier = ReadInnerString(valBytes); break;
                    case 1706: iap.originalPurchaseDate = ParseRfc3339(ReadInnerString(valBytes)); break;
                    case 1707: iap.productType = (int)ReadInnerInt(valBytes); break;
                    case 1708: iap.subscriptionExpirationDate = ParseRfc3339(ReadInnerString(valBytes)); break;
                    case 1712: iap.cancellationDate = ParseRfc3339(ReadInnerString(valBytes)); break;
                    case 1713: iap.isFreeTrial = (int)ReadInnerInt(valBytes); break;
                    case 1719: iap.isIntroductoryPricePeriod = (int)ReadInnerInt(valBytes); break;
                }
            }

            return iap;
        }

        private static string ReadInnerString(byte[] bytes)
        {
            if (bytes == null || bytes.Length == 0) return string.Empty;
            DerNode inner = DerParser.ReadNode(bytes, 0, bytes.Length);
            return inner.ReadUtf8OrAsciiString();
        }

        private static long ReadInnerInt(byte[] bytes)
        {
            if (bytes == null || bytes.Length == 0) return 0;
            DerNode inner = DerParser.ReadNode(bytes, 0, bytes.Length);
            return inner.ReadInt64();
        }

        private static DateTime ParseRfc3339(string s)
        {
            if (string.IsNullOrEmpty(s)) return DateTime.MinValue;
            if (DateTime.TryParse(s, CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal, out DateTime dt))
                return dt;
            throw new InvalidTimeFormat();
        }
    }

    public class AppleValidator
    {
        private readonly byte[] m_RootCertBytes;

        public AppleValidator(byte[] appleRootCertificate)
        {
            if (appleRootCertificate == null || appleRootCertificate.Length == 0)
                throw new InvalidX509Data();
            ValidateCertificateBytes(appleRootCertificate);
            m_RootCertBytes = appleRootCertificate;
        }

        internal static void ValidateCertificateBytes(byte[] raw)
        {
            try
            {
                using (var cert = LoadCertificate(raw))
                {
                    if (cert == null)
                        throw new InvalidX509Data();
                }
            }
            catch (IAPSecurityException)
            {
                throw;
            }
            catch
            {
                throw new InvalidX509Data();
            }
        }

        public AppleReceipt Validate(byte[] receiptData)
        {
            if (receiptData == null || receiptData.Length == 0)
                throw new InvalidReceiptDataException();

            Pkcs7SignedData signedData = DerParser.ParsePkcs7SignedData(receiptData);
            if (signedData.Certificates.Count == 0 || signedData.SignerInfos.Count == 0)
                throw new InvalidSignatureException();

            var ownedCerts = new List<X509Certificate2>(signedData.Certificates.Count + 1);
            try
            {
                X509Certificate2 rootCert = LoadCertificate(m_RootCertBytes);
                ownedCerts.Add(rootCert);

                var embeddedCerts = new List<X509Certificate2>(signedData.Certificates.Count);
                for (int i = 0; i < signedData.Certificates.Count; i++)
                {
                    X509Certificate2 cert = LoadCertificate(signedData.Certificates[i]);
                    ownedCerts.Add(cert);
                    embeddedCerts.Add(cert);
                }

                bool anyValidSigner = false;
                for (int s = 0; s < signedData.SignerInfos.Count; s++)
                {
                    Pkcs7SignerInfo signerInfo = signedData.SignerInfos[s];
                    X509Certificate2 signerCert = FindSignerCertificate(embeddedCerts, signerInfo);
                    if (signerCert == null) continue;

                    if (!VerifySignerSignature(signerCert, signerInfo, signedData.Payload))
                        throw new InvalidSignatureException();

                    if (!VerifyCertificateChain(signerCert, embeddedCerts, rootCert))
                        throw new InvalidSignatureException();

                    anyValidSigner = true;
                }

                if (!anyValidSigner)
                    throw new InvalidSignatureException();
            }
            catch (IAPSecurityException)
            {
                throw;
            }
            catch
            {
                throw new InvalidSignatureException();
            }
            finally
            {
                for (int i = 0; i < ownedCerts.Count; i++)
                    ownedCerts[i]?.Dispose();
            }

            return AppleReceiptParser.ParseReceiptPayload(signedData.Payload);
        }

        internal static X509Certificate2 LoadCertificate(byte[] raw)
        {
#if NET9_0_OR_GREATER
            return X509CertificateLoader.LoadCertificate(raw);
#else
            return new X509Certificate2(raw);
#endif
        }

        private static X509Certificate2 FindSignerCertificate(List<X509Certificate2> certs, Pkcs7SignerInfo signerInfo)
        {
            byte[] expectedSerial = StripLeadingZero(signerInfo.SerialNumberRaw);
            for (int i = 0; i < certs.Count; i++)
            {
                X509Certificate2 cert = certs[i];
                if (!AppleReceiptParser.ArrayEquals(cert.IssuerName.RawData, signerInfo.IssuerRaw))
                    continue;

                byte[] certSerialLe = cert.GetSerialNumber();
                var certSerialBe = new byte[certSerialLe.Length];
                for (int b = 0; b < certSerialLe.Length; b++)
                    certSerialBe[b] = certSerialLe[certSerialLe.Length - 1 - b];

                if (AppleReceiptParser.ArrayEquals(StripLeadingZero(certSerialBe), expectedSerial))
                    return cert;
            }
            return null;
        }

        private static byte[] StripLeadingZero(byte[] bytes)
        {
            if (bytes == null || bytes.Length <= 1)
                return bytes ?? Array.Empty<byte>();
            int start = 0;
            while (start < bytes.Length - 1 && bytes[start] == 0x00)
                start++;
            if (start == 0)
                return bytes;
            var trimmed = new byte[bytes.Length - start];
            System.Buffer.BlockCopy(bytes, start, trimmed, 0, trimmed.Length);
            return trimmed;
        }

        private static HashAlgorithmName ResolveHashAlgorithm(string oid)
        {
            switch (oid)
            {
                case "1.3.14.3.2.26": return HashAlgorithmName.SHA1;
                case "2.16.840.1.101.3.4.2.1": return HashAlgorithmName.SHA256;
                case "2.16.840.1.101.3.4.2.2": return HashAlgorithmName.SHA384;
                case "2.16.840.1.101.3.4.2.3": return HashAlgorithmName.SHA512;
                default: throw new InvalidSignatureException();
            }
        }

        private static byte[] ComputeHash(HashAlgorithmName alg, byte[] data)
        {
            if (alg == HashAlgorithmName.SHA1) { using (var h = SHA1.Create()) return h.ComputeHash(data); }
            if (alg == HashAlgorithmName.SHA256) { using (var h = SHA256.Create()) return h.ComputeHash(data); }
            if (alg == HashAlgorithmName.SHA384) { using (var h = SHA384.Create()) return h.ComputeHash(data); }
            if (alg == HashAlgorithmName.SHA512) { using (var h = SHA512.Create()) return h.ComputeHash(data); }
            throw new InvalidSignatureException();
        }

        private static bool VerifySignerSignature(X509Certificate2 signerCert, Pkcs7SignerInfo signerInfo, byte[] payload)
        {
            HashAlgorithmName hashAlg = ResolveHashAlgorithm(signerInfo.DigestAlgorithmOid);
            byte[] dataToVerify;

            if (signerInfo.SignedAttrsNode.HasValue)
            {
                DerNode attrsNode = signerInfo.SignedAttrsNode.Value;
                byte[] expectedDigest = ComputeHash(hashAlg, payload);
                byte[] foundDigest = ExtractMessageDigestAttr(attrsNode);
                if (foundDigest == null || !AppleReceiptParser.ArrayEquals(expectedDigest, foundDigest))
                    return false;

                dataToVerify = attrsNode.CopyAsDerSet();
            }
            else
            {
                dataToVerify = payload;
            }

            using (RSA rsa = signerCert.GetRSAPublicKey())
            {
                if (rsa != null)
                    return rsa.VerifyData(dataToVerify, signerInfo.Signature, hashAlg, RSASignaturePadding.Pkcs1);
            }

            using (ECDsa ecdsa = signerCert.GetECDsaPublicKey())
            {
                if (ecdsa != null)
                {
                    byte[] p1363Sig = ConvertDerEcdsaToP1363(signerInfo.Signature, (ecdsa.KeySize + 7) / 8);
                    return p1363Sig != null && ecdsa.VerifyData(dataToVerify, p1363Sig, hashAlg);
                }
            }

            return false;
        }

        private static byte[] ConvertDerEcdsaToP1363(byte[] derSig, int coordLen)
        {
            if (derSig == null || coordLen <= 0)
                return null;
            if (derSig.Length == coordLen * 2 && derSig[0] != 0x30)
                return derSig;
            try
            {
                DerNode seq = DerParser.ReadNode(derSig, 0, derSig.Length);
                if (seq.Tag != 0x30)
                    return null;
                List<DerNode> parts = seq.ReadChildren();
                if (parts.Count != 2 || parts[0].Tag != 0x02 || parts[1].Tag != 0x02)
                    return null;
                byte[] r = StripLeadingZero(parts[0].CopyContent());
                byte[] s = StripLeadingZero(parts[1].CopyContent());
                if (r.Length > coordLen || s.Length > coordLen)
                    return null;
                var result = new byte[coordLen * 2];
                System.Buffer.BlockCopy(r, 0, result, coordLen - r.Length, r.Length);
                System.Buffer.BlockCopy(s, 0, result, coordLen * 2 - s.Length, s.Length);
                return result;
            }
            catch
            {
                return null;
            }
        }

        private static byte[] ExtractMessageDigestAttr(DerNode signedAttrsNode)
        {
            List<DerNode> attrs = signedAttrsNode.ReadChildren();
            for (int i = 0; i < attrs.Count; i++)
            {
                if (attrs[i].Tag != 0x30) continue;
                List<DerNode> parts = attrs[i].ReadChildren();
                if (parts.Count < 2) continue;
                string oid = DerParser.ReadOid(parts[0]);
                if (oid == "1.2.840.113549.1.9.4")
                {
                    List<DerNode> values = parts[1].ReadChildren();
                    if (values.Count >= 1 && values[0].Tag == 0x04)
                        return values[0].CopyContent();
                }
            }
            return null;
        }

        private static bool VerifyCertificateChain(
            X509Certificate2 signerCert,
            List<X509Certificate2> embeddedCerts,
            X509Certificate2 rootCert)
        {
            using (var chain = new X509Chain())
            {
                chain.ChainPolicy.RevocationMode = X509RevocationMode.NoCheck;
                chain.ChainPolicy.VerificationFlags =
                    X509VerificationFlags.AllowUnknownCertificateAuthority |
                    X509VerificationFlags.IgnoreNotTimeValid;
                chain.ChainPolicy.ExtraStore.Add(rootCert);

                for (int i = 0; i < embeddedCerts.Count; i++)
                {
                    if (!ReferenceEquals(embeddedCerts[i], signerCert))
                        chain.ChainPolicy.ExtraStore.Add(embeddedCerts[i]);
                }

                if (!chain.Build(signerCert))
                    return false;

                for (int i = 0; i < chain.ChainElements.Count; i++)
                {
                    if (string.Equals(chain.ChainElements[i].Certificate.Thumbprint, rootCert.Thumbprint, StringComparison.OrdinalIgnoreCase))
                        return true;
                }
                return false;
            }
        }
    }

    public class CrossPlatformValidator
    {
        private readonly byte[] m_GooglePublicKey;
        private readonly byte[] m_AppleRootCert;
        private readonly string m_GoogleBundleId;
        private readonly string m_AppleBundleId;

        public CrossPlatformValidator(byte[] googlePublicKey, byte[] appleRootCert, string appBundleId)
            : this(googlePublicKey, appleRootCert, appBundleId, appBundleId)
        {
        }

        public CrossPlatformValidator(
            byte[] googlePublicKey,
            byte[] appleRootCert,
            byte[] unityChannelPublicKey_not_used,
            string appBundleId)
            : this(googlePublicKey, appleRootCert, appBundleId, appBundleId)
        {
        }

        public CrossPlatformValidator(
            byte[] googlePublicKey,
            byte[] appleRootCert,
            string googleBundleId,
            string appleBundleId)
        {
            if (googlePublicKey != null && googlePublicKey.Length > 0)
            {
                try
                {
                    using (var rsa = RSA.Create())
                    {
                        rsa.ImportSubjectPublicKeyInfo(googlePublicKey, out _);
                    }
                }
                catch (Exception ex)
                {
                    throw new InvalidPublicKeyException("Invalid Google Play public key: " + ex.Message);
                }
            }

            if (appleRootCert != null && appleRootCert.Length > 0)
            {
                try
                {
                    using (var cert = AppleValidator.LoadCertificate(appleRootCert))
                    {
                        if (cert == null)
                            throw new InvalidPublicKeyException("Invalid Apple root certificate.");
                    }
                }
                catch (InvalidPublicKeyException)
                {
                    throw;
                }
                catch (Exception ex)
                {
                    throw new InvalidPublicKeyException("Invalid Apple root certificate: " + ex.Message);
                }
            }

            m_GooglePublicKey = googlePublicKey;
            m_AppleRootCert = appleRootCert;
            m_GoogleBundleId = googleBundleId;
            m_AppleBundleId = appleBundleId;
        }

        public CrossPlatformValidator(
            byte[] googlePublicKey,
            byte[] appleRootCert,
            byte[] unityChannelPublicKey_not_used,
            string googleBundleId,
            string appleBundleId,
            string xiaomiBundleId_not_used)
            : this(googlePublicKey, appleRootCert, googleBundleId, appleBundleId)
        {
        }

        public IPurchaseReceipt[] Validate(string unityIAPReceipt)
        {
            if (string.IsNullOrEmpty(unityIAPReceipt))
                throw new InvalidReceiptDataException();

            if (!(MiniJson.JsonDecode(unityIAPReceipt) is Dictionary<string, object> wrapper))
                throw new InvalidReceiptDataException();

            string store = wrapper.GetString("Store", string.Empty);
            string payload = wrapper.GetString("Payload", string.Empty);

            if (string.Equals(store, "GooglePlay", StringComparison.Ordinal))
            {
                if (m_GooglePublicKey == null || m_GooglePublicKey.Length == 0)
                    throw new MissingStoreSecretException("Cannot validate a Google Play receipt without a Google Play public key.");

                return ValidateGooglePlay(payload);
            }

            if (string.Equals(store, "AppleAppStore", StringComparison.Ordinal) ||
                string.Equals(store, "MacAppStore", StringComparison.Ordinal))
            {
                if (m_AppleRootCert == null || m_AppleRootCert.Length == 0)
                    throw new MissingStoreSecretException("Cannot validate an Apple receipt without an Apple root certificate.");

                byte[] receiptBytes;
                try
                {
                    receiptBytes = Convert.FromBase64String(payload);
                }
                catch
                {
                    throw new InvalidReceiptDataException();
                }

                var validator = new AppleValidator(m_AppleRootCert);
                AppleReceipt receipt = validator.Validate(receiptBytes);
                if (!string.Equals(receipt.bundleID, m_AppleBundleId, StringComparison.Ordinal))
                    throw new InvalidBundleIdException();

                return receipt.inAppPurchaseReceipts ?? Array.Empty<IPurchaseReceipt>();
            }

            throw new StoreNotSupportedException("Store not supported: " + store);
        }

        private IPurchaseReceipt[] ValidateGooglePlay(string payload)
        {
            if (!(MiniJson.JsonDecode(payload) is Dictionary<string, object> payloadDict))
                throw new InvalidReceiptDataException();

            string json = payloadDict.GetString("json", string.Empty);
            string sigBase64 = payloadDict.GetString("signature", string.Empty);
            if (string.IsNullOrEmpty(json) || string.IsNullOrEmpty(sigBase64))
                throw new InvalidReceiptDataException();

            byte[] sigBytes;
            try
            {
                sigBytes = Convert.FromBase64String(sigBase64);
            }
            catch
            {
                throw new InvalidSignatureException();
            }

            using (var rsa = RSA.Create())
            {
                try
                {
                    rsa.ImportSubjectPublicKeyInfo(m_GooglePublicKey, out _);
                }
                catch (Exception ex)
                {
                    throw new InvalidPublicKeyException(ex.Message);
                }

                byte[] dataBytes = Encoding.UTF8.GetBytes(json);
                if (!rsa.VerifyData(dataBytes, sigBytes, HashAlgorithmName.SHA1, RSASignaturePadding.Pkcs1))
                    throw new InvalidSignatureException();
            }

            if (!(MiniJson.JsonDecode(json) is Dictionary<string, object> purchaseDict))
                throw new InvalidReceiptDataException();

            string packageName = purchaseDict.GetString("packageName", string.Empty);
            if (!string.Equals(packageName, m_GoogleBundleId, StringComparison.Ordinal))
                throw new InvalidBundleIdException();

            string productId = purchaseDict.GetString("productId", string.Empty);
            string orderId = purchaseDict.GetString("orderId", string.Empty);
            string purchaseToken = purchaseDict.GetString("purchaseToken", string.Empty);
            long purchaseTimeMs = purchaseDict.GetLong("purchaseTime");
            GooglePurchaseState state = (GooglePurchaseState)purchaseDict.GetLong("purchaseState");
            DateTime purchaseDate = new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc).AddMilliseconds(purchaseTimeMs);

            return new IPurchaseReceipt[]
            {
                new GooglePlayReceipt(productId, orderId, packageName, purchaseToken, purchaseDate, state),
            };
        }
    }
}
