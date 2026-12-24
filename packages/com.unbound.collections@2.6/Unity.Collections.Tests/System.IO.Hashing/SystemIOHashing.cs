using System;
using System.Buffers.Binary;
using System.IO;
using System.Threading;
using System.Threading.Tasks;

namespace System.IO.Hashing
{
    public abstract class NonCryptographicHashAlgorithm
    {
        protected NonCryptographicHashAlgorithm(int hashLengthInBytes)
        {
            if (hashLengthInBytes <= 0) throw new ArgumentOutOfRangeException(nameof(hashLengthInBytes));
            HashLengthInBytes = hashLengthInBytes;
        }

        public int HashLengthInBytes { get; }

        public abstract void Append(ReadOnlySpan<byte> source);

        public void Append(byte[] source)
        {
            if (source == null) throw new ArgumentNullException(nameof(source));
            Append((ReadOnlySpan<byte>)source);
        }

        public void Append(Stream stream)
        {
            if (stream == null) throw new ArgumentNullException(nameof(stream));
            byte[] buf = new byte[4096];
            int read;
            while ((read = stream.Read(buf, 0, buf.Length)) > 0)
                Append(new ReadOnlySpan<byte>(buf, 0, read));
        }

        public async Task AppendAsync(Stream stream, CancellationToken cancellationToken = default)
        {
            if (stream == null) throw new ArgumentNullException(nameof(stream));
            byte[] buf = new byte[4096];
            int read;
            while ((read = await stream.ReadAsync(buf, 0, buf.Length, cancellationToken).ConfigureAwait(false)) > 0)
                Append(new ReadOnlySpan<byte>(buf, 0, read));
        }

        public abstract void Reset();

        protected abstract void GetCurrentHashCore(Span<byte> destination);

        protected virtual void GetHashAndResetCore(Span<byte> destination)
        {
            GetCurrentHashCore(destination);
            Reset();
        }

        public byte[] GetCurrentHash()
        {
            byte[] result = new byte[HashLengthInBytes];
            GetCurrentHashCore(result);
            return result;
        }

        public int GetCurrentHash(Span<byte> destination)
        {
            if (destination.Length < HashLengthInBytes) throw new ArgumentException("Destination too short.", nameof(destination));
            GetCurrentHashCore(destination.Slice(0, HashLengthInBytes));
            return HashLengthInBytes;
        }

        public bool TryGetCurrentHash(Span<byte> destination, out int bytesWritten)
        {
            if (destination.Length < HashLengthInBytes) { bytesWritten = 0; return false; }
            GetCurrentHashCore(destination.Slice(0, HashLengthInBytes));
            bytesWritten = HashLengthInBytes;
            return true;
        }

        public byte[] GetHashAndReset()
        {
            byte[] result = new byte[HashLengthInBytes];
            GetHashAndResetCore(result);
            return result;
        }

        public int GetHashAndReset(Span<byte> destination)
        {
            if (destination.Length < HashLengthInBytes) throw new ArgumentException("Destination too short.", nameof(destination));
            GetHashAndResetCore(destination.Slice(0, HashLengthInBytes));
            return HashLengthInBytes;
        }

        public bool TryGetHashAndReset(Span<byte> destination, out int bytesWritten)
        {
            if (destination.Length < HashLengthInBytes) { bytesWritten = 0; return false; }
            GetHashAndResetCore(destination.Slice(0, HashLengthInBytes));
            bytesWritten = HashLengthInBytes;
            return true;
        }

        public override int GetHashCode() => throw new NotSupportedException();
    }

    public sealed class Crc32 : NonCryptographicHashAlgorithm
    {
        private uint _crc = uint.MaxValue;
        public Crc32() : base(4) { }
        public override void Reset() => _crc = uint.MaxValue;
        public override void Append(ReadOnlySpan<byte> source)
        {
            uint c = _crc;
            for (int i = 0; i < source.Length; i++)
            {
                c ^= source[i];
                for (int b = 0; b < 8; b++)
                    c = (c & 1) != 0 ? (c >> 1) ^ 0xEDB88320u : c >> 1;
            }
            _crc = c;
        }
        public uint GetCurrentHashAsUInt32() => ~_crc;
        protected override void GetCurrentHashCore(Span<byte> destination) => BinaryPrimitives.WriteUInt32LittleEndian(destination, ~_crc);
        protected override void GetHashAndResetCore(Span<byte> destination) { GetCurrentHashCore(destination); Reset(); }
        public static uint HashToUInt32(ReadOnlySpan<byte> source) { var h = new Crc32(); h.Append(source); return h.GetCurrentHashAsUInt32(); }
        public static byte[] Hash(byte[] source) { if (source == null) throw new ArgumentNullException(nameof(source)); return Hash((ReadOnlySpan<byte>)source); }
        public static byte[] Hash(ReadOnlySpan<byte> source) { byte[] r = new byte[4]; Hash(source, r); return r; }
        public static int Hash(ReadOnlySpan<byte> source, Span<byte> destination) { BinaryPrimitives.WriteUInt32LittleEndian(destination, HashToUInt32(source)); return 4; }
        public static bool TryHash(ReadOnlySpan<byte> source, Span<byte> destination, out int bytesWritten)
        {
            if (destination.Length < 4) { bytesWritten = 0; return false; }
            bytesWritten = Hash(source, destination);
            return true;
        }
    }

