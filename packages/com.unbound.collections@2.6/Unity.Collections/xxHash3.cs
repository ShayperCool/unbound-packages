using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Unity.Collections.LowLevel.Unsafe;
using Unity.Mathematics;

namespace Unity.Collections
{
    /// <summary>
    /// Clean-room, zero-allocation implementation of the public XXH3-64 and XXH3-128
    /// non-cryptographic hash specification.
    /// </summary>
    public static unsafe class xxHash3
    {
        private const uint Prime32_1 = 0x9E3779B1u;
        private const uint Prime32_2 = 0x85EBCA77u;
        private const uint Prime32_3 = 0xC2B2AE3Du;

        private const ulong Prime64_1 = 0x9E3779B185EBCA87uL;
        private const ulong Prime64_2 = 0xC2B2AE3D27D4EB4FuL;
        private const ulong Prime64_3 = 0x165667B19E3779F9uL;
        private const ulong Prime64_4 = 0x85EBCA77C2B2AE63uL;
        private const ulong Prime64_5 = 0x27D4EB2F165667C5uL;

        private const ulong PrimeMX1 = 0x165667919E3779F9uL;
        private const ulong PrimeMX2 = 0x9FB21C651E98DF25uL;

        private const int StripeLen = 64;
        private const int AccCount = 8;
        private const int SecretDefaultSize = 192;
        private const int SecretConsumeRate = 8;
        private const int SecretLastAccStart = 7;
        private const int SecretMergeAccsStart = 11;
        private const int MidSizeMax = 240;
        private const int MidSizeStartOffset = 3;
        private const int MidSizeLastOffset = 17;
        private const int InternalBufferSize = 256;
        private const int StripesPerBlock = (SecretDefaultSize - StripeLen) / SecretConsumeRate; // 16

        // Standard XXH3 default 192-byte secret (public XXH3 specification)
        private static readonly byte* s_DefaultSecret = AllocDefaultSecret();

