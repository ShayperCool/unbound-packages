using System;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.CompilerServices;
using Unity.Collections;
using Unity.Collections.LowLevel.Unsafe;
using UnityEngine;

namespace Unity.Netcode
{
    public enum NetworkVariableReadPermission
    {
        Everyone = 0,
        Owner = 1,
    }

    public enum NetworkVariableWritePermission
    {
        Server = 0,
        Owner = 1,
    }

    [Serializable]
    public struct NetworkVariableUpdateTraits
    {
        public float MinSecondsBetweenUpdates;
        public float MaxSecondsBetweenUpdates;
    }

    [Serializable]
    public abstract class NetworkVariableBase : IDisposable
    {
        public const NetworkVariableReadPermission DefaultReadPerm = NetworkVariableReadPermission.Everyone;
        public const NetworkVariableWritePermission DefaultWritePerm = NetworkVariableWritePermission.Server;

        [SerializeField]
        public NetworkVariableUpdateTraits UpdateTraits;

        [NonSerialized]
        public readonly NetworkVariableReadPermission ReadPerm;

        [NonSerialized]
        private readonly NetworkVariableWritePermission m_WritePerm;

        [NonSerialized]
        protected NetworkBehaviour m_NetworkBehaviour;

        [NonSerialized]
        private bool m_IsDirty = true;

        [NonSerialized]
        internal string m_Name;

        [NonSerialized]
        internal float m_LastUpdateTime = float.NegativeInfinity;

        public string Name => m_Name ?? string.Empty;
        public NetworkVariableWritePermission WritePerm => m_WritePerm;

        protected NetworkVariableBase(
            NetworkVariableReadPermission readPerm = DefaultReadPerm,
            NetworkVariableWritePermission writePerm = DefaultWritePerm)
        {
            ReadPerm = readPerm;
            m_WritePerm = writePerm;
        }

        public void Initialize(NetworkBehaviour networkBehaviour)
        {
            m_NetworkBehaviour = networkBehaviour;
            OnInitialize();
        }

        public virtual void OnInitialize()
        {
        }

        public NetworkBehaviour GetBehaviour() => m_NetworkBehaviour;

        public void SetUpdateTraits(NetworkVariableUpdateTraits traits)
        {
            UpdateTraits = traits;
        }

        public bool CanClientRead(ulong clientId)
        {
            if (ReadPerm == NetworkVariableReadPermission.Everyone) return true;
            if (clientId == NetworkManager.ServerClientId) return true;
            if (m_NetworkBehaviour != null && m_NetworkBehaviour.NetworkObject != null)
            {
                return clientId == m_NetworkBehaviour.OwnerClientId;
            }
            return false;
        }

        public bool CanClientWrite(ulong clientId)
        {
            if (m_WritePerm == NetworkVariableWritePermission.Server)
            {
                return clientId == NetworkManager.ServerClientId;
            }
            if (m_WritePerm == NetworkVariableWritePermission.Owner)
            {
                if (m_NetworkBehaviour != null && m_NetworkBehaviour.NetworkObject != null)
                {
                    return clientId == m_NetworkBehaviour.OwnerClientId;
                }
                return true;
            }
            return false;
        }

        public virtual bool IsDirty() => m_IsDirty;

        public virtual void SetDirty(bool isDirty)
        {
            m_IsDirty = isDirty;
            if (isDirty)
            {
                MarkNetworkBehaviourDirty();
            }
        }

        public virtual void ResetDirty()
        {
            m_IsDirty = false;
        }

        public virtual bool ExceedsDirtinessThreshold() => true;

        protected void MarkNetworkBehaviourDirty()
        {
            m_NetworkBehaviour?.MarkVariablesDirty();
        }

        public abstract void WriteDelta(FastBufferWriter writer);
        public abstract void WriteField(FastBufferWriter writer);
        public abstract void ReadField(FastBufferReader reader);
        public abstract void ReadDelta(FastBufferReader reader, bool keepDirtyDelta);

        internal virtual void WriteFullDelta(FastBufferWriter writer)
        {
            WriteDelta(writer);
        }

        public virtual void Dispose()
        {
        }
    }