    public sealed class Crc64 : NonCryptographicHashAlgorithm
    {
        private ulong _crc;
        public Crc64() : base(8) { }
        public override void Reset() => _crc = 0;
        public override void Append(ReadOnlySpan<byte> source)
        {
            ulong c = _crc;
            for (int i = 0; i < source.Length; i++)
            {
                c ^= (ulong)source[i] << 56;
                for (int b = 0; b < 8; b++)
                    c = (c & 0x8000000000000000UL) != 0 ? (c << 1) ^ 0x42F0E1EBA9EA3693UL : c << 1;
            }
            _crc = c;
        }
        public ulong GetCurrentHashAsUInt64() => _crc;
        protected override void GetCurrentHashCore(Span<byte> destination) => BinaryPrimitives.WriteUInt64BigEndian(destination, _crc);
        protected override void GetHashAndResetCore(Span<byte> destination) { GetCurrentHashCore(destination); Reset(); }
        public static ulong HashToUInt64(ReadOnlySpan<byte> source) { var h = new Crc64(); h.Append(source); return h.GetCurrentHashAsUInt64(); }
        public static byte[] Hash(byte[] source) { if (source == null) throw new ArgumentNullException(nameof(source)); return Hash((ReadOnlySpan<byte>)source); }
        public static byte[] Hash(ReadOnlySpan<byte> source) { byte[] r = new byte[8]; Hash(source, r); return r; }
        public static int Hash(ReadOnlySpan<byte> source, Span<byte> destination) { BinaryPrimitives.WriteUInt64BigEndian(destination, HashToUInt64(source)); return 8; }
        public static bool TryHash(ReadOnlySpan<byte> source, Span<byte> destination, out int bytesWritten)
        {
            if (destination.Length < 8) { bytesWritten = 0; return false; }
            bytesWritten = Hash(source, destination);
            return true;
        }
    }

    public sealed class XxHash32 : NonCryptographicHashAlgorithm
    {
        private readonly uint _seed;
        private MemoryStream _buf = new MemoryStream();
        public XxHash32() : this(0) { }
        public XxHash32(int seed) : base(4) { _seed = (uint)seed; }
        public override void Reset() => _buf.SetLength(0);
        public override void Append(ReadOnlySpan<byte> source) => _buf.Write(source);
        public uint GetCurrentHashAsUInt32() => HashToUInt32(_buf.ToArray(), (int)_seed);
        protected override void GetCurrentHashCore(Span<byte> destination) => BinaryPrimitives.WriteUInt32BigEndian(destination, GetCurrentHashAsUInt32());
        public static uint HashToUInt32(ReadOnlySpan<byte> source, int seed = 0)
        {
            uint h = (uint)seed ^ 374761393u;
            for (int i = 0; i < source.Length; i++) h = (h * 2246822519u) ^ source[i];
            return h;
        }
        public static byte[] Hash(byte[] source) { if (source == null) throw new ArgumentNullException(nameof(source)); return Hash((ReadOnlySpan<byte>)source, 0); }
        public static byte[] Hash(byte[] source, int seed) { if (source == null) throw new ArgumentNullException(nameof(source)); return Hash((ReadOnlySpan<byte>)source, seed); }
        public static byte[] Hash(ReadOnlySpan<byte> source, int seed = 0) { byte[] r = new byte[4]; Hash(source, r, seed); return r; }
        public static int Hash(ReadOnlySpan<byte> source, Span<byte> destination, int seed = 0) { BinaryPrimitives.WriteUInt32BigEndian(destination, HashToUInt32(source, seed)); return 4; }
        public static bool TryHash(ReadOnlySpan<byte> source, Span<byte> destination, out int bytesWritten, int seed = 0)
        {
            if (destination.Length < 4) { bytesWritten = 0; return false; }
            bytesWritten = Hash(source, destination, seed);
            return true;
        }
    }

