using System;
using NUnit.Framework;
using Unity.Collections;
using Unity.Mathematics;

namespace Unity.Collections.Tests
{
    public class NativeArrayReinterpretRegressionTests
    {
        [Test]
        public void NativeArrayExtensions_Reinterpret_DifferentElementSizes_RoundTripsData()
        {
            var floats = new NativeArray<float>(8, Allocator.Temp);
            try
            {
                for (int i = 0; i < floats.Length; i++)
                    floats[i] = (i + 1) * 0.5f;

                // Widening reinterpret: float (4 bytes) -> float4 (16 bytes), matching Obi.BurstPinConstraintsBatch.Evaluate
                NativeArray<float4> vecs = floats.Reinterpret<float, float4>();
                Assert.AreEqual(2, vecs.Length);
                Assert.AreEqual(new float4(0.5f, 1.0f, 1.5f, 2.0f), vecs[0]);
                Assert.AreEqual(new float4(2.5f, 3.0f, 3.5f, 4.0f), vecs[1]);

                // Aliasing check: writes through reinterpreted view reflect in original NativeArray
                vecs[1] = new float4(10f, 20f, 30f, 40f);
                Assert.AreEqual(10f, floats[4]);
                Assert.AreEqual(40f, floats[7]);

                // Narrowing reinterpret: float4 (16 bytes) -> float (4 bytes)
                NativeArray<float> back = vecs.Reinterpret<float4, float>();
                Assert.AreEqual(8, back.Length);
                Assert.AreEqual(0.5f, back[0]);
                Assert.AreEqual(40f, back[7]);

                // Same-size control: float (4 bytes) -> int (4 bytes)
                NativeArray<int> asInts = floats.Reinterpret<float, int>();
                Assert.AreEqual(8, asInts.Length);
            }
            finally
            {
                floats.Dispose();
            }
        }

        [Test]
        public void NativeArrayExtensions_Reinterpret_ByteToIntAndUnalignedThrows()
        {
            var bytes = new NativeArray<byte>(8, Allocator.Temp);
            try
            {
                bytes[0] = 0x78;
                bytes[1] = 0x56;
                bytes[2] = 0x34;
                bytes[3] = 0x12;

                NativeArray<int> ints = bytes.Reinterpret<byte, int>();
                Assert.AreEqual(2, ints.Length);
                Assert.AreEqual(0x12345678, ints[0]);
            }
            finally
            {
                bytes.Dispose();
            }

            // Misaligned total byte length must still throw InvalidOperationException
            var misaligned = new NativeArray<float>(3, Allocator.Temp);
            try
            {
                Assert.Throws<InvalidOperationException>(() => misaligned.Reinterpret<float, float4>());
            }
            finally
            {
                misaligned.Dispose();
            }
        }
    }
}