    public class UserNetworkVariableSerialization<T>
    {
        public delegate void WriteValueDelegate(FastBufferWriter writer, in T value);
        public delegate void ReadValueDelegate(FastBufferReader reader, out T value);
        public delegate void WriteDeltaDelegate(FastBufferWriter writer, in T value, in T previousValue);
        public delegate void ReadDeltaDelegate(FastBufferReader reader, ref T value);
        public delegate void DuplicateValueDelegate(in T value, ref T duplicatedValue);

        public static WriteValueDelegate WriteValue;
        public static ReadValueDelegate ReadValue;
        public static WriteDeltaDelegate WriteDelta;
        public static ReadDeltaDelegate ReadDelta;
        public static DuplicateValueDelegate DuplicateValue;

        public UserNetworkVariableSerialization() { }
    }

    [Serializable]
    public static class NetworkVariableSerialization<T>
    {
        public delegate bool EqualsDelegate(ref T a, ref T b);

        internal delegate void WriteImplDelegate(FastBufferWriter writer, ref T value);
        internal delegate void ReadImplDelegate(FastBufferReader reader, ref T value);
        internal delegate void WriteDeltaImplDelegate(FastBufferWriter writer, ref T value, ref T previousValue);
        internal delegate void ReadDeltaImplDelegate(FastBufferReader reader, ref T value);
        internal delegate void DuplicateImplDelegate(in T value, ref T duplicatedValue);

        internal static WriteImplDelegate s_Write;
        internal static ReadImplDelegate s_Read;
        internal static WriteDeltaImplDelegate s_WriteDelta;
        internal static ReadDeltaImplDelegate s_ReadDelta;
        internal static DuplicateImplDelegate s_Duplicate;
        internal static EqualsDelegate s_AreEqual;

        public static EqualsDelegate AreEqual
        {
            get
            {
                if (s_AreEqual == null) EnsureInitialized();
                return s_AreEqual;
            }
        }

        static NetworkVariableSerialization()
        {
            EnsureInitialized();
        }

