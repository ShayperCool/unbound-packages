using System;
using System.Buffers.Binary;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using UnityEditor.Build.Content;
using UnityEngine;

namespace UnityEditor.Build.Pipeline.Utilities
{
    [Serializable]
    public struct RawHash : IEquatable<RawHash>
    {
        private readonly byte[] m_Bytes;

        internal RawHash(byte[] bytes)
        {
            m_Bytes = bytes;
        }

        public byte[] ToBytes()
        {
            if (m_Bytes == null)
                return new byte[16];
            byte[] copy = new byte[m_Bytes.Length];
            Buffer.BlockCopy(m_Bytes, 0, copy, 0, m_Bytes.Length);
            return copy;
        }

        public Hash128 ToHash128()
        {
            if (m_Bytes == null || m_Bytes.Length < 16)
                return default;
            ulong u0 = BinaryPrimitives.ReadUInt64LittleEndian(m_Bytes.AsSpan(0, 8));
            ulong u1 = BinaryPrimitives.ReadUInt64LittleEndian(m_Bytes.AsSpan(8, 8));
            return new Hash128(u0, u1);
        }

        public GUID ToGUID()
        {
            return new GUID(ToHash128().ToString());
        }

        public override string ToString()
        {
            if (m_Bytes == null || m_Bytes.Length == 0)
                return default(Hash128).ToString();

            char[] chars = new char[m_Bytes.Length * 2];
            const string hex = "0123456789abcdef";
            for (int i = 0; i < m_Bytes.Length; i++)
            {
                byte b = m_Bytes[i];
                chars[i * 2] = hex[b >> 4];
                chars[i * 2 + 1] = hex[b & 0xF];
            }
            return new string(chars);
        }

        public override bool Equals(object obj)
        {
            return obj is RawHash other && Equals(other);
        }

        public bool Equals(RawHash other)
        {
            if (ReferenceEquals(m_Bytes, other.m_Bytes))
                return true;
            if (m_Bytes == null || other.m_Bytes == null || m_Bytes.Length != other.m_Bytes.Length)
                return false;
            return m_Bytes.AsSpan().SequenceEqual(other.m_Bytes);
        }

        public override int GetHashCode()
        {
            if (m_Bytes == null || m_Bytes.Length == 0)
                return 0;
            unchecked
            {
                int hash = 17;
                for (int i = 0; i < m_Bytes.Length; i++)
                    hash = hash * 31 + m_Bytes[i];
                return hash;
            }
        }

        public static bool operator ==(RawHash left, RawHash right)
        {
            return left.Equals(right);
        }

        public static bool operator !=(RawHash left, RawHash right)
        {
            return !left.Equals(right);
        }
    }

    public static class HashingMethods
    {
        private static readonly byte[] s_Empty = Array.Empty<byte>();

        public static RawHash Calculate(object obj)
        {
            return ScriptableBuildPipeline.useV2Hasher
                ? Calculate<SpookyHash>(obj)
                : Calculate<MD4>(obj);
        }

        public static RawHash Calculate(params object[] objects)
        {
            return ScriptableBuildPipeline.useV2Hasher
                ? Calculate<SpookyHash>(objects)
                : Calculate<MD4>(objects);
        }

        public static RawHash Calculate(Hash128 hash1, Hash128 hash2)
        {
            using (var algo = CreateDefaultAlgorithm())
            {
                FeedHash128(algo, hash1);
                FeedHash128(algo, hash2);
                algo.TransformFinalBlock(s_Empty, 0, 0);
                return new RawHash(algo.Hash);
            }
        }

        public static RawHash Calculate<T>(object obj) where T : HashAlgorithm
        {
            using (var algo = CreateAlgorithm<T>())
            {
                FeedObject(algo, obj);
                algo.TransformFinalBlock(s_Empty, 0, 0);
                return new RawHash(algo.Hash);
            }
        }

        public static RawHash Calculate<T>(params object[] objects) where T : HashAlgorithm
        {
            using (var algo = CreateAlgorithm<T>())
            {
                if (objects != null)
                {
                    for (int i = 0; i < objects.Length; i++)
                        FeedObject(algo, objects[i]);
                }
                algo.TransformFinalBlock(s_Empty, 0, 0);
                return new RawHash(algo.Hash);
            }
        }

        public static RawHash CalculateStream(Stream stream)
        {
            return ScriptableBuildPipeline.useV2Hasher
                ? CalculateStream<SpookyHash>(stream)
                : CalculateStream<MD4>(stream);
        }

        public static RawHash CalculateStream<T>(Stream stream) where T : HashAlgorithm
        {
            if (stream == null)
                throw new ArgumentNullException(nameof(stream));

            using (var algo = CreateAlgorithm<T>())
            {
                byte[] digest = algo.ComputeHash(stream);
                return new RawHash(digest);
            }
        }

        public static RawHash CalculateFile(string filename)
        {
            return ScriptableBuildPipeline.useV2Hasher
                ? CalculateFile<SpookyHash>(filename)
                : CalculateFile<MD4>(filename);
        }

        public static RawHash CalculateFile<T>(string filePath) where T : HashAlgorithm
        {
            if (string.IsNullOrEmpty(filePath))
                throw new ArgumentException("File path cannot be null or empty.", nameof(filePath));

            using (var fs = new FileStream(filePath, FileMode.Open, FileAccess.Read, FileShare.Read))
            {
                return CalculateStream<T>(fs);
            }
        }

        private static HashAlgorithm CreateDefaultAlgorithm()
        {
            return ScriptableBuildPipeline.useV2Hasher
                ? (HashAlgorithm)SpookyHash.Create()
                : MD4.Create();
        }