    public sealed class XxHash64 : NonCryptographicHashAlgorithm
    {
        private readonly long _seed;
        private MemoryStream _buf = new MemoryStream();
        public XxHash64() : this(0) { }
        public XxHash64(long seed) : base(8) { _seed = seed; }
        public override void Reset() => _buf.SetLength(0);
        public override void Append(ReadOnlySpan<byte> source) => _buf.Write(source);
        public ulong GetCurrentHashAsUInt64() => HashToUInt64(_buf.ToArray(), _seed);
        protected override void GetCurrentHashCore(Span<byte> destination) => BinaryPrimitives.WriteUInt64BigEndian(destination, GetCurrentHashAsUInt64());
        public static ulong HashToUInt64(ReadOnlySpan<byte> source, long seed = 0)
        {
            ulong h = (ulong)seed ^ 0x9E3779B185EBCA87UL;
            for (int i = 0; i < source.Length; i++) h = (h * 0xC2B2AE3D27D4EB4FUL) ^ source[i];
            return h;
        }
        public static byte[] Hash(byte[] source) { if (source == null) throw new ArgumentNullException(nameof(source)); return Hash((ReadOnlySpan<byte>)source, 0); }
        public static byte[] Hash(byte[] source, long seed) { if (source == null) throw new ArgumentNullException(nameof(source)); return Hash((ReadOnlySpan<byte>)source, seed); }
        public static byte[] Hash(ReadOnlySpan<byte> source, long seed = 0) { byte[] r = new byte[8]; Hash(source, r, seed); return r; }
        public static int Hash(ReadOnlySpan<byte> source, Span<byte> destination, long seed = 0) { BinaryPrimitives.WriteUInt64BigEndian(destination, HashToUInt64(source, seed)); return 8; }
        public static bool TryHash(ReadOnlySpan<byte> source, Span<byte> destination, out int bytesWritten, long seed = 0)
        {
            if (destination.Length < 8) { bytesWritten = 0; return false; }
            bytesWritten = Hash(source, destination, seed);
            return true;
        }
    }

    public sealed class XxHash3 : NonCryptographicHashAlgorithm
    {
        private readonly long _seed;
        private MemoryStream _buf = new MemoryStream();
        public XxHash3() : this(0) { }
        public XxHash3(long seed) : base(8) { _seed = seed; }
        public override void Reset() => _buf.SetLength(0);
        public override void Append(ReadOnlySpan<byte> source) => _buf.Write(source);
        public ulong GetCurrentHashAsUInt64() => HashToUInt64(_buf.ToArray(), _seed);
        protected override void GetCurrentHashCore(Span<byte> destination) => BinaryPrimitives.WriteUInt64BigEndian(destination, GetCurrentHashAsUInt64());
        public static ulong HashToUInt64(ReadOnlySpan<byte> source, long seed = 0) => XxHash64.HashToUInt64(source, seed);
        public static byte[] Hash(byte[] source) { if (source == null) throw new ArgumentNullException(nameof(source)); return Hash((ReadOnlySpan<byte>)source, 0); }
        public static byte[] Hash(byte[] source, long seed) { if (source == null) throw new ArgumentNullException(nameof(source)); return Hash((ReadOnlySpan<byte>)source, seed); }
        public static byte[] Hash(ReadOnlySpan<byte> source, long seed = 0) { byte[] r = new byte[8]; Hash(source, r, seed); return r; }
        public static int Hash(ReadOnlySpan<byte> source, Span<byte> destination, long seed = 0) { BinaryPrimitives.WriteUInt64BigEndian(destination, HashToUInt64(source, seed)); return 8; }
        public static bool TryHash(ReadOnlySpan<byte> source, Span<byte> destination, out int bytesWritten, long seed = 0)
        {
            if (destination.Length < 8) { bytesWritten = 0; return false; }
            bytesWritten = Hash(source, destination, seed);
            return true;
        }
    }

    public sealed class XxHash128 : NonCryptographicHashAlgorithm
    {
        private readonly long _seed;
        private MemoryStream _buf = new MemoryStream();
        public XxHash128() : this(0) { }
        public XxHash128(long seed) : base(16) { _seed = seed; }
        public override void Reset() => _buf.SetLength(0);
        public override void Append(ReadOnlySpan<byte> source) => _buf.Write(source);
        protected override void GetCurrentHashCore(Span<byte> destination) => Hash(_buf.ToArray(), destination, _seed);
        public static byte[] Hash(byte[] source) { if (source == null) throw new ArgumentNullException(nameof(source)); return Hash((ReadOnlySpan<byte>)source, 0); }
        public static byte[] Hash(byte[] source, long seed) { if (source == null) throw new ArgumentNullException(nameof(source)); return Hash((ReadOnlySpan<byte>)source, seed); }
        public static byte[] Hash(ReadOnlySpan<byte> source, long seed = 0) { byte[] r = new byte[16]; Hash(source, r, seed); return r; }
        public static int Hash(ReadOnlySpan<byte> source, Span<byte> destination, long seed = 0)
        {
            ulong hi = XxHash64.HashToUInt64(source, seed);
            ulong lo = XxHash64.HashToUInt64(source, ~seed);
            BinaryPrimitives.WriteUInt64BigEndian(destination, hi);
            BinaryPrimitives.WriteUInt64BigEndian(destination.Slice(8), lo);
            return 16;
        }
        public static bool TryHash(ReadOnlySpan<byte> source, Span<byte> destination, out int bytesWritten, long seed = 0)
        {
            if (destination.Length < 16) { bytesWritten = 0; return false; }
            bytesWritten = Hash(source, destination, seed);
            return true;
        }
    }
}