        internal static void EnsureInitialized()
        {
            if (s_Write != null && s_AreEqual != null) return;
            NetworkVariableSerializationTypedInitializers.AutoInitialize<T>();
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static void Write(FastBufferWriter writer, ref T value)
        {
            if (UserNetworkVariableSerialization<T>.WriteValue != null)
            {
                UserNetworkVariableSerialization<T>.WriteValue(writer, in value);
                return;
            }
            if (s_Write == null) EnsureInitialized();
            s_Write(writer, ref value);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static void Read(FastBufferReader reader, ref T value)
        {
            if (UserNetworkVariableSerialization<T>.ReadValue != null)
            {
                UserNetworkVariableSerialization<T>.ReadValue(reader, out value);
                return;
            }
            if (s_Read == null) EnsureInitialized();
            s_Read(reader, ref value);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static void WriteDelta(FastBufferWriter writer, ref T value, ref T previousValue)
        {
            if (UserNetworkVariableSerialization<T>.WriteDelta != null)
            {
                UserNetworkVariableSerialization<T>.WriteDelta(writer, in value, in previousValue);
                return;
            }
            if (s_WriteDelta != null)
            {
                s_WriteDelta(writer, ref value, ref previousValue);
                return;
            }
            Write(writer, ref value);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static void ReadDelta(FastBufferReader reader, ref T value)
        {
            if (UserNetworkVariableSerialization<T>.ReadDelta != null)
            {
                UserNetworkVariableSerialization<T>.ReadDelta(reader, ref value);
                return;
            }
            if (s_ReadDelta != null)
            {
                s_ReadDelta(reader, ref value);
                return;
            }
            Read(reader, ref value);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static void Duplicate(in T value, ref T duplicatedValue)
        {
            if (UserNetworkVariableSerialization<T>.DuplicateValue != null)
            {
                UserNetworkVariableSerialization<T>.DuplicateValue(in value, ref duplicatedValue);
                return;
            }
            if (s_Duplicate != null)
            {
                s_Duplicate(in value, ref duplicatedValue);
                return;
            }
            duplicatedValue = value;
        }
    }

    public static class NetworkVariableSerializationTypedInitializers
    {
        public static unsafe void InitializeSerializer_UnmanagedByMemcpy<T>() where T : unmanaged
        {
            NetworkVariableSerialization<T>.s_Write = static (FastBufferWriter writer, ref T value) =>
            {
                writer.WriteUnmanagedSafe(in value);
            };
            NetworkVariableSerialization<T>.s_Read = static (FastBufferReader reader, ref T value) =>
            {
                reader.ReadUnmanagedSafe(out value);
            };
            NetworkVariableSerialization<T>.s_WriteDelta = static (FastBufferWriter writer, ref T value, ref T prev) =>
            {
                writer.WriteUnmanagedSafe(in value);
            };
            NetworkVariableSerialization<T>.s_ReadDelta = static (FastBufferReader reader, ref T value) =>
            {
                reader.ReadUnmanagedSafe(out value);
            };
            NetworkVariableSerialization<T>.s_Duplicate = static (in T value, ref T dst) =>
            {
                dst = value;
            };
        }

        public static unsafe void InitializeSerializer_UnmanagedByMemcpyArray<T>() where T : unmanaged
        {
            NetworkVariableSerialization<T[]>.s_Write = static (FastBufferWriter writer, ref T[] value) =>
            {
                int len = value == null ? -1 : value.Length;
                writer.WriteUnmanagedSafe(in len);
                if (len > 0)
                {
                    int byteLen = len * sizeof(T);
                    if (!writer.TryBeginWrite(byteLen)) throw new OverflowException();
                    fixed (T* src = value)
                    {
                        writer.WriteBytes((byte*)src, byteLen);
                    }
                }
            };
            NetworkVariableSerialization<T[]>.s_Read = static (FastBufferReader reader, ref T[] value) =>
            {
                reader.ReadUnmanagedSafe(out int len);
                if (len < 0) { value = null; return; }
                if (len == 0) { value = Array.Empty<T>(); return; }
                int byteLen = len * sizeof(T);
                if (!reader.TryBeginRead(byteLen)) throw new OverflowException();
                value = new T[len];
                fixed (T* dst = value)
                {
                    reader.ReadBytes((byte*)dst, byteLen);
                }
            };
            NetworkVariableSerialization<T[]>.s_Duplicate = static (in T[] value, ref T[] dst) =>
            {
                if (value == null) { dst = null; return; }
                dst = new T[value.Length];
                Array.Copy(value, dst, value.Length);
            };
        }

        public static void InitializeSerializer_UnmanagedINetworkSerializable<T>() where T : unmanaged, INetworkSerializable
        {
            NetworkVariableSerialization<T>.s_Write = static (FastBufferWriter writer, ref T value) =>
            {
                writer.WriteNetworkSerializable(in value);
            };
            NetworkVariableSerialization<T>.s_Read = static (FastBufferReader reader, ref T value) =>
            {
                reader.ReadNetworkSerializable(out value);
            };
            NetworkVariableSerialization<T>.s_WriteDelta = static (FastBufferWriter writer, ref T value, ref T prev) =>
            {
                writer.WriteNetworkSerializable(in value);
            };
            NetworkVariableSerialization<T>.s_ReadDelta = static (FastBufferReader reader, ref T value) =>
            {
                reader.ReadNetworkSerializable(out value);
            };
            NetworkVariableSerialization<T>.s_Duplicate = static (in T value, ref T dst) =>
            {
                dst = value;
            };
        }

        public static void InitializeSerializer_UnmanagedINetworkSerializableArray<T>() where T : unmanaged, INetworkSerializable
        {
            NetworkVariableSerialization<T[]>.s_Write = static (FastBufferWriter writer, ref T[] value) =>
            {
                writer.WriteNetworkSerializable(value);
            };
            NetworkVariableSerialization<T[]>.s_Read = static (FastBufferReader reader, ref T[] value) =>
            {
                reader.ReadNetworkSerializable(out value);
            };
            NetworkVariableSerialization<T[]>.s_Duplicate = static (in T[] value, ref T[] dst) =>
            {
                if (value == null) { dst = null; return; }
                dst = new T[value.Length];
                Array.Copy(value, dst, value.Length);
            };
        }

        public static void InitializeSerializer_ManagedINetworkSerializable<T>() where T : class, INetworkSerializable, new()
        {
            InitializeSerializer_AnyINetworkSerializable<T>();
        }

        internal static void InitializeSerializer_AnyINetworkSerializable<T>() where T : INetworkSerializable, new()
        {
            NetworkVariableSerialization<T>.s_Write = static (FastBufferWriter writer, ref T value) =>
            {
                writer.WriteNetworkSerializable(in value);
            };
            NetworkVariableSerialization<T>.s_Read = static (FastBufferReader reader, ref T value) =>
            {
                reader.ReadNetworkSerializable(out value);
            };
            NetworkVariableSerialization<T>.s_WriteDelta = static (FastBufferWriter writer, ref T value, ref T prev) =>
            {
                writer.WriteNetworkSerializable(in value);
            };
            NetworkVariableSerialization<T>.s_ReadDelta = static (FastBufferReader reader, ref T value) =>
            {
                reader.ReadNetworkSerializable(out value);
            };
            NetworkVariableSerialization<T>.s_Duplicate = static (in T value, ref T dst) =>
            {
                if (!typeof(T).IsValueType && value == null) { dst = default; return; }
                using var w = new FastBufferWriter(64, Allocator.Temp, 65536);
                w.WriteNetworkSerializable(in value);
                using var r = new FastBufferReader(w, Allocator.Temp);
                r.ReadNetworkSerializable(out dst);
            };
        }

        internal static void InitializeEqualityChecker_GenericIEquatable<T>() where T : IEquatable<T>
        {
            NetworkVariableSerialization<T>.s_AreEqual = static (ref T a, ref T b) =>
            {
                if (!typeof(T).IsValueType)
                {
                    if (ReferenceEquals(a, b)) return true;
                    if (a == null || b == null) return false;
                }
                return a.Equals(b);
            };
        }

        internal static void InitializeEqualityChecker_Default<T>()
        {
            NetworkVariableSerialization<T>.s_AreEqual = static (ref T a, ref T b) => EqualityComparer<T>.Default.Equals(a, b);
        }

        public static void InitializeSerializer_FixedString<T>() where T : unmanaged, INativeList<byte>, IUTF8Bytes
        {
            NetworkVariableSerialization<T>.s_Write = static (FastBufferWriter writer, ref T value) =>
            {
                writer.WriteValueSafe(in value, default(FastBufferWriter.ForFixedStrings));
            };
            NetworkVariableSerialization<T>.s_Read = static (FastBufferReader reader, ref T value) =>
            {
                reader.ReadValueSafeInPlace(ref value, default(FastBufferWriter.ForFixedStrings));
            };
            NetworkVariableSerialization<T>.s_WriteDelta = static (FastBufferWriter writer, ref T value, ref T prev) =>
            {
                writer.WriteValueSafe(in value, default(FastBufferWriter.ForFixedStrings));
            };
            NetworkVariableSerialization<T>.s_ReadDelta = static (FastBufferReader reader, ref T value) =>
            {
                reader.ReadValueSafeInPlace(ref value, default(FastBufferWriter.ForFixedStrings));
            };
            NetworkVariableSerialization<T>.s_Duplicate = static (in T value, ref T dst) =>
            {
                dst = value;
            };
        }

        public static void InitializeSerializer_FixedStringArray<T>() where T : unmanaged, INativeList<byte>, IUTF8Bytes
        {
            NetworkVariableSerialization<T[]>.s_Write = static (FastBufferWriter writer, ref T[] value) =>
            {
                writer.WriteValueSafe(value, default(FastBufferWriter.ForFixedStrings));
            };
            NetworkVariableSerialization<T[]>.s_Read = static (FastBufferReader reader, ref T[] value) =>
            {
                reader.ReadValueSafe(out value, default(FastBufferWriter.ForFixedStrings));
            };
            NetworkVariableSerialization<T[]>.s_Duplicate = static (in T[] value, ref T[] dst) =>
            {
                if (value == null) { dst = null; return; }
                dst = new T[value.Length];
                Array.Copy(value, dst, value.Length);
            };
        }

        public static void InitializeSerializer_List<T>()
        {
            NetworkVariableSerialization<List<T>>.s_Write = static (FastBufferWriter writer, ref List<T> value) =>
            {
                int count = value == null ? -1 : value.Count;
                writer.WriteUnmanagedSafe(in count);
                if (count > 0)
                {
                    for (int i = 0; i < count; i++)
                    {
                        T item = value[i];
                        NetworkVariableSerialization<T>.Write(writer, ref item);
                    }
                }
            };
            NetworkVariableSerialization<List<T>>.s_Read = static (FastBufferReader reader, ref List<T> value) =>
            {
                reader.ReadUnmanagedSafe(out int count);
                if (count < 0) { value = null; return; }
                value ??= new List<T>(count);
                value.Clear();
                for (int i = 0; i < count; i++)
                {
                    T item = default;
                    NetworkVariableSerialization<T>.Read(reader, ref item);
                    value.Add(item);
                }
            };
        }

        public static void InitializeSerializer_HashSet<T>()
        {
            NetworkVariableSerialization<HashSet<T>>.s_Write = static (FastBufferWriter writer, ref HashSet<T> value) =>
            {
                int count = value == null ? -1 : value.Count;
                writer.WriteUnmanagedSafe(in count);
                if (count > 0)
                {
                    foreach (var item in value)
                    {
                        T copy = item;
                        NetworkVariableSerialization<T>.Write(writer, ref copy);
                    }
                }
            };
            NetworkVariableSerialization<HashSet<T>>.s_Read = static (FastBufferReader reader, ref HashSet<T> value) =>
            {
                reader.ReadUnmanagedSafe(out int count);
                if (count < 0) { value = null; return; }
                value ??= new HashSet<T>();
                value.Clear();
                for (int i = 0; i < count; i++)
                {
                    T item = default;
                    NetworkVariableSerialization<T>.Read(reader, ref item);
                    value.Add(item);
                }
            };
        }

        public static void InitializeSerializer_Dictionary<TKey, TVal>() where TKey : IEquatable<TKey>
        {
            NetworkVariableSerialization<Dictionary<TKey, TVal>>.s_Write = static (FastBufferWriter writer, ref Dictionary<TKey, TVal> value) =>
            {
                int count = value == null ? -1 : value.Count;
                writer.WriteUnmanagedSafe(in count);
                if (count > 0)
                {
                    foreach (var kv in value)
                    {
                        TKey k = kv.Key;
                        TVal v = kv.Value;
                        NetworkVariableSerialization<TKey>.Write(writer, ref k);
                        NetworkVariableSerialization<TVal>.Write(writer, ref v);
                    }
                }
            };
            NetworkVariableSerialization<Dictionary<TKey, TVal>>.s_Read = static (FastBufferReader reader, ref Dictionary<TKey, TVal> value) =>
            {
                reader.ReadUnmanagedSafe(out int count);
                if (count < 0) { value = null; return; }
                value ??= new Dictionary<TKey, TVal>(count);
                value.Clear();
                for (int i = 0; i < count; i++)
                {
                    TKey k = default;
                    TVal v = default;
                    NetworkVariableSerialization<TKey>.Read(reader, ref k);
                    NetworkVariableSerialization<TVal>.Read(reader, ref v);
                    value[k] = v;
                }
            };
        }

        public static void InitializeEqualityChecker_UnmanagedIEquatable<T>() where T : unmanaged, IEquatable<T>
        {
            NetworkVariableSerialization<T>.s_AreEqual = static (ref T a, ref T b) => a.Equals(b);
        }

        public static unsafe void InitializeEqualityChecker_UnmanagedValueEquals<T>() where T : unmanaged
        {
            NetworkVariableSerialization<T>.s_AreEqual = static (ref T a, ref T b) =>
            {
                fixed (T* pa = &a)
                fixed (T* pb = &b)
                {
                    return UnsafeUtility.MemCmp(pa, pb, sizeof(T)) == 0;
                }
            };
        }

        public static void InitializeEqualityChecker_UnmanagedIEquatableArray<T>() where T : unmanaged, IEquatable<T>
        {
            NetworkVariableSerialization<T[]>.s_AreEqual = static (ref T[] a, ref T[] b) =>
            {
                if (ReferenceEquals(a, b)) return true;
                if (a == null || b == null || a.Length != b.Length) return false;
                for (int i = 0; i < a.Length; i++)
                {
                    if (!a[i].Equals(b[i])) return false;
                }
                return true;
            };
        }

        public static unsafe void InitializeEqualityChecker_UnmanagedValueEqualsArray<T>() where T : unmanaged
        {
            NetworkVariableSerialization<T[]>.s_AreEqual = static (ref T[] a, ref T[] b) =>
            {
                if (ReferenceEquals(a, b)) return true;
                if (a == null || b == null || a.Length != b.Length) return false;
                if (a.Length == 0) return true;
                fixed (T* pa = a)
                fixed (T* pb = b)
                {
                    return UnsafeUtility.MemCmp(pa, pb, a.Length * sizeof(T)) == 0;
                }
            };
        }

        public static void InitializeEqualityChecker_ManagedIEquatable<T>() where T : class, IEquatable<T>
        {
            NetworkVariableSerialization<T>.s_AreEqual = static (ref T a, ref T b) =>
            {
                if (ReferenceEquals(a, b)) return true;
                if (a == null || b == null) return false;
                return a.Equals(b);
            };
        }

        public static void InitializeEqualityChecker_ManagedClassEquals<T>() where T : class
        {
            NetworkVariableSerialization<T>.s_AreEqual = static (ref T a, ref T b) => EqualityComparer<T>.Default.Equals(a, b);
        }

        public static void InitializeEqualityChecker_List<T>()
        {
            NetworkVariableSerialization<List<T>>.s_AreEqual = static (ref List<T> a, ref List<T> b) =>
            {
                if (ReferenceEquals(a, b)) return true;
                if (a == null || b == null || a.Count != b.Count) return false;
                var eq = NetworkVariableSerialization<T>.AreEqual;
                for (int i = 0; i < a.Count; i++)
                {
                    T va = a[i];
                    T vb = b[i];
                    if (!eq(ref va, ref vb)) return false;
                }
                return true;
            };
        }

        public static void InitializeEqualityChecker_HashSet<T>() where T : IEquatable<T>
        {
            NetworkVariableSerialization<HashSet<T>>.s_AreEqual = static (ref HashSet<T> a, ref HashSet<T> b) =>
            {
                if (ReferenceEquals(a, b)) return true;
                if (a == null || b == null || a.Count != b.Count) return false;
                return a.SetEquals(b);
            };
        }

        public static void InitializeEqualityChecker_Dictionary<TKey, TVal>() where TKey : IEquatable<TKey>
        {
            NetworkVariableSerialization<Dictionary<TKey, TVal>>.s_AreEqual = static (ref Dictionary<TKey, TVal> a, ref Dictionary<TKey, TVal> b) =>
            {
                if (ReferenceEquals(a, b)) return true;
                if (a == null || b == null || a.Count != b.Count) return false;
                var eq = NetworkVariableSerialization<TVal>.AreEqual;
                foreach (var kv in a)
                {
                    if (!b.TryGetValue(kv.Key, out var bv)) return false;
                    TVal av = kv.Value;
                    if (!eq(ref av, ref bv)) return false;
                }
                return true;
            };
        }

        // One-time static initialization fallback so standalone EditMode tests and all standard types
        // work with zero boxing / zero GC allocation on every subsequent Write/Read/Equals call.
        internal static void AutoInitialize<T>()
        {
            Type type = typeof(T);

            // String
            if (type == typeof(string))
            {
                NetworkVariableSerialization<string>.s_Write = static (FastBufferWriter w, ref string v) => w.WriteValueSafe(v);
                NetworkVariableSerialization<string>.s_Read = static (FastBufferReader r, ref string v) => r.ReadValueSafe(out v);
                NetworkVariableSerialization<string>.s_AreEqual = static (ref string a, ref string b) => string.Equals(a, b, StringComparison.Ordinal);
                NetworkVariableSerialization<string>.s_Duplicate = static (in string v, ref string d) => d = v;
                return;
            }

            // Unmanaged value types (primitives, enums, Unity math structs, FixedString*, INetworkSerializable structs, INetworkSerializeByMemcpy)
            if (type.IsValueType && !RuntimeHelpers.IsReferenceOrContainsReferences<T>())
            {
                // Equality checker (one-time generic instantiation, zero boxing at call time)
                if (NetworkVariableSerialization<T>.s_AreEqual == null)
                {
                    if (typeof(IEquatable<T>).IsAssignableFrom(type))
                    {
                        var eqMethod = typeof(NetworkVariableSerializationTypedInitializers)
                            .GetMethod(nameof(InitializeEqualityChecker_UnmanagedIEquatable), BindingFlags.Public | BindingFlags.Static)
                            .MakeGenericMethod(type);
                        eqMethod.Invoke(null, null);
                    }
                    else
                    {
                        var eqMethod = typeof(NetworkVariableSerializationTypedInitializers)
                            .GetMethod(nameof(InitializeEqualityChecker_UnmanagedValueEquals), BindingFlags.Public | BindingFlags.Static)
                            .MakeGenericMethod(type);
                        eqMethod.Invoke(null, null);
                    }
                }

                // Serializer
                if (NetworkVariableSerialization<T>.s_Write == null)
                {
                    if (typeof(INetworkSerializable).IsAssignableFrom(type))
                    {
                        var m = typeof(NetworkVariableSerializationTypedInitializers)
                            .GetMethod(nameof(InitializeSerializer_UnmanagedINetworkSerializable), BindingFlags.Public | BindingFlags.Static)
                            .MakeGenericMethod(type);
                        m.Invoke(null, null);
                    }
                    else if (typeof(IUTF8Bytes).IsAssignableFrom(type) && typeof(INativeList<byte>).IsAssignableFrom(type))
                    {
                        var m = typeof(NetworkVariableSerializationTypedInitializers)
                            .GetMethod(nameof(InitializeSerializer_FixedString), BindingFlags.Public | BindingFlags.Static)
                            .MakeGenericMethod(type);
                        m.Invoke(null, null);
                    }
                    else
                    {
                        var m = typeof(NetworkVariableSerializationTypedInitializers)
                            .GetMethod(nameof(InitializeSerializer_UnmanagedByMemcpy), BindingFlags.Public | BindingFlags.Static)
                            .MakeGenericMethod(type);
                        m.Invoke(null, null);
                    }
                }
                return;
            }

            // Managed structs & classes implementing INetworkSerializable (including structs with string/reference fields!)
            if (typeof(INetworkSerializable).IsAssignableFrom(type)
                && !type.IsAbstract
                && !type.IsInterface
                && (type.IsValueType || type.GetConstructor(Type.EmptyTypes) != null))
            {
                if (NetworkVariableSerialization<T>.s_Write == null)
                {
                    var m = typeof(NetworkVariableSerializationTypedInitializers)
                        .GetMethod(nameof(InitializeSerializer_AnyINetworkSerializable), BindingFlags.NonPublic | BindingFlags.Static)
                        .MakeGenericMethod(type);
                    m.Invoke(null, null);
                }
                if (NetworkVariableSerialization<T>.s_AreEqual == null)
                {
                    if (typeof(IEquatable<T>).IsAssignableFrom(type))
                    {
                        var eqMethod = typeof(NetworkVariableSerializationTypedInitializers)
                            .GetMethod(nameof(InitializeEqualityChecker_GenericIEquatable), BindingFlags.NonPublic | BindingFlags.Static)
                            .MakeGenericMethod(type);
                        eqMethod.Invoke(null, null);
                    }
                    else
                    {
                        var eqMethod = typeof(NetworkVariableSerializationTypedInitializers)
                            .GetMethod(nameof(InitializeEqualityChecker_Default), BindingFlags.NonPublic | BindingFlags.Static)
                            .MakeGenericMethod(type);
                        eqMethod.Invoke(null, null);
                    }
                }
                return;
            }

            // Fallback equality
            if (NetworkVariableSerialization<T>.s_AreEqual == null)
            {
                NetworkVariableSerialization<T>.s_AreEqual = static (ref T a, ref T b) => EqualityComparer<T>.Default.Equals(a, b);
            }
            if (NetworkVariableSerialization<T>.s_Write == null)
            {
                NetworkVariableSerialization<T>.s_Write = static (FastBufferWriter w, ref T v) =>
                {
                    throw new NotSupportedException($"NetworkVariable<{typeof(T).FullName}> has no registered serializer.");
                };
                NetworkVariableSerialization<T>.s_Read = static (FastBufferReader r, ref T v) =>
                {
                    throw new NotSupportedException($"NetworkVariable<{typeof(T).FullName}> has no registered serializer.");
                };
            }
        }
    }
}