        private static byte* AllocDefaultSecret()
        {
            byte[] src =
            {
                0xb8, 0xfe, 0x6c, 0x39, 0x23, 0xa4, 0x4b, 0xbe, 0x7c, 0x01, 0x81, 0x2c, 0xf7, 0x21, 0xad, 0x1c,
                0xde, 0xd4, 0x6d, 0xe9, 0x83, 0x90, 0x97, 0xdb, 0x72, 0x40, 0xa4, 0xa4, 0xb7, 0xb3, 0x67, 0x1f,
                0xcb, 0x79, 0xe6, 0x4e, 0xcc, 0xc0, 0xe5, 0x78, 0x82, 0x5a, 0xd0, 0x7d, 0xcc, 0xff, 0x72, 0x21,
                0xb8, 0x08, 0x46, 0x74, 0xf7, 0x43, 0x24, 0x8e, 0xe0, 0x35, 0x90, 0xe6, 0x81, 0x3a, 0x26, 0x4c,
                0x3c, 0x28, 0x52, 0xbb, 0x91, 0xc3, 0x00, 0xcb, 0x88, 0xd0, 0x65, 0x8b, 0x1b, 0x53, 0x2e, 0xa3,
                0x71, 0x64, 0x48, 0x97, 0xa2, 0x0d, 0xf9, 0x4e, 0x38, 0x19, 0xef, 0x46, 0xa9, 0xde, 0xac, 0xd8,
                0xa8, 0xfa, 0x76, 0x3f, 0xe3, 0x9c, 0x34, 0x3f, 0xf9, 0xdc, 0xbb, 0xc7, 0xc7, 0x0b, 0x4f, 0x1d,
                0x8a, 0x51, 0xe0, 0x4b, 0xcd, 0xb4, 0x59, 0x31, 0xc8, 0x9f, 0x7e, 0xc9, 0xd9, 0x78, 0x73, 0x64,
                0xea, 0xc5, 0xac, 0x83, 0x34, 0xd3, 0xeb, 0xc3, 0xc5, 0x81, 0xa0, 0xff, 0xfa, 0x13, 0x63, 0xeb,
                0x17, 0x0d, 0xdd, 0x51, 0xb7, 0xf0, 0xda, 0x49, 0xd3, 0x16, 0x55, 0x26, 0x29, 0xd4, 0x68, 0x9e,
                0x2b, 0x16, 0xbe, 0x58, 0x7d, 0x47, 0xa1, 0xfc, 0x8f, 0xf8, 0xb8, 0xd1, 0x7a, 0xd0, 0x31, 0xce,
                0x45, 0xcb, 0x3a, 0x8f, 0x95, 0x16, 0x04, 0x28, 0xaf, 0xd7, 0xfb, 0xca, 0xbb, 0x4b, 0x40, 0x7e,
            };
            byte* mem = (byte*)Marshal.AllocHGlobal(SecretDefaultSize);
            fixed (byte* p = src)
                Buffer.MemoryCopy(p, mem, SecretDefaultSize, SecretDefaultSize);
            return mem;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static uint2 ToUInt2(ulong v) => new uint2((uint)v, (uint)(v >> 32));

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static uint4 ToUInt4(ulong lo, ulong hi) => new uint4((uint)lo, (uint)(lo >> 32), (uint)hi, (uint)(hi >> 32));

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static uint ReadLE32(byte* p) => *(uint*)p;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static ulong ReadLE64(byte* p) => *(ulong*)p;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static uint Swap32(uint x) => BinaryPrimitivesSwap32(x);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static uint BinaryPrimitivesSwap32(uint x)
            => ((x & 0x000000FFu) << 24) | ((x & 0x0000FF00u) << 8) | ((x & 0x00FF0000u) >> 8) | ((x & 0xFF000000u) >> 24);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static ulong Swap64(ulong x)
            => ((ulong)BinaryPrimitivesSwap32((uint)x) << 32) | BinaryPrimitivesSwap32((uint)(x >> 32));

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static ulong RotL64(ulong x, int r) => (x << r) | (x >> (64 - r));

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static ulong XorShift64(ulong v, int shift) => v ^ (v >> shift);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static ulong Mul64x64(ulong a, ulong b, out ulong lo)
        {
            ulong aLo = (uint)a;
            ulong aHi = a >> 32;
            ulong bLo = (uint)b;
            ulong bHi = b >> 32;

            ulong p00 = aLo * bLo;
            ulong p01 = aLo * bHi;
            ulong p10 = aHi * bLo;
            ulong p11 = aHi * bHi;

            ulong mid = (p00 >> 32) + (uint)p01 + (uint)p10;
            lo = (uint)p00 | (mid << 32);
            return p11 + (p01 >> 32) + (p10 >> 32) + (mid >> 32);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static ulong Mul128Fold64(ulong lhs, ulong rhs)
        {
            ulong hi = Mul64x64(lhs, rhs, out ulong lo);
            return lo ^ hi;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static ulong Avalanche(ulong h)
        {
            h = XorShift64(h, 37);
            h *= PrimeMX1;
            h = XorShift64(h, 32);
            return h;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static ulong AvalancheXXH64(ulong h)
        {
            h ^= h >> 33;
            h *= Prime64_2;
            h ^= h >> 29;
            h *= Prime64_3;
            h ^= h >> 32;
            return h;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static ulong Rrmxmx(ulong h, ulong len)
        {
            h ^= RotL64(h, 49) ^ RotL64(h, 24);
            h *= PrimeMX2;
            h ^= (h >> 35) + len;
            h *= PrimeMX2;
            return XorShift64(h, 28);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static ulong Mix16B(byte* input, byte* secret, ulong seed)
        {
            ulong lo = ReadLE64(input) ^ (ReadLE64(secret) + seed);
            ulong hi = ReadLE64(input + 8) ^ (ReadLE64(secret + 8) - seed);
            return Mul128Fold64(lo, hi);
        }

        private static void DeriveSecret(byte* dst, byte* defaultSecret, ulong seed)
        {
            for (int i = 0; i < SecretDefaultSize; i += 16)
            {
                *(ulong*)(dst + i) = ReadLE64(defaultSecret + i) + seed;
                *(ulong*)(dst + i + 8) = ReadLE64(defaultSecret + i + 8) - seed;
            }
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static void Accumulate512(ulong* acc, byte* input, byte* secret)
        {
            for (int i = 0; i < AccCount; i++)
            {
                ulong dataVal = ReadLE64(input + i * 8);
                ulong dataKey = dataVal ^ ReadLE64(secret + i * 8);
                acc[i ^ 1] += dataVal;
                acc[i] += (ulong)(uint)dataKey * (uint)(dataKey >> 32);
            }
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static void ScrambleAcc(ulong* acc, byte* secret)
        {
            for (int i = 0; i < AccCount; i++)
            {
                ulong v = acc[i];
                v ^= v >> 47;
                v ^= ReadLE64(secret + i * 8);
                v *= Prime32_1;
                acc[i] = v;
            }
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static ulong Mix2Accs(ulong* acc, byte* secret)
        {
            return Mul128Fold64(acc[0] ^ ReadLE64(secret), acc[1] ^ ReadLE64(secret + 8));
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static ulong MergeAccs(ulong* acc, byte* secret, ulong start)
        {
            ulong r = start;
            r += Mix2Accs(acc + 0, secret + 0);
            r += Mix2Accs(acc + 2, secret + 16);
            r += Mix2Accs(acc + 4, secret + 32);
            r += Mix2Accs(acc + 6, secret + 48);
            return Avalanche(r);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static void InitAccs(ulong* acc)
        {
            acc[0] = Prime32_3;
            acc[1] = Prime64_1;
            acc[2] = Prime64_2;
            acc[3] = Prime64_3;
            acc[4] = Prime64_4;
            acc[5] = Prime32_2;
            acc[6] = Prime64_5;
            acc[7] = Prime32_1;
        }

        private static void HashLongInternalLoop(ulong* acc, byte* input, long len, byte* secret, int secretSize)
        {
            int stripesPerBlock = (secretSize - StripeLen) / SecretConsumeRate;
            long blockLen = (long)StripeLen * stripesPerBlock;
            long nbBlocks = (len - 1) / blockLen;

            for (long n = 0; n < nbBlocks; n++)
            {
                byte* block = input + n * blockLen;
                for (int s = 0; s < stripesPerBlock; s++)
                    Accumulate512(acc, block + s * StripeLen, secret + s * SecretConsumeRate);
                ScrambleAcc(acc, secret + secretSize - StripeLen);
            }

            long lastBlockOffset = nbBlocks * blockLen;
            int nbStripes = (int)((len - 1 - lastBlockOffset) / StripeLen);
            byte* lastBlock = input + lastBlockOffset;
            for (int s = 0; s < nbStripes; s++)
                Accumulate512(acc, lastBlock + s * StripeLen, secret + s * SecretConsumeRate);

            Accumulate512(acc, input + len - StripeLen, secret + secretSize - StripeLen - SecretLastAccStart);
        }

        private static ulong Hash64Len1To3(byte* input, long len, byte* secret, ulong seed)
        {
            byte c1 = input[0];
            byte c2 = input[len >> 1];
            byte c3 = input[len - 1];
            uint combined = ((uint)c1 << 16) | ((uint)c2 << 24) | ((uint)c3 << 0) | ((uint)len << 8);
            ulong bitflip = (ReadLE32(secret) ^ ReadLE32(secret + 4)) + seed;
            ulong keyed = combined ^ bitflip;
            return AvalancheXXH64(keyed);
        }

        private static ulong Hash64Len4To8(byte* input, long len, byte* secret, ulong seed)
        {
            seed ^= (ulong)Swap32((uint)seed) << 32;
            uint input1 = ReadLE32(input);
            uint input2 = ReadLE32(input + len - 4);
            ulong bitflip = (ReadLE64(secret + 8) ^ ReadLE64(secret + 16)) - seed;
            ulong input64 = input2 + ((ulong)input1 << 32);
            ulong keyed = input64 ^ bitflip;
            return Rrmxmx(keyed, (ulong)len);
        }

        private static ulong Hash64Len9To16(byte* input, long len, byte* secret, ulong seed)
        {
            ulong bitflip1 = (ReadLE64(secret + 24) ^ ReadLE64(secret + 32)) + seed;
            ulong bitflip2 = (ReadLE64(secret + 40) ^ ReadLE64(secret + 48)) - seed;
            ulong inputLo = ReadLE64(input) ^ bitflip1;
            ulong inputHi = ReadLE64(input + len - 8) ^ bitflip2;
            ulong acc = (ulong)len + Swap64(inputLo) + inputHi + Mul128Fold64(inputLo, inputHi);
            return Avalanche(acc);
        }

        private static ulong Hash64Len0To16(byte* input, long len, byte* secret, ulong seed)
        {
            if (len > 8) return Hash64Len9To16(input, len, secret, seed);
            if (len >= 4) return Hash64Len4To8(input, len, secret, seed);
            if (len > 0) return Hash64Len1To3(input, len, secret, seed);
            return AvalancheXXH64(seed ^ (ReadLE64(secret + 56) ^ ReadLE64(secret + 64)));
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static ulong Mix16BNoSeed(byte* input, byte* secret)
        {
            ulong lo = ReadLE64(input) ^ ReadLE64(secret);
            ulong hi = ReadLE64(input + 8) ^ ReadLE64(secret + 8);
            return Mul128Fold64(lo, hi);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static ulong Hash64Len17To128(byte* input, long len, byte* secret, ulong seed)
        {
            ulong acc = (ulong)len * Prime64_1;
            if (seed == 0uL)
            {
                if (len > 32)
                {
                    if (len > 64)
                    {
                        if (len > 96)
                        {
                            acc += Mix16BNoSeed(input + 48, secret + 96);
                            acc += Mix16BNoSeed(input + len - 64, secret + 112);
                        }
                        acc += Mix16BNoSeed(input + 32, secret + 64);
                        acc += Mix16BNoSeed(input + len - 48, secret + 80);
                    }
                    acc += Mix16BNoSeed(input + 16, secret + 32);
                    acc += Mix16BNoSeed(input + len - 32, secret + 48);
                }
                acc += Mix16BNoSeed(input + 0, secret + 0);
                acc += Mix16BNoSeed(input + len - 16, secret + 16);
                return Avalanche(acc);
            }
            if (len > 32)
            {
                if (len > 64)
                {
                    if (len > 96)
                    {
                        acc += Mix16B(input + 48, secret + 96, seed);
                        acc += Mix16B(input + len - 64, secret + 112, seed);
                    }
                    acc += Mix16B(input + 32, secret + 64, seed);
                    acc += Mix16B(input + len - 48, secret + 80, seed);
                }
                acc += Mix16B(input + 16, secret + 32, seed);
                acc += Mix16B(input + len - 32, secret + 48, seed);
            }
            acc += Mix16B(input + 0, secret + 0, seed);
            acc += Mix16B(input + len - 16, secret + 16, seed);
            return Avalanche(acc);
        }

        private static ulong Hash64Len129To240(byte* input, long len, byte* secret, ulong seed)
        {
            ulong acc = (ulong)len * Prime64_1;
            int nbRounds = (int)len / 16;
            for (int i = 0; i < 8; i++)
                acc += Mix16B(input + 16 * i, secret + 16 * i, seed);
            acc = Avalanche(acc);
            for (int i = 8; i < nbRounds; i++)
                acc += Mix16B(input + 16 * i, secret + 16 * (i - 8) + MidSizeStartOffset, seed);
            acc += Mix16B(input + len - 16, secret + 136 - MidSizeLastOffset, seed);
            return Avalanche(acc);
        }

        private static ulong Hash64Core(byte* input, long len, ulong seed)
        {
            byte* secret = s_DefaultSecret;
            if (len <= 16) return Hash64Len0To16(input, len, secret, seed);
            if (len <= 128) return Hash64Len17To128(input, len, secret, seed);
            if (len <= MidSizeMax) return Hash64Len129To240(input, len, secret, seed);

            ulong* acc = stackalloc ulong[AccCount];
            InitAccs(acc);
            if (seed == 0)
            {
                HashLongInternalLoop(acc, input, len, secret, SecretDefaultSize);
                return MergeAccs(acc, secret + SecretMergeAccsStart, (ulong)len * Prime64_1);
            }
            else
            {
                byte* customSecret = stackalloc byte[SecretDefaultSize];
                DeriveSecret(customSecret, secret, seed);
                HashLongInternalLoop(acc, input, len, customSecret, SecretDefaultSize);
                return MergeAccs(acc, customSecret + SecretMergeAccsStart, (ulong)len * Prime64_1);
            }
        }

        private static void Hash128Len1To3(byte* input, long len, byte* secret, ulong seed, out ulong lo, out ulong hi)
        {
            byte c1 = input[0];
            byte c2 = input[len >> 1];
            byte c3 = input[len - 1];
            uint combinedL = ((uint)c1 << 16) | ((uint)c2 << 24) | ((uint)c3 << 0) | ((uint)len << 8);
            uint combinedH = BitMath.RotateLeft(Swap32(combinedL), 13);
            ulong bitflipL = (ReadLE32(secret) ^ ReadLE32(secret + 4)) + seed;
            ulong bitflipH = (ReadLE32(secret + 8) ^ ReadLE32(secret + 12)) - seed;
            lo = AvalancheXXH64(combinedL ^ bitflipL);
            hi = AvalancheXXH64(combinedH ^ bitflipH);
        }

        private static void Hash128Len4To8(byte* input, long len, byte* secret, ulong seed, out ulong lo, out ulong hi)
        {
            seed ^= (ulong)Swap32((uint)seed) << 32;
            uint inputLo = ReadLE32(input);
            uint inputHi = ReadLE32(input + len - 4);
            ulong input64 = inputLo + ((ulong)inputHi << 32);
            ulong bitflip = (ReadLE64(secret + 16) ^ ReadLE64(secret + 24)) + seed;
            ulong keyed = input64 ^ bitflip;
            ulong mHi = Mul64x64(keyed, Prime64_1 + ((ulong)len << 2), out ulong mLo);
            mHi += mLo << 1;
            mLo ^= mHi >> 3;
            mLo = XorShift64(mLo, 35);
            mLo *= PrimeMX2;
            mLo = XorShift64(mLo, 28);
            mHi = Avalanche(mHi);
            lo = mLo;
            hi = mHi;
        }

        private static void Hash128Len9To16(byte* input, long len, byte* secret, ulong seed, out ulong lo, out ulong hi)
        {
            ulong bitflipL = (ReadLE64(secret + 32) ^ ReadLE64(secret + 40)) - seed;
            ulong bitflipH = (ReadLE64(secret + 48) ^ ReadLE64(secret + 56)) + seed;
            ulong inputLo = ReadLE64(input);
            ulong inputHi = ReadLE64(input + len - 8);
            ulong mHi = Mul64x64(inputLo ^ inputHi ^ bitflipL, Prime64_1, out ulong mLo);
            mLo += (ulong)(len - 1) << 54;
            inputHi ^= bitflipH;
            mHi += inputHi + (ulong)(uint)inputHi * (Prime32_2 - 1u);
            mLo ^= Swap64(mHi);
            ulong hHi = Mul64x64(mLo, Prime64_2, out ulong hLo);
            hHi += mHi * Prime64_2;
            lo = Avalanche(hLo);
            hi = Avalanche(hHi);
        }

        private static void Hash128Len0To16(byte* input, long len, byte* secret, ulong seed, out ulong lo, out ulong hi)
        {
            if (len > 8) { Hash128Len9To16(input, len, secret, seed, out lo, out hi); return; }
            if (len >= 4) { Hash128Len4To8(input, len, secret, seed, out lo, out hi); return; }
            if (len > 0) { Hash128Len1To3(input, len, secret, seed, out lo, out hi); return; }
            ulong bitflipL = ReadLE64(secret + 64) ^ ReadLE64(secret + 72);
            ulong bitflipH = ReadLE64(secret + 80) ^ ReadLE64(secret + 88);
            lo = AvalancheXXH64(seed ^ bitflipL);
            hi = AvalancheXXH64(seed ^ bitflipH);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static void Mix32B(ref ulong accLo, ref ulong accHi, byte* input1, byte* input2, byte* secret, ulong seed)
        {
            accLo += Mix16B(input1, secret + 0, seed);
            accLo ^= ReadLE64(input2) + ReadLE64(input2 + 8);
            accHi += Mix16B(input2, secret + 16, seed);
            accHi ^= ReadLE64(input1) + ReadLE64(input1 + 8);
        }

        private static void Hash128Len17To128(byte* input, long len, byte* secret, ulong seed, out ulong lo, out ulong hi)
        {
            ulong accLo = (ulong)len * Prime64_1;
            ulong accHi = 0;
            if (len > 32)
            {
                if (len > 64)
                {
                    if (len > 96)
                        Mix32B(ref accLo, ref accHi, input + 48, input + len - 64, secret + 96, seed);
                    Mix32B(ref accLo, ref accHi, input + 32, input + len - 48, secret + 64, seed);
                }
                Mix32B(ref accLo, ref accHi, input + 16, input + len - 32, secret + 32, seed);
            }
            Mix32B(ref accLo, ref accHi, input + 0, input + len - 16, secret + 0, seed);
            lo = Avalanche(accLo + accHi);
            hi = 0uL - Avalanche(accLo * Prime64_1 + accHi * Prime64_4 + ((ulong)len - seed) * Prime64_2);
        }

        private static void Hash128Len129To240(byte* input, long len, byte* secret, ulong seed, out ulong lo, out ulong hi)
        {
            ulong accLo = (ulong)len * Prime64_1;
            ulong accHi = 0;
            int nbRounds = (int)len / 32;
            for (int i = 0; i < 4; i++)
                Mix32B(ref accLo, ref accHi, input + 32 * i, input + 32 * i + 16, secret + 32 * i, seed);
            accLo = Avalanche(accLo);
            accHi = Avalanche(accHi);
            for (int i = 4; i < nbRounds; i++)
                Mix32B(ref accLo, ref accHi, input + 32 * i, input + 32 * i + 16, secret + MidSizeStartOffset + 32 * (i - 4), seed);
            Mix32B(ref accLo, ref accHi, input + len - 16, input + len - 32, secret + 136 - MidSizeLastOffset - 16, 0uL - seed);
            lo = Avalanche(accLo + accHi);
            hi = 0uL - Avalanche(accLo * Prime64_1 + accHi * Prime64_4 + ((ulong)len - seed) * Prime64_2);
        }

        private static void Hash128Core(byte* input, long len, ulong seed, out ulong lo, out ulong hi)
        {
            byte* secret = s_DefaultSecret;
            if (len <= 16) { Hash128Len0To16(input, len, secret, seed, out lo, out hi); return; }
            if (len <= 128) { Hash128Len17To128(input, len, secret, seed, out lo, out hi); return; }
            if (len <= MidSizeMax) { Hash128Len129To240(input, len, secret, seed, out lo, out hi); return; }

            ulong* acc = stackalloc ulong[AccCount];
            InitAccs(acc);
            if (seed == 0)
            {
                HashLongInternalLoop(acc, input, len, secret, SecretDefaultSize);
                lo = MergeAccs(acc, secret + SecretMergeAccsStart, (ulong)len * Prime64_1);
                hi = MergeAccs(acc, secret + SecretDefaultSize - 64 - SecretMergeAccsStart, ~((ulong)len * Prime64_2));
            }
            else
            {
                byte* customSecret = stackalloc byte[SecretDefaultSize];
                DeriveSecret(customSecret, secret, seed);
                HashLongInternalLoop(acc, input, len, customSecret, SecretDefaultSize);
                lo = MergeAccs(acc, customSecret + SecretMergeAccsStart, (ulong)len * Prime64_1);
                hi = MergeAccs(acc, customSecret + SecretDefaultSize - 64 - SecretMergeAccsStart, ~((ulong)len * Prime64_2));
            }
        }

        // Public API

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint2 Hash64(void* input, long length)
            => ToUInt2(Hash64Core((byte*)input, length, 0uL));

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint2 Hash64(void* input, long length, ulong seed)
            => ToUInt2(Hash64Core((byte*)input, length, seed));

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint2 Hash64<T>(in T input) where T : unmanaged
        {
            fixed (T* p = &input)
                return ToUInt2(Hash64Core((byte*)p, sizeof(T), 0uL));
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint4 Hash128(void* input, long length)
        {
            Hash128Core((byte*)input, length, 0uL, out ulong lo, out ulong hi);
            return ToUInt4(lo, hi);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint4 Hash128(void* input, long length, ulong seed)
        {
            Hash128Core((byte*)input, length, seed, out ulong lo, out ulong hi);
            return ToUInt4(lo, hi);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint4 Hash128(void* input, void* destination, long length)
        {
            if (length > 0 && destination != null)
                UnsafeUtility.MemCpy(destination, input, length);
            return Hash128(input, length);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint4 Hash128(void* input, void* destination, long length, ulong seed)
        {
            if (length > 0 && destination != null)
                UnsafeUtility.MemCpy(destination, input, length);
            return Hash128(input, length, seed);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint4 Hash128<T>(in T input) where T : unmanaged
        {
            fixed (T* p = &input)
                return Hash128(p, sizeof(T));
        }

        public unsafe struct StreamingState
        {
            private fixed ulong _acc[AccCount];
            private fixed byte _buffer[InternalBufferSize];
            private fixed byte _secret[SecretDefaultSize];
            private ulong _seed;
            private long _totalLen;
            private int _bufferedSize;
            private int _nbStripesSoFar;
            private byte _isHash64;
            private byte _useCustomSecret;

            public StreamingState(bool isHash64, ulong seed = 0uL)
            {
                this = default;
                Reset(isHash64, seed);
            }

            public void Reset(bool isHash64, ulong seed = 0uL)
            {
                _seed = seed;
                _totalLen = 0;
                _bufferedSize = 0;
                _nbStripesSoFar = 0;
                _isHash64 = isHash64 ? (byte)1 : (byte)0;
                _useCustomSecret = seed != 0uL ? (byte)1 : (byte)0;
                fixed (ulong* a = _acc)
                    InitAccs(a);
                if (seed != 0uL)
                {
                    fixed (byte* sec = _secret)
                        DeriveSecret(sec, s_DefaultSecret, seed);
                }
            }

            private void ConsumeStripes(ulong* acc, byte* input, int nbStripes, byte* secret)
            {
                int done = 0;
                while (done < nbStripes)
                {
                    int remainingInBlock = StripesPerBlock - _nbStripesSoFar;
                    int toProcess = nbStripes - done;
                    if (toProcess >= remainingInBlock)
                    {
                        for (int i = 0; i < remainingInBlock; i++)
                            Accumulate512(acc, input + (done + i) * StripeLen, secret + (_nbStripesSoFar + i) * SecretConsumeRate);
                        ScrambleAcc(acc, secret + SecretDefaultSize - StripeLen);
                        _nbStripesSoFar = 0;
                        done += remainingInBlock;
                    }
                    else
                    {
                        for (int i = 0; i < toProcess; i++)
                            Accumulate512(acc, input + (done + i) * StripeLen, secret + (_nbStripesSoFar + i) * SecretConsumeRate);
                        _nbStripesSoFar += toProcess;
                        done += toProcess;
                    }
                }
            }

            public void Update(void* input, int length)
            {
                if (length <= 0 || input == null) return;
                byte* src = (byte*)input;
                byte* end = src + length;
                _totalLen += length;

                fixed (ulong* acc = _acc)
                fixed (byte* buf = _buffer)
                fixed (byte* customSec = _secret)
                {
                    byte* secret = _useCustomSecret != 0 ? customSec : s_DefaultSecret;

                    if (length <= InternalBufferSize - _bufferedSize)
                    {
                        UnsafeUtility.MemCpy(buf + _bufferedSize, src, length);
                        _bufferedSize += length;
                        return;
                    }

                    if (_bufferedSize > 0)
                    {
                        int fill = InternalBufferSize - _bufferedSize;
                        UnsafeUtility.MemCpy(buf + _bufferedSize, src, fill);
                        src += fill;
                        ConsumeStripes(acc, buf, InternalBufferSize / StripeLen, secret);
                        _bufferedSize = 0;
                    }

                    if (end - src > InternalBufferSize)
                    {
                        byte* limit = end - InternalBufferSize;
                        do
                        {
                            ConsumeStripes(acc, src, 1, secret);
                            src += StripeLen;
                        } while (src < limit);
                        // Preserve last 64 bytes before the tail in end of buffer for final stripe overlap
                        UnsafeUtility.MemCpy(buf + InternalBufferSize - StripeLen, src - StripeLen, StripeLen);
                    }

                    int rem = (int)(end - src);
                    if (rem > 0)
                    {
                        UnsafeUtility.MemCpy(buf, src, rem);
                        _bufferedSize = rem;
                    }
                }
            }

            public void Update<T>(in T input) where T : unmanaged
            {
                fixed (T* p = &input)
                    Update(p, sizeof(T));
            }

            private void DigestLongAcc(ulong* accOut, byte* secret)
            {
                fixed (ulong* accSrc = _acc)
                fixed (byte* buf = _buffer)
                {
                    for (int i = 0; i < AccCount; i++) accOut[i] = accSrc[i];

                    int nbStripesSoFar = _nbStripesSoFar;
                    if (_bufferedSize >= StripeLen)
                    {
                        int nbStripes = (_bufferedSize - 1) / StripeLen;
                        int done = 0;
                        while (done < nbStripes)
                        {
                            int remInBlock = StripesPerBlock - nbStripesSoFar;
                            int toProc = nbStripes - done;
                            if (toProc >= remInBlock)
                            {
                                for (int i = 0; i < remInBlock; i++)
                                    Accumulate512(accOut, buf + (done + i) * StripeLen, secret + (nbStripesSoFar + i) * SecretConsumeRate);
                                ScrambleAcc(accOut, secret + SecretDefaultSize - StripeLen);
                                nbStripesSoFar = 0;
                                done += remInBlock;
                            }
                            else
                            {
                                for (int i = 0; i < toProc; i++)
                                    Accumulate512(accOut, buf + (done + i) * StripeLen, secret + (nbStripesSoFar + i) * SecretConsumeRate);
                                nbStripesSoFar += toProc;
                                done += toProc;
                            }
                        }
                        Accumulate512(accOut, buf + _bufferedSize - StripeLen, secret + SecretDefaultSize - StripeLen - SecretLastAccStart);
                    }
                    else
                    {
                        byte* lastStripe = stackalloc byte[StripeLen];
                        int catchup = StripeLen - _bufferedSize;
                        UnsafeUtility.MemCpy(lastStripe, buf + InternalBufferSize - catchup, catchup);
                        UnsafeUtility.MemCpy(lastStripe + catchup, buf, _bufferedSize);
                        Accumulate512(accOut, lastStripe, secret + SecretDefaultSize - StripeLen - SecretLastAccStart);
                    }
                }
            }

            public uint2 DigestHash64()
            {
                fixed (byte* buf = _buffer)
                fixed (byte* customSec = _secret)
                {
                    if (_totalLen <= MidSizeMax)
                        return ToUInt2(Hash64Core(buf, _totalLen, _seed));

                    byte* secret = _useCustomSecret != 0 ? customSec : s_DefaultSecret;
                    ulong* acc = stackalloc ulong[AccCount];
                    DigestLongAcc(acc, secret);
                    return ToUInt2(MergeAccs(acc, secret + SecretMergeAccsStart, (ulong)_totalLen * Prime64_1));
                }
            }

            public uint4 DigestHash128()
            {
                fixed (byte* buf = _buffer)
                fixed (byte* customSec = _secret)
                {
                    if (_totalLen <= MidSizeMax)
                    {
                        Hash128Core(buf, _totalLen, _seed, out ulong loShort, out ulong hiShort);
                        return ToUInt4(loShort, hiShort);
                    }

                    byte* secret = _useCustomSecret != 0 ? customSec : s_DefaultSecret;
                    ulong* acc = stackalloc ulong[AccCount];
                    DigestLongAcc(acc, secret);
                    ulong lo = MergeAccs(acc, secret + SecretMergeAccsStart, (ulong)_totalLen * Prime64_1);
                    ulong hi = MergeAccs(acc, secret + SecretDefaultSize - 64 - SecretMergeAccsStart, ~((ulong)_totalLen * Prime64_2));
                    return ToUInt4(lo, hi);
                }
            }
        }
    }
}