        internal static HashAlgorithm CreateAlgorithm<T>() where T : HashAlgorithm
        {
            Type t = typeof(T);
            if (t == typeof(SpookyHash))
                return SpookyHash.Create();
            if (t == typeof(MD4))
                return MD4.Create();
            if (t == typeof(MD5))
                return MD5.Create();
            if (t == typeof(SHA1))
                return SHA1.Create();
            if (t == typeof(SHA256))
                return SHA256.Create();
            if (t == typeof(SHA384))
                return SHA384.Create();
            if (t == typeof(SHA512))
                return SHA512.Create();

            var createMethod = t.GetMethod("Create", BindingFlags.Public | BindingFlags.Static, null, Type.EmptyTypes, null);
            if (createMethod != null)
            {
                var created = createMethod.Invoke(null, null) as HashAlgorithm;
                if (created != null)
                    return created;
            }

            return Activator.CreateInstance<T>();
        }

        private static void FeedBytes(HashAlgorithm algo, byte[] data)
        {
            algo.TransformBlock(data, 0, data.Length, data, 0);
        }

        private static void FeedHash128(HashAlgorithm algo, Hash128 hash)
        {
            // Write each of the 4 32-bit little-endian words individually so chained SpookyHash matches Unity's exact vector
            ReadOnlySpan<byte> raw = MemoryMarshal.AsBytes(MemoryMarshal.CreateReadOnlySpan(ref hash, 1));
            byte[] word = new byte[4];
            for (int i = 0; i < 4; i++)
            {
                raw.Slice(i * 4, 4).CopyTo(word);
                algo.TransformBlock(word, 0, 4, word, 0);
            }
        }

        private sealed class ReferenceEqualityComparer : IEqualityComparer<object>
        {
            public static readonly ReferenceEqualityComparer Instance = new ReferenceEqualityComparer();
            public new bool Equals(object x, object y) => ReferenceEquals(x, y);
            public int GetHashCode(object obj) => RuntimeHelpers.GetHashCode(obj);
        }

        private static void FeedObject(HashAlgorithm algo, object obj)
        {
            FeedObject(algo, obj, new HashSet<object>(ReferenceEqualityComparer.Instance));
        }

        private static void FeedObject(HashAlgorithm algo, object obj, HashSet<object> visited)
        {
            if (obj == null)
                return;

            switch (obj)
            {
                case string s:
                    if (s.Length > 0)
                    {
                        byte[] utf8 = Encoding.UTF8.GetBytes(s);
                        FeedBytes(algo, utf8);
                    }
                    return;

                case byte[] bytes:
                    if (bytes.Length > 0)
                        FeedBytes(algo, bytes);
                    return;

                case Hash128 h:
                    FeedHash128(algo, h);
                    return;

                case RawHash rh:
                    FeedBytes(algo, rh.ToBytes());
                    return;

                case GUID g:
                    FeedBytes(algo, Encoding.UTF8.GetBytes(g.ToString()));
                    return;

                case ObjectIdentifier oid:
                    FeedObject(algo, oid.guid, visited);
                    FeedObject(algo, (int)oid.fileType, visited);
                    FeedObject(algo, oid.filePath, visited);
                    FeedObject(algo, oid.localIdentifierInFile, visited);
                    return;

                case bool b:
                    FeedBytes(algo, BitConverter.GetBytes(b));
                    return;

                case byte by:
                    FeedBytes(algo, new[] { by });
                    return;

                case sbyte sb:
                    FeedBytes(algo, new[] { (byte)sb });
                    return;

                case char ch:
                    FeedBytes(algo, BitConverter.GetBytes(ch));
                    return;

                case short sh:
                    FeedBytes(algo, BitConverter.GetBytes(sh));
                    return;

                case ushort ush:
                    FeedBytes(algo, BitConverter.GetBytes(ush));
                    return;

                case int i32:
                    FeedBytes(algo, BitConverter.GetBytes(i32));
                    return;

                case uint u32:
                    FeedBytes(algo, BitConverter.GetBytes(u32));
                    return;

                case long i64:
                    FeedBytes(algo, BitConverter.GetBytes(i64));
                    return;

                case ulong u64:
                    FeedBytes(algo, BitConverter.GetBytes(u64));
                    return;

                case float f32:
                    FeedBytes(algo, BitConverter.GetBytes(f32));
                    return;

                case double f64:
                    FeedBytes(algo, BitConverter.GetBytes(f64));
                    return;

                case Enum e:
                    if (Enum.GetUnderlyingType(e.GetType()) == typeof(ulong))
                        FeedObject(algo, Convert.ToUInt64(e), visited);
                    else
                        FeedObject(algo, Convert.ToInt64(e), visited);
                    return;

                case Type t:
                    FeedObject(algo, t.AssemblyQualifiedName ?? t.FullName ?? t.Name, visited);
                    return;

                case IEnumerable seq:
                    if (!visited.Add(seq))
                        return;
                    foreach (var item in seq)
                        FeedObject(algo, item, visited);
                    return;

                default:
                    FeedGenericObject(algo, obj, visited);
                    return;
            }
        }

        private static void FeedGenericObject(HashAlgorithm algo, object obj, HashSet<object> visited)
        {
            Type type = obj.GetType();
            if (!type.IsValueType && !visited.Add(obj))
                return;

            var fields = type.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            if (fields.Length == 0)
            {
                FeedObject(algo, obj.ToString(), visited);
                return;
            }

            for (int i = 0; i < fields.Length; i++)
            {
                var field = fields[i];
                if (field.IsNotSerialized)
                    continue;
                FeedObject(algo, field.GetValue(obj), visited);
            }
        }
    }
}
