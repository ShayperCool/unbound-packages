using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor.ShaderGraph.Internal;
using UnityEditor.VFX.Block;
using UnityEngine;
using UnityEngine.VFX;
using VFXTaskType = UnityEditor.VFX.VFXTaskType;

namespace UnityEditor.VFX
{
    internal static class VFXShaderCodeGen
    {
        // Fixed 36-word (144-byte) per-particle record in attributeBuffer
        //   0..11   (words 0..2):   position (float3)
        //  12..15   (word  3):      lifetime (float)
        //  16..27   (words 4..6):   velocity (float3)
        //  28..31   (word  7):      age (float)
        //  32..43   (words 8..10):  color (float3)
        //  44..47   (word  11):     alpha (float)
        //  48..51   (word  12):     size (float)
        //  52..63   (words 13..15): scale (float3)
        //  64..75   (words 16..18): angle (float3)
        //  76..79   (word  19):     alive (uint)
        //  80..91   (words 20..22): pivot (float3)
        //  92..95   (word  23):     seed (uint)
        //  96..99   (word  24):     texIndex (float)
        // 100..103  (word  25):     particleId (uint)
        // 104..115  (words 26..28): axisX (float3)
        // 116..127  (words 29..31): axisY (float3)
        // 128..139  (words 32..34): angularVelocity (float3)
        // 140..143  (word  35):     reserved (uint)
        public const int ParticleWords = 36;
        public const int ParticleBytes = ParticleWords * 4;

        private const string CommonParticleStructHlsl = @"
struct VFXParticleAttrs
{
    float3 position;
    float lifetime;
    float3 velocity;
    float age;
    float3 color;
    float alpha;
    float size;
    float3 scale;
    float3 angle;
    uint alive;
    float3 pivot;
    uint seed;
    float texIndex;
    uint particleId;
    float3 axisX;
    float3 axisY;
    float3 angularVelocity;
};

VFXParticleAttrs DefaultParticleAttrs(uint pid, uint sysSeed)
{
    VFXParticleAttrs a;
    a.position = float3(0.0f, 0.0f, 0.0f);
    a.lifetime = 1.0f;
    a.velocity = float3(0.0f, 0.0f, 0.0f);
    a.age = 0.0f;
    a.color = float3(1.0f, 1.0f, 1.0f);
    a.alpha = 1.0f;
    a.size = 0.1f;
    a.scale = float3(1.0f, 1.0f, 1.0f);
    a.angle = float3(0.0f, 0.0f, 0.0f);
    a.alive = 1u;
    a.pivot = float3(0.0f, 0.0f, 0.0f);
    a.particleId = pid;
    uint s = pid ^ sysSeed;
    s = (s ^ 61u) ^ (s >> 16u);
    s *= 9u;
    s = s ^ (s >> 4u);
    s *= 0x27d4eb2du;
    s = s ^ (s >> 15u);
    a.seed = s;
    a.texIndex = 0.0f;
    a.axisX = float3(1.0f, 0.0f, 0.0f);
    a.axisY = float3(0.0f, 1.0f, 0.0f);
    a.angularVelocity = float3(0.0f, 0.0f, 0.0f);
    return a;
}

VFXParticleAttrs LoadParticleAttrs(ByteAddressBuffer buf, uint idx)
{
    uint b = idx * 144u;
    VFXParticleAttrs a;
    uint4 w0 = buf.Load4(b + 0u);
    uint4 w1 = buf.Load4(b + 16u);
    uint4 w2 = buf.Load4(b + 32u);
    uint4 w3 = buf.Load4(b + 48u);
    uint4 w4 = buf.Load4(b + 64u);
    uint4 w5 = buf.Load4(b + 80u);
    uint4 w6 = buf.Load4(b + 96u);
    uint4 w7 = buf.Load4(b + 112u);
    uint4 w8 = buf.Load4(b + 128u);
    a.position = asfloat(w0.xyz);
    a.lifetime = asfloat(w0.w);
    a.velocity = asfloat(w1.xyz);
    a.age = asfloat(w1.w);
    a.color = asfloat(w2.xyz);
    a.alpha = asfloat(w2.w);
    a.size = asfloat(w3.x);
    a.scale = asfloat(w3.yzw);
    a.angle = asfloat(w4.xyz);
    a.alive = w4.w;
    a.pivot = asfloat(w5.xyz);
    a.seed = w5.w;
    a.texIndex = asfloat(w6.x);
    a.particleId = w6.y;
    a.axisX = asfloat(uint3(w6.z, w6.w, w7.x));
    a.axisY = asfloat(w7.yzw);
    a.angularVelocity = asfloat(w8.xyz);
    return a;
}

VFXParticleAttrs LoadParticleAttrsRW(RWByteAddressBuffer buf, uint idx)
{
    uint b = idx * 144u;
    VFXParticleAttrs a;
    uint4 w0 = buf.Load4(b + 0u);
    uint4 w1 = buf.Load4(b + 16u);
    uint4 w2 = buf.Load4(b + 32u);
    uint4 w3 = buf.Load4(b + 48u);
    uint4 w4 = buf.Load4(b + 64u);
    uint4 w5 = buf.Load4(b + 80u);
    uint4 w6 = buf.Load4(b + 96u);
    uint4 w7 = buf.Load4(b + 112u);
    uint4 w8 = buf.Load4(b + 128u);
    a.position = asfloat(w0.xyz);
    a.lifetime = asfloat(w0.w);
    a.velocity = asfloat(w1.xyz);
    a.age = asfloat(w1.w);
    a.color = asfloat(w2.xyz);
    a.alpha = asfloat(w2.w);
    a.size = asfloat(w3.x);
    a.scale = asfloat(w3.yzw);
    a.angle = asfloat(w4.xyz);
    a.alive = w4.w;
    a.pivot = asfloat(w5.xyz);
    a.seed = w5.w;
    a.texIndex = asfloat(w6.x);
    a.particleId = w6.y;
    a.axisX = asfloat(uint3(w6.z, w6.w, w7.x));
    a.axisY = asfloat(w7.yzw);
    a.angularVelocity = asfloat(w8.xyz);
    return a;
}

void StoreParticleAttrs(RWByteAddressBuffer buf, uint idx, VFXParticleAttrs a)
{
    uint b = idx * 144u;
    buf.Store4(b + 0u, uint4(asuint(a.position), asuint(a.lifetime)));
    buf.Store4(b + 16u, uint4(asuint(a.velocity), asuint(a.age)));
    buf.Store4(b + 32u, uint4(asuint(a.color), asuint(a.alpha)));
    buf.Store4(b + 48u, uint4(asuint(a.size), asuint(a.scale)));
    buf.Store4(b + 64u, uint4(asuint(a.angle), a.alive));
    buf.Store4(b + 80u, uint4(asuint(a.pivot), a.seed));
    buf.Store4(b + 96u, uint4(asuint(a.texIndex), a.particleId, asuint(a.axisX.x), asuint(a.axisX.y)));
    buf.Store4(b + 112u, uint4(asuint(a.axisX.z), asuint(a.axisY)));
    buf.Store4(b + 128u, uint4(asuint(a.angularVelocity), 0u));
}

float VFXNextRand(inout uint seed)
{
    seed = seed * 1664525u + 1013904223u;
    return asfloat((seed >> 9u) | 0x3f800000u) - 1.0f;
}

float3 VFXRotateEulerDeg(float3 p, float3 anglesDeg)
{
    float3 rad = anglesDeg * 0.01745329252f;
    float sx, cx, sy, cy, sz, cz;
    sincos(rad.x, sx, cx);
    sincos(rad.y, sy, cy);
    sincos(rad.z, sz, cz);
    float3x3 m = float3x3(
        cy * cz + sy * sx * sz,  -cy * sz + sy * sx * cz,  sy * cx,
        cx * sz,                  cx * cz,                 -sx,
        -sy * cz + cy * sx * sz,  sy * sz + cy * sx * cz,  cy * cx
    );
    return mul(m, p);
}

float3 VFXTransformPosFromGraph(ByteAddressBuffer gbuf, uint byteOff, float3 p)
{
    float4 c0 = asfloat(gbuf.Load4(byteOff + 0u));
    float4 c1 = asfloat(gbuf.Load4(byteOff + 16u));
    float4 c2 = asfloat(gbuf.Load4(byteOff + 32u));
    float4 c3 = asfloat(gbuf.Load4(byteOff + 48u));
    return c0.xyz * p.x + c1.xyz * p.y + c2.xyz * p.z + c3.xyz;
}

float3 VFXTransformVecFromGraph(ByteAddressBuffer gbuf, uint byteOff, float3 v)
{
    float4 c0 = asfloat(gbuf.Load4(byteOff + 0u));
    float4 c1 = asfloat(gbuf.Load4(byteOff + 16u));
    float4 c2 = asfloat(gbuf.Load4(byteOff + 32u));
    return c0.xyz * v.x + c1.xyz * v.y + c2.xyz * v.z;
}
";

        public sealed class SystemCompileInfo
        {
            public uint Capacity;
            public bool HasKill;
            public bool HasStrips;
            public uint StripCapacity;
            public uint ParticlePerStripCount;
            public bool WorldSpace;
            public bool EulerIntegration;
            public bool ComputesBounds;
            public int DeltaTimeGraphWordOffset;
            public int TotalTimeGraphWordOffset;
            public int LocalToWorldGraphWordOffset = -1;
            public int WorldToLocalGraphWordOffset = -1;
            public VFXBasicInitialize Initialize;
            public VFXBasicUpdate Update;
            public List<VFXAbstractRenderedOutput> Outputs = new List<VFXAbstractRenderedOutput>();
            public Dictionary<VFXSlot, int> BakedCurveWordOffsets = new Dictionary<VFXSlot, int>();
            public Dictionary<VFXSlot, int> BakedGradientWordOffsets = new Dictionary<VFXSlot, int>();
            public Dictionary<VFXSlot, (int wordOffset, VFXValueType valueType)> SlotGraphBindings = new Dictionary<VFXSlot, (int, VFXValueType)>();
            public int SourceAttrStride = 1;
            public Dictionary<string, (int wordOffset, VFXValueType valueType)> SourceAttrOffsets = new Dictionary<string, (int, VFXValueType)>(StringComparer.Ordinal);
        }

        public static string GenerateInitializeCompute(SystemCompileInfo sys)
        {
            var sb = new StringBuilder(4096);
            sb.AppendLine("#pragma kernel CSMain");
            sb.AppendLine("#define NB_THREADS_PER_GROUP 64");
            sb.AppendLine(CommonParticleStructHlsl);
            sb.AppendLine("RWByteAddressBuffer attributeBuffer;");
            sb.AppendLine("ByteAddressBuffer graphValuesBuffer;");
            sb.AppendLine("StructuredBuffer<uint> instancingPrefixSum;");
            sb.AppendLine("StructuredBuffer<uint> spawnBuffer;");
            sb.AppendLine("StructuredBuffer<uint> sourceAttributeBuffer;");
            if (sys.HasKill && !sys.HasStrips)
                sb.AppendLine("RWStructuredBuffer<uint> deadList;");
            if (sys.HasStrips)
                sb.AppendLine("RWStructuredBuffer<uint> stripDataBuffer;");
            sb.AppendLine("Texture2D bakedTexture;");
            sb.AppendLine("SamplerState samplerbakedTexture;");
            sb.AppendLine("uint dispatchWidth;");
            sb.AppendLine("uint4 instancingConstants;");
            sb.AppendLine("uint4 instancingBufferOffsets;");
            sb.AppendLine("float4 cameraXRSettings;");
            sb.AppendLine();
            sb.AppendLine("[numthreads(64, 1, 1)]");
            sb.AppendLine("void CSMain(uint3 groupId : SV_GroupID, uint3 groupThreadId : SV_GroupThreadID)");
            sb.AppendLine("{");
            sb.AppendLine("    uint tid = (groupId.x + groupId.y * max(dispatchWidth, 1u)) * 64u + groupThreadId.x;");
            sb.AppendLine("    uint spawnCount = instancingPrefixSum[0];");
            sb.AppendLine("    if (tid >= spawnCount) return;");
            sb.AppendLine("    uint systemSeed = graphValuesBuffer.Load(4u);");
            sb.AppendLine("    uint baseSpawnIndex = graphValuesBuffer.Load(8u);");
            sb.AppendLine("    uint particleId = baseSpawnIndex + tid;");
            sb.AppendLine("    uint spawnEventIdx = 0u;");
            sb.AppendLine("    uint spawnEventCount = spawnBuffer[0u];");
            sb.AppendLine("    for (uint ei = 0u; ei < spawnEventCount; ei++)");
            sb.AppendLine("    {");
            sb.AppendLine("        if (tid < spawnBuffer[1u + ei])");
            sb.AppendLine("        {");
            sb.AppendLine("            spawnEventIdx = ei;");
            sb.AppendLine("            break;");
            sb.AppendLine("        }");
            sb.AppendLine("    }");
            sb.AppendLine($"    uint srcBase = spawnEventIdx * {(uint)Math.Max(1, sys.SourceAttrStride)}u;");

            if (sys.HasStrips)
            {
                uint stripIdx = 0u;
                var initSlots = VFXSlotHelpers.GetInputSlots(sys.Initialize);
                var stripSlot = VFXSlotHelpers.FindSlotByName(initSlots, "stripIndex");
                if (stripSlot != null)
                    stripIdx = VFXSlotHelpers.ReadUInt(stripSlot, 0u);
                string stripExpr;
                if (TryGetSlotBinding(stripSlot, sys, out var sbnd))
                {
                    stripExpr = $"graphValuesBuffer.Load({(uint)(sbnd.wordOffset * 4)}u)";
                }
                else if (stripIdx != 0u)
                {
                    stripExpr = $"{stripIdx}u";
                }
                else if (sys.SourceAttrOffsets != null && sys.SourceAttrOffsets.TryGetValue("stripIndex", out var sInfo))
                {
                    stripExpr = $"sourceAttributeBuffer[srcBase + {(uint)sInfo.wordOffset}u]";
                }
                else
                {
                    stripExpr = "0u";
                }
                sb.AppendLine($"    uint stripIndex = ({stripExpr}) % {Math.Max(1u, sys.StripCapacity)}u;");
                sb.AppendLine($"    uint pps = {Math.Max(1u, sys.ParticlePerStripCount)}u;");
                sb.AppendLine("    uint sBase = 1u + stripIndex * 5u;");
                sb.AppendLine("    uint prevAlive;");
                sb.AppendLine("    InterlockedAdd(stripDataBuffer[sBase + 1u], 1u, prevAlive);");
                sb.AppendLine("    if (prevAlive >= pps)");
                sb.AppendLine("    {");
                sb.AppendLine("        InterlockedAdd(stripDataBuffer[sBase + 1u], 0xFFFFFFFFu);");
                sb.AppendLine("        return;");
                sb.AppendLine("    }");
                sb.AppendLine("    InterlockedAdd(stripDataBuffer[0u], 1u);");
                sb.AppendLine("    uint firstIdx = stripDataBuffer[sBase + 0u];");
                sb.AppendLine("    uint index = stripIndex * pps + ((firstIdx + prevAlive) % pps);");
            }
            else if (sys.HasKill)
            {
                sb.AppendLine("    uint deadAvail = deadList[1u];");
                sb.AppendLine("    if (tid >= deadAvail) return;");
                sb.AppendLine("    uint deadIdx;");
                sb.AppendLine("    InterlockedAdd(deadList[0u], 0xFFFFFFFFu, deadIdx);");
                sb.AppendLine("    if (deadIdx == 0u || deadIdx > " + sys.Capacity + "u)");
                sb.AppendLine("    {");
                sb.AppendLine("        InterlockedAdd(deadList[0u], 1u);");
                sb.AppendLine("        return;");
                sb.AppendLine("    }");
                sb.AppendLine("    uint index = deadList[2u + (deadIdx - 1u)];");
            }
            else
            {
                sb.AppendLine($"    uint index = particleId;");
                sb.AppendLine($"    if (index >= {sys.Capacity}u) return;");
            }

            sb.AppendLine("    VFXParticleAttrs a = DefaultParticleAttrs(particleId, systemSeed);");
            EmitBlocks(sb, sys.Initialize, sys, isUpdate: false);
            sb.AppendLine("    StoreParticleAttrs(attributeBuffer, index, a);");
            sb.AppendLine("}");
            return sb.ToString();
        }

        public static string GenerateUpdateCompute(SystemCompileInfo sys)
        {
            var sb = new StringBuilder(4096);
            sb.AppendLine("#pragma kernel CSMain");
            sb.AppendLine("#define NB_THREADS_PER_GROUP 64");
            sb.AppendLine(CommonParticleStructHlsl);
            sb.AppendLine("RWByteAddressBuffer attributeBuffer;");
            sb.AppendLine("ByteAddressBuffer graphValuesBuffer;");
            sb.AppendLine("StructuredBuffer<uint> instancingPrefixSum;");
            if (sys.HasKill && !sys.HasStrips)
                sb.AppendLine("RWStructuredBuffer<uint> deadList;");
            if (sys.HasStrips)
                sb.AppendLine("RWStructuredBuffer<uint> stripDataBuffer;");
            if (sys.ComputesBounds)
                sb.AppendLine("RWStructuredBuffer<uint> boundsBuffer;");
            sb.AppendLine("Texture2D bakedTexture;");
            sb.AppendLine("SamplerState samplerbakedTexture;");
            sb.AppendLine("uint dispatchWidth;");
            sb.AppendLine("uint4 instancingConstants;");
            sb.AppendLine("uint4 instancingBufferOffsets;");
            sb.AppendLine("float4 cameraXRSettings;");
            sb.AppendLine();
            sb.AppendLine("[numthreads(64, 1, 1)]");
            sb.AppendLine("void CSMain(uint3 groupId : SV_GroupID, uint3 groupThreadId : SV_GroupThreadID)");
            sb.AppendLine("{");
            sb.AppendLine("    uint index = (groupId.x + groupId.y * max(dispatchWidth, 1u)) * 64u + groupThreadId.x;");
            sb.AppendLine("    uint maxParticles = graphValuesBuffer.Load(0u);");
            sb.AppendLine($"    if (index >= maxParticles || index >= {sys.Capacity}u) return;");
            sb.AppendLine("    VFXParticleAttrs a = LoadParticleAttrsRW(attributeBuffer, index);");
            sb.AppendLine("    if (a.alive == 0u) return;");
            sb.AppendLine($"    float deltaTime = asfloat(graphValuesBuffer.Load({sys.DeltaTimeGraphWordOffset * 4}u));");
            sb.AppendLine($"    float totalTime = asfloat(graphValuesBuffer.Load({sys.TotalTimeGraphWordOffset * 4}u));");
            sb.AppendLine("    a.age += deltaTime;");

            if (sys.HasKill)
            {
                sb.AppendLine("    if (a.age >= a.lifetime)");
                sb.AppendLine("    {");
                sb.AppendLine("        a.alive = 0u;");
                sb.AppendLine("        StoreParticleAttrs(attributeBuffer, index, a);");
                if (!sys.HasStrips)
                {
                    sb.AppendLine("        uint deadSlot;");
                    sb.AppendLine("        InterlockedAdd(deadList[0u], 1u, deadSlot);");
                    sb.AppendLine($"        if (deadSlot < {sys.Capacity}u) deadList[2u + deadSlot] = index;");
                }
                sb.AppendLine("        return;");
                sb.AppendLine("    }");
            }

            EmitBlocks(sb, sys.Update, sys, isUpdate: true);

            if (sys.HasKill)
            {
                sb.AppendLine("    if (a.alive == 0u)");
                sb.AppendLine("    {");
                sb.AppendLine("        StoreParticleAttrs(attributeBuffer, index, a);");
                if (!sys.HasStrips)
                {
                    sb.AppendLine("        uint deadSlotKill;");
                    sb.AppendLine("        InterlockedAdd(deadList[0u], 1u, deadSlotKill);");
                    sb.AppendLine($"        if (deadSlotKill < {sys.Capacity}u) deadList[2u + deadSlotKill] = index;");
                }
                sb.AppendLine("        return;");
                sb.AppendLine("    }");
            }

            if (sys.EulerIntegration)
            {
                sb.AppendLine("    a.position += a.velocity * deltaTime;");
                sb.AppendLine("    a.angle += a.angularVelocity * deltaTime;");
            }

            if (sys.HasStrips && sys.HasKill)
            {
                uint pps = Math.Max(1u, sys.ParticlePerStripCount);
                sb.AppendLine($"    uint sIdx = index / {pps}u;");
                sb.AppendLine($"    uint localIdx = index % {pps}u;");
                sb.AppendLine("    uint sBase = 1u + sIdx * 5u;");
                sb.AppendLine("    uint firstIdx = stripDataBuffer[sBase + 0u];");
                sb.AppendLine($"    uint relIdx = (localIdx + {pps}u - firstIdx) % {pps}u;");
                sb.AppendLine($"    InterlockedMax(stripDataBuffer[sBase + 3u], {pps}u - relIdx);");
                sb.AppendLine("    InterlockedMax(stripDataBuffer[sBase + 4u], relIdx + 1u);");
            }

            if (sys.ComputesBounds)
            {
                sb.AppendLine("    float3 halfSz = a.size * a.scale * 0.5f;");
                sb.AppendLine("    float3 bmin = a.position - halfSz;");
                sb.AppendLine("    float3 bmax = a.position + halfSz;");
                sb.AppendLine("    uint3 umin = uint3(asuint(bmin.x) ^ ((asuint(bmin.x) & 0x80000000u) != 0u ? 0xFFFFFFFFu : 0x80000000u), asuint(bmin.y) ^ ((asuint(bmin.y) & 0x80000000u) != 0u ? 0xFFFFFFFFu : 0x80000000u), asuint(bmin.z) ^ ((asuint(bmin.z) & 0x80000000u) != 0u ? 0xFFFFFFFFu : 0x80000000u));");
                sb.AppendLine("    uint3 umax = uint3(asuint(bmax.x) ^ ((asuint(bmax.x) & 0x80000000u) != 0u ? 0xFFFFFFFFu : 0x80000000u), asuint(bmax.y) ^ ((asuint(bmax.y) & 0x80000000u) != 0u ? 0xFFFFFFFFu : 0x80000000u), asuint(bmax.z) ^ ((asuint(bmax.z) & 0x80000000u) != 0u ? 0xFFFFFFFFu : 0x80000000u));");
                sb.AppendLine("    InterlockedMin(boundsBuffer[0], umin.x); InterlockedMin(boundsBuffer[1], umin.y); InterlockedMin(boundsBuffer[2], umin.z);");
                sb.AppendLine("    InterlockedMax(boundsBuffer[3], umax.x); InterlockedMax(boundsBuffer[4], umax.y); InterlockedMax(boundsBuffer[5], umax.z);");
            }

            sb.AppendLine("    StoreParticleAttrs(attributeBuffer, index, a);");
            sb.AppendLine("}");
            return sb.ToString();
        }

        public static string GeneratePerCameraCompute(SystemCompileInfo sys, bool isKvpSort, bool frustumCull, int localToWorldWordOffset)
        {
            var sb = new StringBuilder(2048);
            sb.AppendLine("#pragma kernel CSMain");
            sb.AppendLine("#define NB_THREADS_PER_GROUP 64");
            sb.AppendLine(CommonParticleStructHlsl);
            sb.AppendLine("ByteAddressBuffer attributeBuffer;");
            sb.AppendLine("ByteAddressBuffer graphValuesBuffer;");
            sb.AppendLine("RWByteAddressBuffer outputBuffer0;");
            sb.AppendLine("uint dispatchWidth;");
            sb.AppendLine("uint4 instancingConstants;");
            sb.AppendLine("uint4 instancingBufferOffsets;");
            sb.AppendLine("float4 cameraXRSettings;");
            sb.AppendLine("float4 _WorldSpaceCameraPos;");
            sb.AppendLine("float4x4 unity_MatrixV;");
            sb.AppendLine("float4x4 _NonJitteredViewProjMatrix;");
            sb.AppendLine();
            sb.AppendLine("[numthreads(64, 1, 1)]");
            sb.AppendLine("void CSMain(uint3 groupId : SV_GroupID, uint3 groupThreadId : SV_GroupThreadID)");
            sb.AppendLine("{");
            sb.AppendLine("    uint index = (groupId.x + groupId.y * max(dispatchWidth, 1u)) * 64u + groupThreadId.x;");
            sb.AppendLine("    uint maxParticles = graphValuesBuffer.Load(0u);");
            sb.AppendLine($"    if (index >= maxParticles || index >= {sys.Capacity}u) return;");
            sb.AppendLine("    VFXParticleAttrs a = LoadParticleAttrs(attributeBuffer, index);");
            sb.AppendLine("    if (a.alive == 0u) return;");
            sb.AppendLine("    float3 posWS = a.position;");
            if (!sys.WorldSpace && localToWorldWordOffset >= 0)
            {
                int b = localToWorldWordOffset * 4;
                sb.AppendLine($"    float4 c0 = asfloat(graphValuesBuffer.Load4({b + 0}u));");
                sb.AppendLine($"    float4 c1 = asfloat(graphValuesBuffer.Load4({b + 16}u));");
                sb.AppendLine($"    float4 c2 = asfloat(graphValuesBuffer.Load4({b + 32}u));");
                sb.AppendLine($"    float4 c3 = asfloat(graphValuesBuffer.Load4({b + 48}u));");
                sb.AppendLine("    posWS = c0.xyz * a.position.x + c1.xyz * a.position.y + c2.xyz * a.position.z + c3.xyz;");
            }
            if (frustumCull)
            {
                sb.AppendLine("    float4 clipPos = mul(_NonJitteredViewProjMatrix, float4(posWS, 1.0f));");
                sb.AppendLine("    float radiusPad = max(a.size * max(a.scale.x, max(a.scale.y, a.scale.z)), 0.1f) * 2.0f;");
                sb.AppendLine("    float wBound = abs(clipPos.w) + radiusPad;");
                sb.AppendLine("    if (clipPos.x < -wBound || clipPos.x > wBound || clipPos.y < -wBound || clipPos.y > wBound || clipPos.w < -radiusPad) return;");
            }
            if (isKvpSort)
            {
                sb.AppendLine("    float3 diff = posWS - _WorldSpaceCameraPos.xyz;");
                sb.AppendLine("    float distSq = dot(diff, diff);");
                sb.AppendLine("    uint outSlot;");
                sb.AppendLine("    outputBuffer0.InterlockedAdd(4u, 1u, outSlot);");
                sb.AppendLine($"    if (outSlot < {sys.Capacity}u)");
                sb.AppendLine("    {");
                sb.AppendLine("        outputBuffer0.Store2((outSlot + 1u) * 8u, uint2(asuint(distSq), index));");
                sb.AppendLine("    }");
            }
            else
            {
                sb.AppendLine("    uint outSlot;");
                sb.AppendLine("    outputBuffer0.InterlockedAdd(0u, 1u, outSlot);");
                sb.AppendLine($"    if (outSlot < {sys.Capacity}u)");
                sb.AppendLine("    {");
                sb.AppendLine("        outputBuffer0.Store((outSlot + 1u) * 4u, index);");
                sb.AppendLine("    }");
            }
            sb.AppendLine("}");
            return sb.ToString();
        }

        private static bool TryGetSlotBinding(VFXSlot slot, SystemCompileInfo sys, out (int wordOffset, VFXValueType valueType) binding)
        {
            binding = default;
            if (slot == null || sys == null || sys.SlotGraphBindings == null || sys.SlotGraphBindings.Count == 0)
                return false;
            if (sys.SlotGraphBindings.TryGetValue(slot, out binding))
                return true;

            // Check single-child wrapper slots (Position.position, Vector.vector, DirectionType.direction)
            var sub = VFXSlotHelpers.GetChildren(slot);
            if (sub != null && sub.Count == 1 && sub[0] is VFXSlot childSlot && sys.SlotGraphBindings.TryGetValue(childSlot, out binding))
                return true;
            return false;
        }

        private static string EmitFloatExpr(VFXSlot slot, SystemCompileInfo sys, float fallback)
        {
            if (TryGetSlotBinding(slot, sys, out var b))
            {
                uint byteOff = (uint)(b.wordOffset * 4);
                switch (b.valueType)
                {
                    case VFXValueType.Float:
                        return $"asfloat(graphValuesBuffer.Load({byteOff}u))";
                    case VFXValueType.Int32:
                        return $"((float)asint(graphValuesBuffer.Load({byteOff}u)))";
                    case VFXValueType.Uint32:
                        return $"((float)graphValuesBuffer.Load({byteOff}u))";
                    case VFXValueType.Boolean:
                        return $"((graphValuesBuffer.Load({byteOff}u) != 0u) ? 1.0f : 0.0f)";
                    case VFXValueType.Float2:
                    case VFXValueType.Float3:
                    case VFXValueType.Float4:
                        return $"asfloat(graphValuesBuffer.Load({byteOff}u))";
                }
            }
            return VFXSlotHelpers.Fmt(slot != null ? VFXSlotHelpers.ReadFloat(slot, fallback) : fallback);
        }

        private static string EmitVector2Expr(VFXSlot slot, SystemCompileInfo sys, Vector2 fallback)
        {
            if (TryGetSlotBinding(slot, sys, out var b))
            {
                uint byteOff = (uint)(b.wordOffset * 4);
                switch (b.valueType)
                {
                    case VFXValueType.Float2:
                        return $"asfloat(graphValuesBuffer.Load2({byteOff}u))";
                    case VFXValueType.Float3:
                        return $"asfloat(graphValuesBuffer.Load3({byteOff}u)).xy";
                    case VFXValueType.Float4:
                        return $"asfloat(graphValuesBuffer.Load4({byteOff}u)).xy";
                    case VFXValueType.Float:
                        return $"(asfloat(graphValuesBuffer.Load({byteOff}u)).xx)";
                }
            }
            var v = slot != null ? VFXSlotHelpers.ReadVector2(slot, fallback) : fallback;
            return $"float2({VFXSlotHelpers.Fmt(v.x)}, {VFXSlotHelpers.Fmt(v.y)})";
        }

        private static string EmitVector3Expr(VFXSlot slot, SystemCompileInfo sys, Vector3 fallback)
        {
            if (TryGetSlotBinding(slot, sys, out var b))
            {
                uint byteOff = (uint)(b.wordOffset * 4);
                switch (b.valueType)
                {
                    case VFXValueType.Float3:
                        return $"asfloat(graphValuesBuffer.Load3({byteOff}u))";
                    case VFXValueType.Float4:
                        return $"asfloat(graphValuesBuffer.Load4({byteOff}u)).xyz";
                    case VFXValueType.Float2:
                        return $"float3(asfloat(graphValuesBuffer.Load2({byteOff}u)), 0.0f)";
                    case VFXValueType.Float:
                        return $"(asfloat(graphValuesBuffer.Load({byteOff}u)).xxx)";
                }
            }
            return VFXSlotHelpers.Fmt3(slot != null ? VFXSlotHelpers.ReadVector3(slot, fallback) : fallback);
        }

        private static string EmitVector4Expr(VFXSlot slot, SystemCompileInfo sys, Vector4 fallback)
        {
            if (TryGetSlotBinding(slot, sys, out var b))
            {
                uint byteOff = (uint)(b.wordOffset * 4);
                switch (b.valueType)
                {
                    case VFXValueType.Float4:
                        return $"asfloat(graphValuesBuffer.Load4({byteOff}u))";
                    case VFXValueType.Float3:
                        return $"float4(asfloat(graphValuesBuffer.Load3({byteOff}u)), 1.0f)";
                    case VFXValueType.Float2:
                        return $"float4(asfloat(graphValuesBuffer.Load2({byteOff}u)), 0.0f, 1.0f)";
                    case VFXValueType.Float:
                        return $"(asfloat(graphValuesBuffer.Load({byteOff}u)).xxxx)";
                }
            }
            var v = slot != null ? VFXSlotHelpers.ReadVector4(slot, fallback) : fallback;
            return $"float4({VFXSlotHelpers.Fmt(v.x)}, {VFXSlotHelpers.Fmt(v.y)}, {VFXSlotHelpers.Fmt(v.z)}, {VFXSlotHelpers.Fmt(v.w)})";
        }

        private static int GetSlotSpaceMatrixWordOffset(VFXSlot slot, SystemCompileInfo sys)
        {
            if (slot == null || sys == null) return -1;
            var space = VFXSlotHelpers.GetSlotSpace(slot);
            if (space == VFXSpace.Local && sys.WorldSpace)
                return sys.LocalToWorldGraphWordOffset;
            if (space == VFXSpace.World && !sys.WorldSpace)
                return sys.WorldToLocalGraphWordOffset;
            return -1;
        }

        private static string TransformPosSlotSpace(string expr, VFXSlot slot, SystemCompileInfo sys)
        {
            int matOff = GetSlotSpaceMatrixWordOffset(slot, sys);
            if (matOff < 0) return expr;
            return $"VFXTransformPosFromGraph(graphValuesBuffer, {(uint)(matOff * 4)}u, ({expr}))";
        }

        private static string TransformVecSlotSpace(string expr, VFXSlot slot, SystemCompileInfo sys)
        {
            int matOff = GetSlotSpaceMatrixWordOffset(slot, sys);
            if (matOff < 0) return expr;
            return $"VFXTransformVecFromGraph(graphValuesBuffer, {(uint)(matOff * 4)}u, ({expr}))";
        }

        private static VFXSlot FindChildSlotByName(VFXSlot parent, string name)
        {
            var children = VFXSlotHelpers.GetChildren(parent);
            if (children == null) return null;
            for (int i = 0; i < children.Count; i++)
            {
                if (children[i] is VFXSlot cs)
                {
                    if (string.Equals(VFXSlotHelpers.GetSlotPropertyName(cs), name, StringComparison.Ordinal))
                        return cs;
                    var nested = FindChildSlotByName(cs, name);
                    if (nested != null)
                        return nested;
                }
            }
            return null;
        }

        private static bool TryBeginDynamicActivation(StringBuilder sb, VFXSlot dynActSlot, SystemCompileInfo sys)
        {
            if (dynActSlot != null && TryGetSlotBinding(dynActSlot, sys, out var b))
            {
                uint byteOff = (uint)(b.wordOffset * 4);
                string cond = b.valueType == VFXValueType.Float
                    ? $"(asfloat(graphValuesBuffer.Load({byteOff}u)) != 0.0f)"
                    : (b.valueType == VFXValueType.Boolean
                        ? $"((graphValuesBuffer.Load({byteOff}u) & 0xFFu) != 0u)"
                        : $"(graphValuesBuffer.Load({byteOff}u) != 0u)");
                sb.AppendLine($"    if ({cond})");
                sb.AppendLine("    {");
                return true;
            }
            return false;
        }

        private static void EmitBlocks(StringBuilder sb, VFXContext context, SystemCompileInfo sys, bool isUpdate)
        {
            var children = VFXSlotHelpers.GetChildren(context);
            if (children == null) return;

            foreach (var child in children)
            {
                if (child == null) continue;
                var block = child as VFXBlock;
                if (block == null) continue;
                if (!VFXSlotHelpers.IsBlockEnabled(block, out var dynActSlot))
                    continue;

                bool wrapped = TryBeginDynamicActivation(sb, dynActSlot, sys);
                var inputs = VFXSlotHelpers.GetInputSlots(block);
                string tname = block.GetType().Name;

                if (block is SetAttribute setAttr)
                {
                    EmitSetAttribute(sb, setAttr, inputs, sys, allowSourceBuffer: !isUpdate);
                }
                else if (tname == "Gravity")
                {
                    var gSlot = inputs != null && inputs.Count > 0 ? inputs[0] : null;
                    string gExpr = TransformVecSlotSpace(EmitVector3Expr(gSlot, sys, new Vector3(0f, -9.81f, 0f)), gSlot, sys);
                    sb.AppendLine($"    a.velocity += ({gExpr}) * deltaTime;");
                }
                else if (tname == "Force")
                {
                    var fSlot = inputs != null && inputs.Count > 0 ? inputs[0] : null;
                    string fExpr = TransformVecSlotSpace(EmitVector3Expr(fSlot, sys, Vector3.zero), fSlot, sys);
                    sb.AppendLine($"    a.velocity += ({fExpr}) * deltaTime;");
                }
                else if (tname == "Drag")
                {
                    var dSlot = inputs != null && inputs.Count > 0 ? inputs[0] : null;
                    sb.AppendLine($"    a.velocity *= max(0.0f, 1.0f - ({EmitFloatExpr(dSlot, sys, 1f)}) * deltaTime);");
                }
                else if (tname == "PositionShape")
                {
                    EmitPositionShape(sb, block, inputs, sys);
                }
                else if (tname == "TileWarp")
                {
                    EmitTileWarp(sb, inputs, sys);
                }
                else if (tname == "VelocityDirection" || tname == "VelocitySpeed" || tname == "VelocityRandomize")
                {
                    EmitVelocityBlock(sb, tname, inputs, sys);
                }
                else if (tname == "Turbulence")
                {
                    var intensitySlot = inputs != null ? VFXSlotHelpers.FindSlotByName(inputs, "Intensity") : null;
                    string intensityExpr = EmitFloatExpr(intensitySlot, sys, 1f);
                    sb.AppendLine($"    a.velocity += float3(sin(a.position.y + totalTime), cos(a.position.x + totalTime), sin(a.position.z - totalTime)) * (({intensityExpr}) * 0.25f * deltaTime);");
                }
                else if (tname == "FlipbookPlay")
                {
                    var fpsSlot = inputs != null && inputs.Count > 0 ? inputs[0] : null;
                    sb.AppendLine($"    a.texIndex += ({EmitFloatExpr(fpsSlot, sys, 25f)}) * deltaTime;");
                }
                else if (tname == "AttributeFromCurve")
                {
                    EmitAttributeFromCurve(sb, block, inputs, sys);
                }
                else if (block is ColorOverLife colorOverLife)
                {
                    EmitColorOverLife(sb, colorOverLife, inputs, sys);
                }
                else if (tname.Contains("Kill") || (block is CollisionBase cb && cb.behavior == CollisionBase.Behavior.Kill))
                {
                    EmitKillBlock(sb, block, inputs, sys);
                }

                if (wrapped)
                    sb.AppendLine("    }");
            }
        }

        private static bool TryEmitSourceAttrExpr(string attr, bool isScalar, SystemCompileInfo sys, out string expr)
        {
            expr = null;
            if (sys == null || sys.SourceAttrOffsets == null)
                return false;

            if (sys.SourceAttrOffsets.TryGetValue(attr, out var info))
            {
                uint off = (uint)info.wordOffset;
                if (isScalar)
                {
                    switch (info.valueType)
                    {
                        case VFXValueType.Float:
                            expr = $"asfloat(sourceAttributeBuffer[srcBase + {off}u])";
                            return true;
                        case VFXValueType.Int32:
                            expr = $"((float)asint(sourceAttributeBuffer[srcBase + {off}u]))";
                            return true;
                        case VFXValueType.Uint32:
                            expr = $"((float)sourceAttributeBuffer[srcBase + {off}u])";
                            return true;
                        case VFXValueType.Boolean:
                            expr = $"((sourceAttributeBuffer[srcBase + {off}u] != 0u) ? 1.0f : 0.0f)";
                            return true;
                    }
                }
                else if (info.valueType == VFXValueType.Float3)
                {
                    expr = $"float3(asfloat(sourceAttributeBuffer[srcBase + {off}u]), asfloat(sourceAttributeBuffer[srcBase + {off + 1u}u]), asfloat(sourceAttributeBuffer[srcBase + {off + 2u}u]))";
                    return true;
                }
                else if (info.valueType == VFXValueType.Float4)
                {
                    expr = $"float3(asfloat(sourceAttributeBuffer[srcBase + {off}u]), asfloat(sourceAttributeBuffer[srcBase + {off + 1u}u]), asfloat(sourceAttributeBuffer[srcBase + {off + 2u}u]))";
                    return true;
                }
                else if (info.valueType == VFXValueType.Float)
                {
                    expr = $"(asfloat(sourceAttributeBuffer[srcBase + {off}u]).xxx)";
                    return true;
                }
            }

            // Handle scalar component attributes derived from vector source attributes (e.g. positionX -> position.x)
            if (isScalar && attr.Length > 1)
            {
                char axis = attr[attr.Length - 1];
                uint compIdx = axis == 'X' ? 0u : (axis == 'Y' ? 1u : (axis == 'Z' ? 2u : 99u));
                if (compIdx < 3u)
                {
                    string baseName = attr.Substring(0, attr.Length - 1);
                    if (sys.SourceAttrOffsets.TryGetValue(baseName, out var vecInfo) && (vecInfo.valueType == VFXValueType.Float3 || vecInfo.valueType == VFXValueType.Float4))
                    {
                        expr = $"asfloat(sourceAttributeBuffer[srcBase + {(uint)vecInfo.wordOffset + compIdx}u])";
                        return true;
                    }
                }
            }
            return false;
        }

        private static string ResolveBlendExpr(List<VFXSlot> inputs, SystemCompileInfo sys, AttributeCompositionMode comp, int minValueSlots = 1)
        {
            if (comp != AttributeCompositionMode.Blend || inputs == null || inputs.Count == 0)
                return "0.5f";
            var blendSlot = VFXSlotHelpers.FindSlotByName(inputs, "Blend")
                ?? VFXSlotHelpers.FindSlotByName(inputs, "blend");
            if (blendSlot == null && inputs.Count > minValueSlots)
                blendSlot = inputs[inputs.Count - 1];
            return blendSlot != null ? EmitFloatExpr(blendSlot, sys, 0.5f) : "0.5f";
        }

        private static void EmitSetAttribute(StringBuilder sb, SetAttribute block, List<VFXSlot> inputs, SystemCompileInfo sys, bool allowSourceBuffer = false)
        {
            string attr = block.attribute ?? string.Empty;
            if (string.IsNullOrEmpty(attr))
                return;

            var comp = block.Composition;
            var randMode = block.Random;
            int minValueSlots = block.Source == SetAttribute.ValueSource.Source ? 0 : (randMode != RandomMode.Off ? 2 : 1);
            string blendExpr = ResolveBlendExpr(inputs, sys, comp, minValueSlots);

            if (attr == "alive")
            {
                if (block.Source == SetAttribute.ValueSource.Source && allowSourceBuffer && sys.SourceAttrOffsets.TryGetValue("alive", out var aliveInfo))
                {
                    sb.AppendLine($"    a.alive = sourceAttributeBuffer[srcBase + {(uint)aliveInfo.wordOffset}u] != 0u ? 1u : 0u;");
                }
                else if (inputs != null && inputs.Count > 0)
                {
                    string v = EmitFloatExpr(inputs[0], sys, 1f);
                    sb.AppendLine($"    a.alive = (({v}) != 0.0f) ? 1u : 0u;");
                }
                return;
            }

            if (attr == "seed")
            {
                if (block.Source == SetAttribute.ValueSource.Source && allowSourceBuffer && sys.SourceAttrOffsets.TryGetValue("seed", out var seedInfo))
                {
                    sb.AppendLine($"    a.seed = sourceAttributeBuffer[srcBase + {(uint)seedInfo.wordOffset}u];");
                }
                else if (inputs != null && inputs.Count > 0)
                {
                    string v = EmitFloatExpr(inputs[0], sys, 0f);
                    sb.AppendLine($"    a.seed = (uint)({v});");
                }
                return;
            }

            bool isScalar = attr == "lifetime" || attr == "age" || attr == "size" || attr == "alpha"
                || attr == "angleX" || attr == "angleY" || attr == "angleZ"
                || attr == "angularVelocityX" || attr == "angularVelocityY" || attr == "angularVelocityZ"
                || attr == "scaleX" || attr == "scaleY" || attr == "scaleZ"
                || attr == "positionX" || attr == "positionY" || attr == "positionZ"
                || attr == "texIndex" || attr == "mass" || attr == "rateCount_a" || attr == "rateCount_b";

            if (block.Source == SetAttribute.ValueSource.Source)
            {
                if (!allowSourceBuffer)
                    return;
                if (TryEmitSourceAttrExpr(attr, isScalar, sys, out string srcExpr))
                {
                    string lhsSrc = isScalar ? MapScalarAttribute(attr) : MapVectorAttribute(attr);
                    if (!string.IsNullOrEmpty(lhsSrc))
                        sb.AppendLine(ApplyComposition(lhsSrc, srcExpr, comp, blendExpr));
                }
                return;
            }

            if (inputs == null || inputs.Count == 0)
                return;

            if (isScalar)
            {
                string expr;
                if (randMode != RandomMode.Off && inputs.Count >= 2)
                {
                    string aExpr = EmitFloatExpr(inputs[0], sys, 0f);
                    string bExpr = EmitFloatExpr(inputs[1], sys, 1f);
                    expr = $"lerp({aExpr}, {bExpr}, VFXNextRand(a.seed))";
                }
                else
                {
                    expr = EmitFloatExpr(inputs[0], sys, 0f);
                }
                string lhs = MapScalarAttribute(attr);
                if (!string.IsNullOrEmpty(lhs))
                    sb.AppendLine(ApplyComposition(lhs, expr, comp, blendExpr));
            }
            else
            {
                string baseLhs = MapVectorAttribute(attr);
                if (string.IsNullOrEmpty(baseLhs))
                    return;
                string swizzle = ChannelSwizzle(block.channels, out int chanCount);
                string lhs = string.IsNullOrEmpty(swizzle) ? baseLhs : $"{baseLhs}.{swizzle}";
                string expr;
                if (chanCount == 1)
                {
                    if (randMode != RandomMode.Off && inputs.Count >= 2)
                    {
                        string aExpr = EmitFloatExpr(inputs[0], sys, 0f);
                        string bExpr = EmitFloatExpr(inputs[1], sys, 1f);
                        expr = $"lerp({aExpr}, {bExpr}, VFXNextRand(a.seed))";
                    }
                    else
                    {
                        expr = EmitFloatExpr(inputs[0], sys, 0f);
                    }
                }
                else if (chanCount == 2)
                {
                    if (randMode == RandomMode.PerComponent && inputs.Count >= 2)
                    {
                        string va = EmitVector2Expr(inputs[0], sys, Vector2.zero);
                        string vb = EmitVector2Expr(inputs[1], sys, Vector2.one);
                        expr = $"lerp({va}, {vb}, float2(VFXNextRand(a.seed), VFXNextRand(a.seed)))";
                    }
                    else if (randMode == RandomMode.Uniform && inputs.Count >= 2)
                    {
                        string va = EmitVector2Expr(inputs[0], sys, Vector2.zero);
                        string vb = EmitVector2Expr(inputs[1], sys, Vector2.one);
                        expr = $"lerp({va}, {vb}, VFXNextRand(a.seed))";
                    }
                    else
                    {
                        expr = EmitVector2Expr(inputs[0], sys, Vector2.zero);
                    }
                }
                else
                {
                    bool xformAsPos = attr == "position" && comp != AttributeCompositionMode.Add && comp != AttributeCompositionMode.Multiply;
                    bool xformAsVec = (attr == "position" && comp == AttributeCompositionMode.Add)
                        || (attr == "velocity" && comp != AttributeCompositionMode.Multiply);
                    string ApplyAttrSpace(string e, VFXSlot s)
                    {
                        if (xformAsPos) return TransformPosSlotSpace(e, s, sys);
                        if (xformAsVec) return TransformVecSlotSpace(e, s, sys);
                        return e;
                    }

                    if (randMode == RandomMode.PerComponent && inputs.Count >= 2)
                    {
                        string va = EmitVector3Expr(inputs[0], sys, Vector3.zero);
                        string vb = EmitVector3Expr(inputs[1], sys, Vector3.one);
                        if (VFXSlotHelpers.GetSlotSpace(inputs[0]) == VFXSlotHelpers.GetSlotSpace(inputs[1]))
                            expr = ApplyAttrSpace($"lerp({va}, {vb}, float3(VFXNextRand(a.seed), VFXNextRand(a.seed), VFXNextRand(a.seed)))", inputs[0]);
                        else
                            expr = $"lerp({ApplyAttrSpace(va, inputs[0])}, {ApplyAttrSpace(vb, inputs[1])}, float3(VFXNextRand(a.seed), VFXNextRand(a.seed), VFXNextRand(a.seed)))";
                    }
                    else if (randMode == RandomMode.Uniform && inputs.Count >= 2)
                    {
                        string va = EmitVector3Expr(inputs[0], sys, Vector3.zero);
                        string vb = EmitVector3Expr(inputs[1], sys, Vector3.one);
                        if (VFXSlotHelpers.GetSlotSpace(inputs[0]) == VFXSlotHelpers.GetSlotSpace(inputs[1]))
                            expr = ApplyAttrSpace($"lerp({va}, {vb}, VFXNextRand(a.seed))", inputs[0]);
                        else
                            expr = $"lerp({ApplyAttrSpace(va, inputs[0])}, {ApplyAttrSpace(vb, inputs[1])}, VFXNextRand(a.seed))";
                    }
                    else
                    {
                        expr = ApplyAttrSpace(EmitVector3Expr(inputs[0], sys, Vector3.zero), inputs[0]);
                    }
                }
                sb.AppendLine(ApplyComposition(lhs, expr, comp, blendExpr));
            }
        }

        private static string ChannelSwizzle(VariadicChannelOptions ch, out int count)
        {
            switch (ch)
            {
                case VariadicChannelOptions.X: count = 1; return "x";
                case VariadicChannelOptions.Y: count = 1; return "y";
                case VariadicChannelOptions.Z: count = 1; return "z";
                case VariadicChannelOptions.XY: count = 2; return "xy";
                case VariadicChannelOptions.XZ: count = 2; return "xz";
                case VariadicChannelOptions.YZ: count = 2; return "yz";
                default: count = 3; return string.Empty;
            }
        }

        private static string MapScalarAttribute(string attr)
        {
            switch (attr)
            {
                case "lifetime": return "a.lifetime";
                case "age": return "a.age";
                case "size": return "a.size";
                case "alpha": return "a.alpha";
                case "angleX": return "a.angle.x";
                case "angleY": return "a.angle.y";
                case "angleZ": return "a.angle.z";
                case "angularVelocityX": return "a.angularVelocity.x";
                case "angularVelocityY": return "a.angularVelocity.y";
                case "angularVelocityZ": return "a.angularVelocity.z";
                case "scaleX": return "a.scale.x";
                case "scaleY": return "a.scale.y";
                case "scaleZ": return "a.scale.z";
                case "positionX": return "a.position.x";
                case "positionY": return "a.position.y";
                case "positionZ": return "a.position.z";
                case "texIndex": return "a.texIndex";
                default: return null;
            }
        }

        private static string MapVectorAttribute(string attr)
        {
            switch (attr)
            {
                case "position": return "a.position";
                case "velocity": return "a.velocity";
                case "color": return "a.color";
                case "scale": return "a.scale";
                case "angle": return "a.angle";
                case "angularVelocity": return "a.angularVelocity";
                case "pivot": return "a.pivot";
                case "axisX": return "a.axisX";
                case "axisY": return "a.axisY";
                default: return null;
            }
        }

        private static string ApplyComposition(string lhs, string rhs, AttributeCompositionMode comp, string blendExpr = "0.5f")
        {
            switch (comp)
            {
                case AttributeCompositionMode.Add: return $"    {lhs} += {rhs};";
                case AttributeCompositionMode.Multiply: return $"    {lhs} *= {rhs};";
                case AttributeCompositionMode.Blend: return $"    {lhs} = lerp({lhs}, {rhs}, {blendExpr});";
                default: return $"    {lhs} = {rhs};";
            }
        }

        private static void EmitPositionShape(StringBuilder sb, VFXBlock block, List<VFXSlot> inputs, SystemCompileInfo sys)
        {
            VFXSlot shapeSlot = inputs != null && inputs.Count > 0 ? inputs[0] : null;
            object v = shapeSlot != null ? VFXSlotHelpers.ResolveValue(shapeSlot) : null;
            var posMode = VFXSlotHelpers.GetFieldValue(block, "positionMode", PositionBase.PositionMode.Surface);
            var compPos = VFXSlotHelpers.GetFieldValue(block, "compositionPosition", AttributeCompositionMode.Overwrite);
            var shapeField = VFXSlotHelpers.GetFieldValue<PositionShapeBase.Type>(block, "shape", PositionShapeBase.Type.Sphere);
            bool isSurface = posMode == PositionBase.PositionMode.Surface;
            string ShapePosInSimSpace(string posExpr) => compPos == AttributeCompositionMode.Add
                ? TransformVecSlotSpace(posExpr, shapeSlot, sys)
                : TransformPosSlotSpace(posExpr, shapeSlot, sys);

            if (v is Line ln || (v == null && shapeField == PositionShapeBase.Type.Line))
            {
                Vector3 defStart = v is Line l0 ? l0.start : Vector3.zero;
                Vector3 defEnd = v is Line l1 ? l1.end : Vector3.right;
                string startExpr = EmitVector3Expr(FindChildSlotByName(shapeSlot, "start"), sys, defStart);
                string endExpr = EmitVector3Expr(FindChildSlotByName(shapeSlot, "end"), sys, defEnd);
                sb.AppendLine(ApplyComposition("a.position", ShapePosInSimSpace($"lerp({startExpr}, {endExpr}, VFXNextRand(a.seed))"), compPos));
                return;
            }

            if (v is OrientedBox || v is AABox || (v == null && shapeField == PositionShapeBase.Type.Box))
            {
                Vector3 center = Vector3.zero;
                Vector3 angles = Vector3.zero;
                Vector3 boxSize = Vector3.one;
                if (v is OrientedBox ob) { center = ob.center; angles = ob.angles; boxSize = ob.size; }
                else if (v is AABox ab) { center = ab.center; boxSize = ab.size; }
                string centerExpr = EmitVector3Expr(FindChildSlotByName(shapeSlot, "center"), sys, center);
                string sizeExpr = EmitVector3Expr(FindChildSlotByName(shapeSlot, "size"), sys, boxSize);
                var anglesSlot = FindChildSlotByName(shapeSlot, "angles");
                string anglesExpr = anglesSlot != null ? EmitVector3Expr(anglesSlot, sys, angles) : VFXSlotHelpers.Fmt3(angles);
                sb.AppendLine("    {");
                sb.AppendLine($"        float3 psSize = {sizeExpr};");
                if (isSurface)
                {
                    sb.AppendLine("        float3 absS = abs(psSize);");
                    sb.AppendLine("        float aXY = absS.x * absS.y;");
                    sb.AppendLine("        float aXZ = absS.x * absS.z;");
                    sb.AppendLine("        float aYZ = absS.y * absS.z;");
                    sb.AppendLine("        float aTot = max(aXY + aXZ + aYZ, 1e-6f);");
                    sb.AppendLine("        float fPick = VFXNextRand(a.seed) * aTot;");
                    sb.AppendLine("        float fSgn = VFXNextRand(a.seed) < 0.5f ? -0.5f : 0.5f;");
                    sb.AppendLine("        float u0 = VFXNextRand(a.seed) - 0.5f;");
                    sb.AppendLine("        float u1 = VFXNextRand(a.seed) - 0.5f;");
                    sb.AppendLine("        float3 psLocal;");
                    sb.AppendLine("        if (fPick < aXY) psLocal = float3(u0 * psSize.x, u1 * psSize.y, fSgn * psSize.z);");
                    sb.AppendLine("        else if (fPick < aXY + aXZ) psLocal = float3(u0 * psSize.x, fSgn * psSize.y, u1 * psSize.z);");
                    sb.AppendLine("        else psLocal = float3(fSgn * psSize.x, u0 * psSize.y, u1 * psSize.z);");
                }
                else
                {
                    sb.AppendLine("        float3 psLocal = (float3(VFXNextRand(a.seed), VFXNextRand(a.seed), VFXNextRand(a.seed)) - 0.5f) * psSize;");
                }
                if (anglesSlot != null || angles != Vector3.zero)
                    sb.AppendLine($"        psLocal = VFXRotateEulerDeg(psLocal, {anglesExpr});");
                sb.AppendLine($"        float3 psPos = ({centerExpr}) + psLocal;");
                sb.AppendLine("    " + ApplyComposition("a.position", ShapePosInSimSpace("psPos"), compPos));
                sb.AppendLine("    }");
                return;
            }

            if (v is TArcCircle || v is TCircle || v is Circle || (v == null && shapeField == PositionShapeBase.Type.Circle))
            {
                Vector3 pos = Vector3.zero;
                Vector3 angles = Vector3.zero;
                Vector3 scale = Vector3.one;
                float radius = 1.0f;
                float arc = 6.2831853f;
                if (v is TArcCircle tac)
                {
                    arc = tac.arc;
                    if (tac.circle != null)
                    {
                        radius = tac.circle.radius;
                        if (tac.circle.transform != null)
                        {
                            pos = tac.circle.transform.position;
                            angles = tac.circle.transform.angles;
                            scale = tac.circle.transform.scale;
                        }
                    }
                }
                else if (v is TCircle tc)
                {
                    radius = tc.radius;
                    if (tc.transform != null) { pos = tc.transform.position; angles = tc.transform.angles; scale = tc.transform.scale; }
                }
                else if (v is Circle ci)
                {
                    pos = ci.center;
                    radius = ci.radius;
                }
                if (scale == Vector3.zero) scale = Vector3.one;
                var posSlot = FindChildSlotByName(shapeSlot, "position") ?? FindChildSlotByName(shapeSlot, "center");
                var angSlot = FindChildSlotByName(shapeSlot, "angles");
                var sclSlot = FindChildSlotByName(shapeSlot, "scale");
                string posExpr = EmitVector3Expr(posSlot, sys, pos);
                string radExpr = EmitFloatExpr(FindChildSlotByName(shapeSlot, "radius"), sys, radius);
                string arcExpr = EmitFloatExpr(FindChildSlotByName(shapeSlot, "arc"), sys, arc);
                sb.AppendLine("    {");
                sb.AppendLine($"        float psTheta = VFXNextRand(a.seed) * ({arcExpr});");
                sb.AppendLine(isSurface
                    ? $"        float psRad = ({radExpr});"
                    : $"        float psRad = ({radExpr}) * sqrt(VFXNextRand(a.seed));");
                sb.AppendLine("        float3 psLocal = float3(cos(psTheta) * psRad, sin(psTheta) * psRad, 0.0f);");
                if (sclSlot != null || scale != Vector3.one)
                    sb.AppendLine($"        psLocal *= ({EmitVector3Expr(sclSlot, sys, scale)});");
                if (angSlot != null || angles != Vector3.zero)
                    sb.AppendLine($"        psLocal = VFXRotateEulerDeg(psLocal, {EmitVector3Expr(angSlot, sys, angles)});");
                sb.AppendLine($"        float3 psPos = ({posExpr}) + psLocal;");
                sb.AppendLine("    " + ApplyComposition("a.position", ShapePosInSimSpace("psPos"), compPos));
                sb.AppendLine("    }");
                return;
            }

            if (v is Cylinder || (v == null && shapeField == PositionShapeBase.Type.Cylinder))
            {
                Vector3 center = Vector3.zero;
                float radius = 1.0f;
                float height = 1.0f;
                if (v is Cylinder cy) { center = cy.center; radius = cy.radius; height = cy.height; }
                string centerExpr = EmitVector3Expr(FindChildSlotByName(shapeSlot, "center"), sys, center);
                string radExpr = EmitFloatExpr(FindChildSlotByName(shapeSlot, "radius"), sys, radius);
                string hExpr = EmitFloatExpr(FindChildSlotByName(shapeSlot, "height"), sys, height);
                sb.AppendLine("    {");
                sb.AppendLine("        float psTheta = VFXNextRand(a.seed) * 6.2831853f;");
                sb.AppendLine(isSurface
                    ? $"        float psRad = ({radExpr});"
                    : $"        float psRad = ({radExpr}) * sqrt(VFXNextRand(a.seed));");
                sb.AppendLine($"        float psY = (VFXNextRand(a.seed) - 0.5f) * ({hExpr});");
                sb.AppendLine($"        float3 psPos = ({centerExpr}) + float3(cos(psTheta) * psRad, psY, sin(psTheta) * psRad);");
                sb.AppendLine("    " + ApplyComposition("a.position", ShapePosInSimSpace("psPos"), compPos));
                sb.AppendLine("    }");
                return;
            }

            if (v is TArcCone || v is TCone || v is ArcCone || v is Cone || (v == null && shapeField == PositionShapeBase.Type.Cone))
            {
                Vector3 pos = Vector3.zero;
                Vector3 angles = Vector3.zero;
                Vector3 scale = Vector3.one;
                float r0 = 1.0f, r1 = 0.0f, h = 1.0f, arc = 6.2831853f;
                if (v is TArcCone tac)
                {
                    arc = tac.arc;
                    if (tac.cone != null)
                    {
                        r0 = tac.cone.baseRadius; r1 = tac.cone.topRadius; h = tac.cone.height;
                        if (tac.cone.transform != null) { pos = tac.cone.transform.position; angles = tac.cone.transform.angles; scale = tac.cone.transform.scale; }
                    }
                }
                else if (v is TCone tc)
                {
                    r0 = tc.baseRadius; r1 = tc.topRadius; h = tc.height;
                    if (tc.transform != null) { pos = tc.transform.position; angles = tc.transform.angles; scale = tc.transform.scale; }
                }
                else if (v is ArcCone ac) { pos = ac.center; r0 = ac.radius0; r1 = ac.radius1; h = ac.height; arc = ac.arc; }
                else if (v is Cone co) { pos = co.center; r0 = co.radius0; r1 = co.radius1; h = co.height; }
                if (scale == Vector3.zero) scale = Vector3.one;
                var posSlot = FindChildSlotByName(shapeSlot, "position") ?? FindChildSlotByName(shapeSlot, "center");
                var angSlot = FindChildSlotByName(shapeSlot, "angles");
                var sclSlot = FindChildSlotByName(shapeSlot, "scale");
                string posExpr = EmitVector3Expr(posSlot, sys, pos);
                string r0Expr = EmitFloatExpr(FindChildSlotByName(shapeSlot, "baseRadius") ?? FindChildSlotByName(shapeSlot, "radius0"), sys, r0);
                string r1Expr = EmitFloatExpr(FindChildSlotByName(shapeSlot, "topRadius") ?? FindChildSlotByName(shapeSlot, "radius1"), sys, r1);
                string hExpr = EmitFloatExpr(FindChildSlotByName(shapeSlot, "height"), sys, h);
                string arcExpr = EmitFloatExpr(FindChildSlotByName(shapeSlot, "arc"), sys, arc);
                sb.AppendLine("    {");
                sb.AppendLine($"        float psTheta = VFXNextRand(a.seed) * ({arcExpr});");
                sb.AppendLine("        float psT = VFXNextRand(a.seed);");
                sb.AppendLine($"        float psR = lerp({r0Expr}, {r1Expr}, psT);");
                if (!isSurface)
                    sb.AppendLine("        psR *= sqrt(VFXNextRand(a.seed));");
                sb.AppendLine($"        float3 psLocal = float3(cos(psTheta) * psR, sin(psTheta) * psR, psT * ({hExpr}));");
                if (sclSlot != null || scale != Vector3.one)
                    sb.AppendLine($"        psLocal *= ({EmitVector3Expr(sclSlot, sys, scale)});");
                if (angSlot != null || angles != Vector3.zero)
                    sb.AppendLine($"        psLocal = VFXRotateEulerDeg(psLocal, {EmitVector3Expr(angSlot, sys, angles)});");
                sb.AppendLine($"        float3 psPos = ({posExpr}) + psLocal;");
                sb.AppendLine("    " + ApplyComposition("a.position", ShapePosInSimSpace("psPos"), compPos));
                sb.AppendLine("    }");
                return;
            }

            if (v is TArcTorus || v is TTorus || v is ArcTorus || v is Torus || (v == null && shapeField == PositionShapeBase.Type.Torus))
            {
                Vector3 pos = Vector3.zero;
                Vector3 angles = Vector3.zero;
                Vector3 scale = Vector3.one;
                float majR = 1.0f, minR = 0.25f, arc = 6.2831853f;
                if (v is TArcTorus tat)
                {
                    arc = tat.arc;
                    if (tat.torus != null)
                    {
                        majR = tat.torus.majorRadius; minR = tat.torus.minorRadius;
                        if (tat.torus.transform != null) { pos = tat.torus.transform.position; angles = tat.torus.transform.angles; scale = tat.torus.transform.scale; }
                    }
                }
                else if (v is TTorus tt)
                {
                    majR = tt.majorRadius; minR = tt.minorRadius;
                    if (tt.transform != null) { pos = tt.transform.position; angles = tt.transform.angles; scale = tt.transform.scale; }
                }
                else if (v is ArcTorus at) { pos = at.center; majR = at.majorRadius; minR = at.minorRadius; arc = at.arc; }
                else if (v is Torus to) { pos = to.center; majR = to.majorRadius; minR = to.minorRadius; }
                if (scale == Vector3.zero) scale = Vector3.one;
                var posSlot = FindChildSlotByName(shapeSlot, "position") ?? FindChildSlotByName(shapeSlot, "center");
                var angSlot = FindChildSlotByName(shapeSlot, "angles");
                var sclSlot = FindChildSlotByName(shapeSlot, "scale");
                string posExpr = EmitVector3Expr(posSlot, sys, pos);
                string majExpr = EmitFloatExpr(FindChildSlotByName(shapeSlot, "majorRadius"), sys, majR);
                string minExpr = EmitFloatExpr(FindChildSlotByName(shapeSlot, "minorRadius"), sys, minR);
                string arcExpr = EmitFloatExpr(FindChildSlotByName(shapeSlot, "arc"), sys, arc);
                sb.AppendLine("    {");
                sb.AppendLine($"        float psU = VFXNextRand(a.seed) * ({arcExpr});");
                sb.AppendLine("        float psV = VFXNextRand(a.seed) * 6.2831853f;");
                sb.AppendLine(isSurface
                    ? $"        float psTube = ({minExpr});"
                    : $"        float psTube = ({minExpr}) * sqrt(VFXNextRand(a.seed));");
                sb.AppendLine($"        float psRing = ({majExpr}) + psTube * cos(psV);");
                sb.AppendLine("        float3 psLocal = float3(cos(psU) * psRing, sin(psU) * psRing, psTube * sin(psV));");
                if (sclSlot != null || scale != Vector3.one)
                    sb.AppendLine($"        psLocal *= ({EmitVector3Expr(sclSlot, sys, scale)});");
                if (angSlot != null || angles != Vector3.zero)
                    sb.AppendLine($"        psLocal = VFXRotateEulerDeg(psLocal, {EmitVector3Expr(angSlot, sys, angles)});");
                sb.AppendLine($"        float3 psPos = ({posExpr}) + psLocal;");
                sb.AppendLine("    " + ApplyComposition("a.position", ShapePosInSimSpace("psPos"), compPos));
                sb.AppendLine("    }");
                return;
            }

            // Default: Sphere / ArcSphere / TSphere / TArcSphere
            {
                Vector3 pos = Vector3.zero;
                Vector3 angles = Vector3.zero;
                Vector3 scale = Vector3.one;
                float radius = 1.0f;
                float arc = 6.2831853f;
                if (v is Sphere s) { pos = s.center; radius = s.radius; }
                else if (v is ArcSphere ars) { arc = ars.arc; if (ars.sphere != null) { pos = ars.sphere.center; radius = ars.sphere.radius; } }
                else if (v is TSphere ts)
                {
                    radius = ts.radius;
                    if (ts.transform != null) { pos = ts.transform.position; angles = ts.transform.angles; scale = ts.transform.scale; }
                }
                else if (v is TArcSphere tas)
                {
                    arc = tas.arc;
                    if (tas.sphere != null)
                    {
                        radius = tas.sphere.radius;
                        if (tas.sphere.transform != null) { pos = tas.sphere.transform.position; angles = tas.sphere.transform.angles; scale = tas.sphere.transform.scale; }
                    }
                }
                if (scale == Vector3.zero) scale = Vector3.one;
                var posSlot = FindChildSlotByName(shapeSlot, "position") ?? FindChildSlotByName(shapeSlot, "center");
                var angSlot = FindChildSlotByName(shapeSlot, "angles");
                var sclSlot = FindChildSlotByName(shapeSlot, "scale");
                string posExpr = EmitVector3Expr(posSlot, sys, pos);
                string radExpr = EmitFloatExpr(FindChildSlotByName(shapeSlot, "radius"), sys, radius);
                string arcExpr = EmitFloatExpr(FindChildSlotByName(shapeSlot, "arc"), sys, arc);
                sb.AppendLine("    {");
                sb.AppendLine($"        float u = VFXNextRand(a.seed) * ({arcExpr});");
                sb.AppendLine("        float z = VFXNextRand(a.seed) * 2.0f - 1.0f;");
                sb.AppendLine("        float r = sqrt(max(0.0f, 1.0f - z * z));");
                sb.AppendLine(isSurface
                    ? $"        float rad = ({radExpr});"
                    : $"        float rad = ({radExpr}) * pow(VFXNextRand(a.seed), 0.3333333f);");
                sb.AppendLine("        float3 psLocal = float3(r * cos(u), r * sin(u), z) * rad;");
                if (sclSlot != null || scale != Vector3.one)
                    sb.AppendLine($"        psLocal *= ({EmitVector3Expr(sclSlot, sys, scale)});");
                if (angSlot != null || angles != Vector3.zero)
                    sb.AppendLine($"        psLocal = VFXRotateEulerDeg(psLocal, {EmitVector3Expr(angSlot, sys, angles)});");
                sb.AppendLine($"        float3 psPos = ({posExpr}) + psLocal;");
                sb.AppendLine("    " + ApplyComposition("a.position", ShapePosInSimSpace("psPos"), compPos));
                sb.AppendLine("    }");
            }
        }

        private static void EmitTileWarp(StringBuilder sb, List<VFXSlot> inputs, SystemCompileInfo sys)
        {
            var volSlot = inputs != null && inputs.Count > 0 ? inputs[0] : null;
            Vector3 center = Vector3.zero;
            Vector3 size = Vector3.one;
            if (volSlot != null && VFXSlotHelpers.ResolveValue(volSlot) is AABox ab)
            {
                center = ab.center;
                size = ab.size;
            }
            string centerExpr = EmitVector3Expr(FindChildSlotByName(volSlot, "center"), sys, center);
            string sizeExpr = EmitVector3Expr(FindChildSlotByName(volSlot, "size"), sys, size);
            sb.AppendLine("    {");
            sb.AppendLine($"        float3 twCenter = {TransformPosSlotSpace(centerExpr, volSlot, sys)};");
            sb.AppendLine($"        float3 twSize = {sizeExpr};");
            sb.AppendLine("        float3 twSafe = float3(abs(twSize.x) > 1e-5f ? twSize.x : 1.0f, abs(twSize.y) > 1e-5f ? twSize.y : 1.0f, abs(twSize.z) > 1e-5f ? twSize.z : 1.0f);");
            sb.AppendLine("        float3 twRel = a.position - twCenter;");
            sb.AppendLine("        float3 twWrapped = (frac(twRel / twSafe + 0.5f) - 0.5f) * twSafe;");
            sb.AppendLine("        a.position = twCenter + float3(abs(twSize.x) > 1e-5f ? twWrapped.x : twRel.x, abs(twSize.y) > 1e-5f ? twWrapped.y : twRel.y, abs(twSize.z) > 1e-5f ? twWrapped.z : twRel.z);");
            sb.AppendLine("    }");
        }

        private static void EmitVelocityBlock(StringBuilder sb, string tname, List<VFXSlot> inputs, SystemCompileInfo sys)
        {
            if (inputs == null || inputs.Count == 0) return;
            if (tname == "VelocityDirection")
            {
                string dirExpr = TransformVecSlotSpace(EmitVector3Expr(inputs[0], sys, Vector3.up), inputs[0], sys);
                string speedExpr = inputs.Count > 1 ? EmitFloatExpr(inputs[1], sys, 1f) : VFXSlotHelpers.Fmt(1f);
                sb.AppendLine($"    {{ float3 vdir = {dirExpr}; float dl = length(vdir); a.velocity += (dl > 1e-5f ? (vdir / dl) : float3(0.0f, 1.0f, 0.0f)) * ({speedExpr}); }}");
            }
            else if (tname == "VelocitySpeed")
            {
                string speedExpr = EmitFloatExpr(inputs[0], sys, 1f);
                sb.AppendLine($"    {{ float vlen = length(a.velocity); if (vlen > 1e-5f) a.velocity = (a.velocity / vlen) * ({speedExpr}); }}");
            }
            else if (tname == "VelocityRandomize")
            {
                string minExpr = EmitFloatExpr(inputs[0], sys, 0f);
                string maxExpr = inputs.Count > 1 ? EmitFloatExpr(inputs[1], sys, 1f) : minExpr;
                sb.AppendLine("    {");
                sb.AppendLine("        float3 rdir = normalize(float3(VFXNextRand(a.seed), VFXNextRand(a.seed), VFXNextRand(a.seed)) - 0.5f + 1e-4f);");
                sb.AppendLine($"        a.velocity += rdir * lerp({minExpr}, {maxExpr}, VFXNextRand(a.seed));");
                sb.AppendLine("    }");
            }
        }

        private static void EmitAttributeFromCurve(StringBuilder sb, VFXBlock block, List<VFXSlot> inputs, SystemCompileInfo sys)
        {
            string attr = VFXSlotHelpers.GetFieldValue<string>(block, "attribute", string.Empty) ?? string.Empty;
            if (inputs == null || inputs.Count == 0) return;
            var curveSlot = inputs[0];
            if (sys.BakedGradientWordOffsets.TryGetValue(curveSlot, out int gradWordOff))
            {
                var colMode = VFXSlotHelpers.GetFieldValue(block, "ColorMode", AttributeFromCurve.ColorApplicationMode.ColorAndAlpha);
                var colComp = VFXSlotHelpers.GetFieldValue(block, "Composition", AttributeCompositionMode.Overwrite);
                var alphaComp = VFXSlotHelpers.GetFieldValue(block, "AlphaComposition", colComp);
                string colorBlendExpr = ResolveNamedBlendExpr(inputs, sys, colComp, "ColorBlend", "colorBlend", "Blend", "blend");
                string alphaBlendExpr = ResolveNamedBlendExpr(inputs, sys, alphaComp, "AlphaBlend", "alphaBlend", "Blend", "blend");
                EmitGradientSample(sb, gradWordOff, (int)colMode, colComp, alphaComp, colorBlendExpr, alphaBlendExpr);
                return;
            }
            if (!sys.BakedCurveWordOffsets.TryGetValue(curveSlot, out int wordOff))
                return;
            string lhs = MapScalarAttribute(attr);
            string rhsExpr = "cv";
            if (string.IsNullOrEmpty(lhs))
            {
                string vecLhs = MapVectorAttribute(attr);
                if (string.IsNullOrEmpty(vecLhs))
                    return;
                var ch = VFXSlotHelpers.GetFieldValue(block, "channels", VariadicChannelOptions.XYZ);
                string swizzle = ChannelSwizzle(ch, out int chanCount);
                lhs = string.IsNullOrEmpty(swizzle) ? vecLhs : $"{vecLhs}.{swizzle}";
                rhsExpr = chanCount == 1 ? "cv" : (chanCount == 2 ? "float2(cv, cv)" : "float3(cv, cv, cv)");
            }
            var comp = VFXSlotHelpers.GetFieldValue(block, "Composition", AttributeCompositionMode.Overwrite);
            string cBlend = ResolveBlendExpr(inputs, sys, comp);
            sb.AppendLine("    {");
            sb.AppendLine($"        float4 cParams = asfloat(graphValuesBuffer.Load4({wordOff * 4}u));");
            sb.AppendLine("        float tLife = saturate(a.age / max(a.lifetime, 1e-5f));");
            sb.AppendLine("        uint packed = asuint(cParams.x);");
            sb.AppendLine("        float u = tLife * f16tof32(packed & 0xFFFFu) + f16tof32(packed >> 16u);");
            sb.AppendLine("        uint cFlags = asuint(cParams.w);");
            sb.AppendLine("        uint ch = cFlags & 3u;");
            sb.AppendLine("        bool clampAfter = (cFlags & 4u) != 0u;");
            sb.AppendLine("        bool clampBefore = (cFlags & 8u) != 0u;");
            sb.AppendLine("        if (clampBefore && u < 0.0f) u = 0.0f;");
            sb.AppendLine("        if (clampAfter && u > 1.0f) u = 1.0f;");
            sb.AppendLine("        if (clampBefore || clampAfter) u = u * (127.0f / 128.0f) + (0.5f / 128.0f);");
            sb.AppendLine("        float4 s = bakedTexture.SampleLevel(samplerbakedTexture, float2(u, cParams.z), 0.0f);");
            sb.AppendLine("        float cv = (ch == 0u ? s.r : (ch == 1u ? s.g : (ch == 2u ? s.b : s.a))) * cParams.y;");
            sb.AppendLine(ApplyComposition(lhs, rhsExpr, comp, cBlend));
            sb.AppendLine("    }");
        }

        private static string ResolveNamedBlendExpr(
            List<VFXSlot> inputs,
            SystemCompileInfo sys,
            AttributeCompositionMode comp,
            params string[] candidateNames)
        {
            if (comp != AttributeCompositionMode.Blend || inputs == null || inputs.Count == 0)
                return "0.5f";
            VFXSlot blendSlot = null;
            for (int i = 0; i < candidateNames.Length && blendSlot == null; i++)
                blendSlot = VFXSlotHelpers.FindSlotByName(inputs, candidateNames[i]);
            if (blendSlot == null && inputs.Count > 1)
                blendSlot = inputs[inputs.Count - 1];
            return blendSlot != null ? EmitFloatExpr(blendSlot, sys, 0.5f) : "0.5f";
        }

        private static void EmitColorOverLife(StringBuilder sb, ColorOverLife block, List<VFXSlot> inputs, SystemCompileInfo sys)
        {
            if (inputs == null || inputs.Count == 0) return;
            var gradSlot = VFXSlotHelpers.FindSlotByName(inputs, "gradient") ?? inputs[0];
            if (gradSlot == null || !sys.BakedGradientWordOffsets.TryGetValue(gradSlot, out int wordOff))
                return;
            string colorBlendExpr = ResolveNamedBlendExpr(inputs, sys, block.ColorComposition, "ColorBlend", "colorBlend", "Blend", "blend");
            string alphaBlendExpr = ResolveNamedBlendExpr(inputs, sys, block.AlphaComposition, "AlphaBlend", "alphaBlend", "Blend", "blend");
            EmitGradientSample(sb, wordOff, (int)block.mode, block.ColorComposition, block.AlphaComposition, colorBlendExpr, alphaBlendExpr);
        }

        private static void EmitGradientSample(
            StringBuilder sb,
            int wordOff,
            int colorAppMode,
            AttributeCompositionMode colorComp,
            AttributeCompositionMode alphaComp,
            string colorBlendExpr,
            string alphaBlendExpr)
        {
            sb.AppendLine("    {");
            sb.AppendLine($"        float3 gParams = asfloat(graphValuesBuffer.Load3({wordOff * 4}u));");
            sb.AppendLine("        float tLife = saturate(a.age / max(a.lifetime, 1e-5f));");
            sb.AppendLine("        float gu = gParams.y > 0.5f ? (floor(tLife * 127.0f) + 0.5f) / 128.0f : (tLife * (127.0f / 128.0f) + (0.5f / 128.0f));");
            sb.AppendLine("        float4 gc = bakedTexture.SampleLevel(samplerbakedTexture, float2(gu, gParams.x), 0.0f);");
            sb.AppendLine("        gc.rgb *= gParams.z;");
            if ((colorAppMode & 1) != 0)
                sb.AppendLine(ApplyComposition("a.color", "gc.rgb", colorComp, colorBlendExpr));
            if ((colorAppMode & 2) != 0)
                sb.AppendLine(ApplyComposition("a.alpha", "gc.a", alphaComp, alphaBlendExpr));
            sb.AppendLine("    }");
        }

        private static void EmitKillBlock(StringBuilder sb, VFXBlock block, List<VFXSlot> inputs, SystemCompileInfo sys)
        {
            var mode = VFXSlotHelpers.GetFieldValue(block, "mode", CollisionBase.Mode.Solid);
            bool inverted = mode == CollisionBase.Mode.Inverted;
            var shapeSlot = inputs != null && inputs.Count > 0 ? inputs[0] : null;
            string tname = block.GetType().Name;
            object val = shapeSlot != null ? VFXSlotHelpers.ResolveValue(shapeSlot) : null;

            bool isBox = tname.Contains("AABox") || tname.Contains("Box") || val is AABox || val is OrientedBox;
            bool isPlane = tname.Contains("Plane") || val is Plane;
            bool isCylinder = tname.Contains("Cylinder") || val is Cylinder;
            if (block is CollisionShape)
            {
                var st = VFXSlotHelpers.GetFieldValue<CollisionShapeBase.Type>(block, "shape", CollisionShapeBase.Type.Sphere);
                isBox = st == CollisionShapeBase.Type.AABox;
                isPlane = st == CollisionShapeBase.Type.Plane;
                isCylinder = st == CollisionShapeBase.Type.Cylinder;
            }

            if (isBox)
            {
                Vector3 center = Vector3.zero;
                Vector3 size = Vector3.one;
                if (val is AABox ab) { center = ab.center; size = ab.size; }
                else if (val is OrientedBox ob) { center = ob.center; size = ob.size; }
                string cExpr = TransformPosSlotSpace(EmitVector3Expr(FindChildSlotByName(shapeSlot, "center"), sys, center), shapeSlot, sys);
                string sExpr = EmitVector3Expr(FindChildSlotByName(shapeSlot, "size"), sys, size);
                sb.AppendLine("    {");
                sb.AppendLine($"        float3 kd = abs(a.position - ({cExpr})) - abs({sExpr}) * 0.5f;");
                sb.AppendLine("        bool kInside = kd.x <= 0.0f && kd.y <= 0.0f && kd.z <= 0.0f;");
                sb.AppendLine(inverted ? "        if (!kInside) a.alive = 0u;" : "        if (kInside) a.alive = 0u;");
                sb.AppendLine("    }");
            }
            else if (isPlane)
            {
                Vector3 pos = Vector3.zero;
                Vector3 nrm = Vector3.up;
                if (val is Plane pl) { pos = pl.position; nrm = pl.normal; }
                string pExpr = TransformPosSlotSpace(EmitVector3Expr(FindChildSlotByName(shapeSlot, "position"), sys, pos), shapeSlot, sys);
                string nExpr = TransformVecSlotSpace(EmitVector3Expr(FindChildSlotByName(shapeSlot, "normal"), sys, nrm), shapeSlot, sys);
                sb.AppendLine("    {");
                sb.AppendLine($"        float kpDist = dot(a.position - ({pExpr}), normalize({nExpr} + float3(0.0f, 1e-6f, 0.0f)));");
                sb.AppendLine(inverted ? "        if (kpDist > 0.0f) a.alive = 0u;" : "        if (kpDist <= 0.0f) a.alive = 0u;");
                sb.AppendLine("    }");
            }
            else if (isCylinder)
            {
                Vector3 center = Vector3.zero;
                float radius = 1.0f;
                float height = 1.0f;
                if (val is Cylinder cy) { center = cy.center; radius = cy.radius; height = cy.height; }
                string cExpr = TransformPosSlotSpace(EmitVector3Expr(FindChildSlotByName(shapeSlot, "center"), sys, center), shapeSlot, sys);
                string rExpr = EmitFloatExpr(FindChildSlotByName(shapeSlot, "radius"), sys, radius);
                string hExpr = EmitFloatExpr(FindChildSlotByName(shapeSlot, "height"), sys, height);
                sb.AppendLine("    {");
                sb.AppendLine($"        float3 kd = a.position - ({cExpr});");
                sb.AppendLine($"        float kr = ({rExpr});");
                sb.AppendLine($"        bool kInside = dot(kd.xz, kd.xz) <= kr * kr && abs(kd.y) <= abs({hExpr}) * 0.5f;");
                sb.AppendLine(inverted ? "        if (!kInside) a.alive = 0u;" : "        if (kInside) a.alive = 0u;");
                sb.AppendLine("    }");
            }
            else
            {
                Vector3 center = Vector3.zero;
                float radius = 1.0f;
                if (val is Sphere sp) { center = sp.center; radius = sp.radius; }
                else if (val is ArcSphere asp) { center = asp.sphere.center; radius = asp.sphere.radius; }
                string cExpr = TransformPosSlotSpace(EmitVector3Expr(FindChildSlotByName(shapeSlot, "center"), sys, center), shapeSlot, sys);
                string rExpr = EmitFloatExpr(FindChildSlotByName(shapeSlot, "radius"), sys, radius);
                sb.AppendLine("    {");
                sb.AppendLine($"        float3 kd = a.position - ({cExpr});");
                sb.AppendLine($"        float kr = ({rExpr});");
                sb.AppendLine("        bool kInside = dot(kd, kd) <= kr * kr;");
                sb.AppendLine(inverted ? "        if (!kInside) a.alive = 0u;" : "        if (kInside) a.alive = 0u;");
                sb.AppendLine("    }");
            }
        }

        private static void EmitOutputAttributeBlocks(StringBuilder sb, VFXAbstractRenderedOutput output, SystemCompileInfo sys)
        {
            var outChildren = VFXSlotHelpers.GetChildren(output);
            if (outChildren == null) return;
            foreach (var ch in outChildren)
            {
                VFXSlot dynActSlot = null;
                if (ch is VFXBlock blk && !VFXSlotHelpers.IsBlockEnabled(blk, out dynActSlot))
                    continue;
                bool wrapped = TryBeginDynamicActivation(sb, dynActSlot, sys);
                if (ch is SetAttribute sa)
                    EmitSetAttribute(sb, sa, VFXSlotHelpers.GetInputSlots(sa), sys, allowSourceBuffer: false);
                else if (ch is ColorOverLife col)
                    EmitColorOverLife(sb, col, VFXSlotHelpers.GetInputSlots(col), sys);
                else if (ch != null && ch.GetType().Name == "AttributeFromCurve" && ch is VFXBlock afc)
                    EmitAttributeFromCurve(sb, afc, VFXSlotHelpers.GetInputSlots(afc), sys);
                else if (ch != null && ch.GetType().Name == "TileWarp" && ch is VFXBlock tw)
                    EmitTileWarp(sb, VFXSlotHelpers.GetInputSlots(tw), sys);
                if (wrapped)
                    sb.AppendLine("    }");
            }
        }

        private static bool TryInspectShaderGraphSurfaceColor(
            ShaderGraphVfxAsset sgAsset,
            out string colorPropRefName,
            out bool feedsRgb,
            out bool feedsAlpha)
        {
            colorPropRefName = null;
            feedsRgb = false;
            feedsAlpha = false;
            if (sgAsset == null) return false;
            string assetPath = AssetDatabase.GetAssetPath(sgAsset);
            if (string.IsNullOrEmpty(assetPath))
                return false;
            string diskPath = assetPath;
            if (!File.Exists(diskPath))
            {
                string projRoot = Path.GetDirectoryName(Application.dataPath);
                if (!string.IsNullOrEmpty(projRoot))
                {
                    string candidate = Path.Combine(projRoot, assetPath);
                    if (File.Exists(candidate))
                        diskPath = candidate;
                }
            }
            if (!File.Exists(diskPath))
                return false;

            string text;
            try { text = File.ReadAllText(diskPath); }
            catch { return false; }
            if (string.IsNullOrEmpty(text)) return false;

            // Unity .shadergraph files are sequences of top-level JSON objects separated by blank lines.
            var reverseEdges = new Dictionary<string, List<string>>(StringComparer.Ordinal);
            var propNodeToPropId = new Dictionary<string, string>(StringComparer.Ordinal);
            var colorPropIdToRefName = new Dictionary<string, string>(StringComparer.Ordinal);
            var colorPropOrder = new List<string>();
            string baseColorBlockId = null;
            string alphaBlockId = null;

            int pos = 0;
            int len = text.Length;
            while (pos < len)
            {
                int start = text.IndexOf('{', pos);
                if (start < 0) break;
                int depth = 0;
                bool inStr = false;
                bool esc = false;
                int end = -1;
                for (int i = start; i < len; i++)
                {
                    char c = text[i];
                    if (inStr)
                    {
                        if (esc) { esc = false; continue; }
                        if (c == '\\') { esc = true; continue; }
                        if (c == '"') inStr = false;
                    }
                    else
                    {
                        if (c == '"') inStr = true;
                        else if (c == '{') depth++;
                        else if (c == '}') { depth--; if (depth == 0) { end = i; break; } }
                    }
                }
                if (end < 0) break;
                string obj = text.Substring(start, end - start + 1);
                pos = end + 1;

                string mType = ExtractJsonStringField(obj, "\"m_Type\"");
                if (string.IsNullOrEmpty(mType)) continue;

                if (mType == "UnityEditor.ShaderGraph.GraphData")
                {
                    int edgesIdx = obj.IndexOf("\"m_Edges\"", StringComparison.Ordinal);
                    if (edgesIdx >= 0)
                    {
                        int arrStart = obj.IndexOf('[', edgesIdx);
                        int arrEnd = arrStart >= 0 ? FindMatchingBracket(obj, arrStart, '[', ']') : -1;
                        if (arrStart >= 0 && arrEnd > arrStart)
                        {
                            int ePos = arrStart + 1;
                            while (ePos < arrEnd)
                            {
                                int eoStart = obj.IndexOf('{', ePos);
                                if (eoStart < 0 || eoStart >= arrEnd) break;
                                int eoEnd = FindMatchingBracket(obj, eoStart, '{', '}');
                                if (eoEnd < 0 || eoEnd > arrEnd) break;
                                string edgeObj = obj.Substring(eoStart, eoEnd - eoStart + 1);
                                ePos = eoEnd + 1;

                                int outIdx = edgeObj.IndexOf("\"m_OutputSlot\"", StringComparison.Ordinal);
                                int inIdx = edgeObj.IndexOf("\"m_InputSlot\"", StringComparison.Ordinal);
                                if (outIdx >= 0 && inIdx >= 0)
                                {
                                    string outId = ExtractJsonStringField(edgeObj, "\"m_Id\"", outIdx);
                                    string inId = ExtractJsonStringField(edgeObj, "\"m_Id\"", inIdx);
                                    if (!string.IsNullOrEmpty(outId) && !string.IsNullOrEmpty(inId))
                                    {
                                        if (!reverseEdges.TryGetValue(inId, out var list))
                                        {
                                            list = new List<string>();
                                            reverseEdges[inId] = list;
                                        }
                                        list.Add(outId);
                                    }
                                }
                            }
                        }
                    }
                }
                else if (mType == "UnityEditor.ShaderGraph.BlockNode")
                {
                    string desc = ExtractJsonStringField(obj, "\"m_SerializedDescriptor\"");
                    string oid = ExtractJsonStringField(obj, "\"m_ObjectId\"");
                    if (desc == "SurfaceDescription.BaseColor") baseColorBlockId = oid;
                    else if (desc == "SurfaceDescription.Alpha") alphaBlockId = oid;
                }
                else if (mType == "UnityEditor.ShaderGraph.PropertyNode")
                {
                    string oid = ExtractJsonStringField(obj, "\"m_ObjectId\"");
                    int pIdx = obj.IndexOf("\"m_Property\"", StringComparison.Ordinal);
                    string pid = pIdx >= 0 ? ExtractJsonStringField(obj, "\"m_Id\"", pIdx) : null;
                    if (!string.IsNullOrEmpty(oid) && !string.IsNullOrEmpty(pid))
                        propNodeToPropId[oid] = pid;
                }
                else if (mType == "UnityEditor.ShaderGraph.Internal.ColorShaderProperty"
                    || mType == "UnityEditor.ShaderGraph.Internal.Vector4ShaderProperty")
                {
                    string oid = ExtractJsonStringField(obj, "\"m_ObjectId\"");
                    string ovRef = ExtractJsonStringField(obj, "\"m_OverrideReferenceName\"");
                    string defRef = ExtractJsonStringField(obj, "\"m_DefaultReferenceName\"");
                    string rname = !string.IsNullOrEmpty(ovRef) ? ovRef : defRef;
                    if (!string.IsNullOrEmpty(oid) && !string.IsNullOrEmpty(rname))
                    {
                        if (!colorPropIdToRefName.ContainsKey(oid))
                            colorPropOrder.Add(oid);
                        colorPropIdToRefName[oid] = rname;
                    }
                }
            }

            if ((string.IsNullOrEmpty(baseColorBlockId) && string.IsNullOrEmpty(alphaBlockId))
                || colorPropIdToRefName.Count == 0)
                return false;

            HashSet<string> ReachablePropIds(string rootNodeId)
            {
                var found = new HashSet<string>(StringComparer.Ordinal);
                if (string.IsNullOrEmpty(rootNodeId)) return found;
                var visited = new HashSet<string>(StringComparer.Ordinal);
                var queue = new Queue<(string id, int depth)>();
                queue.Enqueue((rootNodeId, 0));
                while (queue.Count > 0)
                {
                    var (cur, d) = queue.Dequeue();
                    if (d > 16 || !visited.Add(cur)) continue;
                    if (propNodeToPropId.TryGetValue(cur, out string pid) && colorPropIdToRefName.ContainsKey(pid))
                        found.Add(pid);
                    if (reverseEdges.TryGetValue(cur, out var preds))
                    {
                        for (int i = 0; i < preds.Count; i++)
                            queue.Enqueue((preds[i], d + 1));
                    }
                }
                return found;
            }

            var baseProps = ReachablePropIds(baseColorBlockId);
            var alphaProps = ReachablePropIds(alphaBlockId);
            if (baseProps.Count == 0 && alphaProps.Count == 0)
                return false;

            // Deterministic priority: first property in file order feeding BOTH BaseColor & Alpha,
            // then first feeding BaseColor, then first feeding Alpha.
            for (int i = 0; i < colorPropOrder.Count; i++)
            {
                string pid = colorPropOrder[i];
                if (baseProps.Contains(pid) && alphaProps.Contains(pid))
                {
                    colorPropRefName = colorPropIdToRefName[pid];
                    feedsRgb = true;
                    feedsAlpha = true;
                    return true;
                }
            }
            for (int i = 0; i < colorPropOrder.Count; i++)
            {
                string pid = colorPropOrder[i];
                if (baseProps.Contains(pid))
                {
                    colorPropRefName = colorPropIdToRefName[pid];
                    feedsRgb = true;
                    feedsAlpha = false;
                    return true;
                }
            }
            for (int i = 0; i < colorPropOrder.Count; i++)
            {
                string pid = colorPropOrder[i];
                if (alphaProps.Contains(pid))
                {
                    colorPropRefName = colorPropIdToRefName[pid];
                    feedsRgb = false;
                    feedsAlpha = true;
                    return true;
                }
            }
            return false;
        }

        private static int FindMatchingBracket(string s, int openIdx, char openCh, char closeCh)
        {
            int depth = 0;
            bool inStr = false;
            bool esc = false;
            for (int i = openIdx; i < s.Length; i++)
            {
                char c = s[i];
                if (inStr)
                {
                    if (esc) { esc = false; continue; }
                    if (c == '\\') { esc = true; continue; }
                    if (c == '"') inStr = false;
                }
                else
                {
                    if (c == '"') inStr = true;
                    else if (c == openCh) depth++;
                    else if (c == closeCh) { depth--; if (depth == 0) return i; }
                }
            }
            return -1;
        }

        private static string ExtractJsonStringField(string obj, string quotedKey, int searchFrom = 0)
        {
            int k = obj.IndexOf(quotedKey, searchFrom, StringComparison.Ordinal);
            if (k < 0) return null;
            int colon = obj.IndexOf(':', k + quotedKey.Length);
            if (colon < 0) return null;
            int p = colon + 1;
            while (p < obj.Length && (obj[p] == ' ' || obj[p] == '\t' || obj[p] == '\r' || obj[p] == '\n'))
                p++;
            if (p >= obj.Length || obj[p] != '"')
                return null;
            int q1 = p;
            int q2 = q1 + 1;
            while (q2 < obj.Length)
            {
                if (obj[q2] == '\\') { q2 += 2; continue; }
                if (obj[q2] == '"') break;
                q2++;
            }
            return q2 < obj.Length ? obj.Substring(q1 + 1, q2 - q1 - 1) : null;
        }

        private sealed class ShaderGraphPropBinding
        {
            public string RefName;
            public string Kind; // "tex2d", "color", "float", "vec4"
            public VFXSlot LinkedVfxSlot;
            public Color DefaultColor;
            public Vector4 DefaultVector;
            public float DefaultFloat;
        }

        public static string GenerateOutputShader(
            string shaderName,
            SystemCompileInfo sys,
            VFXAbstractRenderedOutput output,
            VFXTaskType taskType,
            bool isStrip,
            bool isIndirect,
            ShaderGraphVfxAsset sgAsset,
            VFXAbstractRenderedOutput.BlendMode effectiveBlendMode,
            bool castShadow,
            out Texture2D defaultMainTex,
            out Color defaultBaseColor,
            out List<(string propName, Texture tex)> extraTextures,
            out List<(string propName, Color color)> extraColors,
            out List<(string propName, Vector4 vec)> extraVectors,
            out List<(string propName, float val)> extraFloats)
        {
            defaultMainTex = null;
            defaultBaseColor = Color.white;
            extraTextures = null;
            extraColors = null;
            extraVectors = null;
            extraFloats = null;

            var outSlots = VFXSlotHelpers.GetInputSlots(output);
            VFXSlot colorSlot = null;
            VFXSlot cropSlot = null;
            float cropFactor = 0.0f;
            if (outSlots != null)
            {
                var mainTexSlot = VFXSlotHelpers.FindSlotByName(outSlots, "mainTexture")
                    ?? VFXSlotHelpers.FindSlotByName(outSlots, "_MainTex")
                    ?? VFXSlotHelpers.FindSlotByName(outSlots, "baseColorMap");
                if (mainTexSlot != null)
                    defaultMainTex = VFXSlotHelpers.ReadTexture(mainTexSlot) as Texture2D;

                colorSlot = VFXSlotHelpers.FindSlotByName(outSlots, "_BaseColor")
                    ?? VFXSlotHelpers.FindSlotByName(outSlots, "baseColor");
                if (colorSlot != null)
                {
                    var cv = VFXSlotHelpers.ReadVector4(colorSlot, Vector4.one);
                    defaultBaseColor = new Color(cv.x, cv.y, cv.z, cv.w);
                }

                cropSlot = VFXSlotHelpers.FindSlotByName(outSlots, "cropFactor");
                if (cropSlot != null)
                    cropFactor = Mathf.Clamp01(VFXSlotHelpers.ReadFloat(cropSlot, 0.0f));
            }

            // Query active SRP binder (URP vs Built-in RP) & ShaderGraph descriptor
            var rpBinder = VFXSRPLibrary.currentSRPBinder;
            bool isUrp = rpBinder != null
                && !(rpBinder is VFXBuiltInRPBinder)
                && !string.IsNullOrEmpty(rpBinder.SRPAssetTypeStr)
                && (rpBinder.SRPAssetTypeStr.IndexOf("Universal", StringComparison.OrdinalIgnoreCase) >= 0
                    || rpBinder.SRPAssetTypeStr.IndexOf("Lightweight", StringComparison.OrdinalIgnoreCase) >= 0);

            var sgProps = new List<ShaderGraphPropBinding>();
            string sgPrimaryTexProp = null;
            string sgPrimaryColorProp = null;
            VFXSlot sgPrimaryColorSlot = null;
            bool sgPrimaryColorFeedsRgb = true;
            bool sgPrimaryColorFeedsAlpha = true;
            bool baseColorFeedsRgb = true;
            bool baseColorFeedsAlpha = true;
            bool isLit = output.isLitShader || (sgAsset != null && sgAsset.lit);

            string sgGraphColorRef = null;
            bool sgGraphColorFeedsRgb = false;
            bool sgGraphColorFeedsAlpha = false;
            bool hasGraphColorInfo = sgAsset != null && TryInspectShaderGraphSurfaceColor(
                sgAsset,
                out sgGraphColorRef,
                out sgGraphColorFeedsRgb,
                out sgGraphColorFeedsAlpha);
            if (hasGraphColorInfo && string.Equals(sgGraphColorRef, "_BaseColor", StringComparison.Ordinal))
            {
                baseColorFeedsRgb = sgGraphColorFeedsRgb;
                baseColorFeedsAlpha = sgGraphColorFeedsAlpha;
            }

            if (sgAsset != null)
            {
                var compiledData = new VFXTaskCompiledData();
                rpBinder?.GetShaderGraphDescriptor(output, compiledData);

                var props = sgAsset.properties;
                if (props != null)
                {
                    var seenNames = new HashSet<string>(StringComparer.Ordinal) { "_MainTex", "_BaseColor", "_AlphaClipThreshold" };
                    for (int i = 0; i < props.Count; i++)
                    {
                        var sp = props[i] as AbstractShaderProperty;
                        if (sp == null || string.IsNullOrEmpty(sp.referenceName))
                            continue;
                        string rname = sp.referenceName;
                        var matchedSlot = outSlots != null
                            ? (VFXSlotHelpers.FindSlotByName(outSlots, rname) ?? VFXSlotHelpers.FindSlotByName(outSlots, sp.displayName))
                            : null;

                        if (sp is Texture2DShaderProperty t2p)
                        {
                            Texture tex = matchedSlot != null ? VFXSlotHelpers.ReadTexture(matchedSlot) : t2p.value?.texture;
                            if (string.Equals(rname, "_MainTex", StringComparison.Ordinal))
                            {
                                if (defaultMainTex == null && tex is Texture2D t2d)
                                    defaultMainTex = t2d;
                                sgPrimaryTexProp ??= "_MainTex";
                                continue;
                            }
                            if (seenNames.Add(rname))
                            {
                                sgProps.Add(new ShaderGraphPropBinding { RefName = rname, Kind = "tex2d", LinkedVfxSlot = matchedSlot });
                                if (tex != null)
                                {
                                    extraTextures ??= new List<(string, Texture)>();
                                    extraTextures.Add((rname, tex));
                                }
                                sgPrimaryTexProp ??= rname;
                            }
                        }
                        else if (sp is ColorShaderProperty cp)
                        {
                            Color col = cp.value;
                            if (matchedSlot != null)
                            {
                                var v = VFXSlotHelpers.ReadVector4(matchedSlot, new Vector4(col.r, col.g, col.b, col.a));
                                col = new Color(v.x, v.y, v.z, v.w);
                            }
                            if (string.Equals(rname, "_BaseColor", StringComparison.Ordinal))
                            {
                                if (colorSlot == null)
                                {
                                    defaultBaseColor = col;
                                    colorSlot = matchedSlot;
                                }
                                continue;
                            }
                            if (seenNames.Add(rname))
                            {
                                sgProps.Add(new ShaderGraphPropBinding { RefName = rname, Kind = "color", LinkedVfxSlot = matchedSlot, DefaultColor = col });
                                extraColors ??= new List<(string, Color)>();
                                extraColors.Add((rname, col));
                                if (hasGraphColorInfo && string.Equals(rname, sgGraphColorRef, StringComparison.Ordinal))
                                {
                                    sgPrimaryColorProp = rname;
                                    sgPrimaryColorSlot = matchedSlot;
                                    sgPrimaryColorFeedsRgb = sgGraphColorFeedsRgb;
                                    sgPrimaryColorFeedsAlpha = sgGraphColorFeedsAlpha;
                                }
                                else if (!hasGraphColorInfo && sgPrimaryColorProp == null)
                                {
                                    sgPrimaryColorProp = rname;
                                    sgPrimaryColorSlot = matchedSlot;
                                    sgPrimaryColorFeedsRgb = true;
                                    sgPrimaryColorFeedsAlpha = true;
                                }
                            }
                        }
                        else if (sp is Vector1ShaderProperty v1p)
                        {
                            float fv = matchedSlot != null ? VFXSlotHelpers.ReadFloat(matchedSlot, v1p.value) : v1p.value;
                            if (seenNames.Add(rname))
                            {
                                sgProps.Add(new ShaderGraphPropBinding { RefName = rname, Kind = "float", LinkedVfxSlot = matchedSlot, DefaultFloat = fv });
                                extraFloats ??= new List<(string, float)>();
                                extraFloats.Add((rname, fv));
                            }
                        }
                        else if (sp is BooleanShaderProperty bp)
                        {
                            float fv = matchedSlot != null ? VFXSlotHelpers.ReadFloat(matchedSlot, bp.value ? 1f : 0f) : (bp.value ? 1f : 0f);
                            if (seenNames.Add(rname))
                            {
                                sgProps.Add(new ShaderGraphPropBinding { RefName = rname, Kind = "float", LinkedVfxSlot = matchedSlot, DefaultFloat = fv });
                                extraFloats ??= new List<(string, float)>();
                                extraFloats.Add((rname, fv));
                            }
                        }
                        else if (sp is Vector2ShaderProperty v2p)
                        {
                            Vector2 v2 = matchedSlot != null ? VFXSlotHelpers.ReadVector2(matchedSlot, v2p.value) : v2p.value;
                            var v4 = new Vector4(v2.x, v2.y, 0f, 0f);
                            if (seenNames.Add(rname))
                            {
                                sgProps.Add(new ShaderGraphPropBinding { RefName = rname, Kind = "vec4", LinkedVfxSlot = matchedSlot, DefaultVector = v4 });
                                extraVectors ??= new List<(string, Vector4)>();
                                extraVectors.Add((rname, v4));
                            }
                        }
                        else if (sp is Vector3ShaderProperty v3p)
                        {
                            Vector3 v3 = matchedSlot != null ? VFXSlotHelpers.ReadVector3(matchedSlot, v3p.value) : v3p.value;
                            var v4 = new Vector4(v3.x, v3.y, v3.z, 0f);
                            if (seenNames.Add(rname))
                            {
                                sgProps.Add(new ShaderGraphPropBinding { RefName = rname, Kind = "vec4", LinkedVfxSlot = matchedSlot, DefaultVector = v4 });
                                extraVectors ??= new List<(string, Vector4)>();
                                extraVectors.Add((rname, v4));
                            }
                        }
                        else if (sp is Vector4ShaderProperty v4p)
                        {
                            Vector4 v4 = matchedSlot != null ? VFXSlotHelpers.ReadVector4(matchedSlot, v4p.value) : v4p.value;
                            if (string.Equals(rname, "_BaseColor", StringComparison.Ordinal))
                            {
                                if (colorSlot == null)
                                {
                                    defaultBaseColor = new Color(v4.x, v4.y, v4.z, v4.w);
                                    colorSlot = matchedSlot;
                                }
                                continue;
                            }
                            if (seenNames.Add(rname))
                            {
                                sgProps.Add(new ShaderGraphPropBinding { RefName = rname, Kind = "vec4", LinkedVfxSlot = matchedSlot, DefaultVector = v4 });
                                extraVectors ??= new List<(string, Vector4)>();
                                extraVectors.Add((rname, v4));
                                if (hasGraphColorInfo && string.Equals(rname, sgGraphColorRef, StringComparison.Ordinal))
                                {
                                    sgPrimaryColorProp = rname;
                                    sgPrimaryColorSlot = matchedSlot;
                                    sgPrimaryColorFeedsRgb = sgGraphColorFeedsRgb;
                                    sgPrimaryColorFeedsAlpha = sgGraphColorFeedsAlpha;
                                }
                            }
                        }
                    }
                }
            }

            // Check Orient block in Output context
            Orient activeOrient = null;
            Orient.Mode orientMode = Orient.Mode.FixedAxis;
            bool hasOrient = false;
            var outBlocks = VFXSlotHelpers.GetChildren(output);
            if (outBlocks != null)
            {
                foreach (var child in outBlocks)
                {
                    if (child is Orient orient && VFXSlotHelpers.IsBlockEnabled(orient, out _))
                    {
                        hasOrient = true;
                        orientMode = orient.mode;
                        activeOrient = orient;
                    }
                }
            }

            bool isOpaque = effectiveBlendMode == VFXAbstractRenderedOutput.BlendMode.Opaque;
            string queue = isOpaque ? "Geometry" : "Transparent";
            string renderType = isOpaque ? "Opaque" : "Transparent";
            string blendCmd = effectiveBlendMode switch
            {
                VFXAbstractRenderedOutput.BlendMode.Additive => "Blend SrcAlpha One",
                VFXAbstractRenderedOutput.BlendMode.Alpha => "Blend SrcAlpha OneMinusSrcAlpha",
                VFXAbstractRenderedOutput.BlendMode.AlphaPremultiplied => "Blend One OneMinusSrcAlpha",
                _ => "Blend Off",
            };
            string zWriteCmd = isOpaque ? "ZWrite On" : "ZWrite Off";
            var cullSetting = VFXSlotHelpers.GetFieldValue(output, "cullMode", VFXAbstractRenderedOutput.CullMode.Default);
            string cullCmd = cullSetting switch
            {
                VFXAbstractRenderedOutput.CullMode.Front => "Cull Front",
                VFXAbstractRenderedOutput.CullMode.Back => "Cull Back",
                _ => "Cull Off",
            };
            bool useAlphaClip = VFXSlotHelpers.GetFieldValue(output, "useAlphaClipping", false) || (sgAsset != null && sgAsset.alphaClipping);

            var sb = new StringBuilder(8192);
            sb.AppendLine($"Shader \"{shaderName}\"");
            sb.AppendLine("{");
            sb.AppendLine("    Properties");
            sb.AppendLine("    {");
            sb.AppendLine("        _MainTex (\"Main Texture\", 2D) = \"white\" {}");
            sb.AppendLine($"        _BaseColor (\"Base Color\", Color) = ({VFXSlotHelpers.Fmt(defaultBaseColor.r).TrimEnd('f')}, {VFXSlotHelpers.Fmt(defaultBaseColor.g).TrimEnd('f')}, {VFXSlotHelpers.Fmt(defaultBaseColor.b).TrimEnd('f')}, {VFXSlotHelpers.Fmt(defaultBaseColor.a).TrimEnd('f')})");
            sb.AppendLine("        _AlphaClipThreshold (\"Alpha Clip Threshold\", Float) = 0.5");
            for (int i = 0; i < sgProps.Count; i++)
            {
                var p = sgProps[i];
                if (p.Kind == "tex2d")
                    sb.AppendLine($"        {p.RefName} (\"{p.RefName}\", 2D) = \"white\" {{}}");
                else if (p.Kind == "color")
                    sb.AppendLine($"        {p.RefName} (\"{p.RefName}\", Color) = ({VFXSlotHelpers.Fmt(p.DefaultColor.r).TrimEnd('f')}, {VFXSlotHelpers.Fmt(p.DefaultColor.g).TrimEnd('f')}, {VFXSlotHelpers.Fmt(p.DefaultColor.b).TrimEnd('f')}, {VFXSlotHelpers.Fmt(p.DefaultColor.a).TrimEnd('f')})");
                else if (p.Kind == "vec4")
                    sb.AppendLine($"        {p.RefName} (\"{p.RefName}\", Vector) = ({VFXSlotHelpers.Fmt(p.DefaultVector.x).TrimEnd('f')}, {VFXSlotHelpers.Fmt(p.DefaultVector.y).TrimEnd('f')}, {VFXSlotHelpers.Fmt(p.DefaultVector.z).TrimEnd('f')}, {VFXSlotHelpers.Fmt(p.DefaultVector.w).TrimEnd('f')})");
                else
                    sb.AppendLine($"        {p.RefName} (\"{p.RefName}\", Float) = {VFXSlotHelpers.Fmt(p.DefaultFloat).TrimEnd('f')}");
            }
            sb.AppendLine("    }");
            sb.AppendLine("    SubShader");
            sb.AppendLine("    {");
            if (isUrp)
                sb.AppendLine($"        Tags {{ \"RenderPipeline\"=\"UniversalPipeline\" \"Queue\"=\"{queue}\" \"RenderType\"=\"{renderType}\" \"IgnoreProjector\"=\"True\" }}");
            else
                sb.AppendLine($"        Tags {{ \"Queue\"=\"{queue}\" \"RenderType\"=\"{renderType}\" \"IgnoreProjector\"=\"True\" }}");
            sb.AppendLine();

            string passBody = BuildOutputPassBody(
                sys,
                output,
                taskType,
                isStrip,
                isIndirect,
                isUrp,
                isLit,
                isShadowCaster: false,
                colorSlot,
                baseColorFeedsRgb,
                baseColorFeedsAlpha,
                cropSlot,
                cropFactor,
                hasOrient,
                orientMode,
                activeOrient,
                isOpaque,
                useAlphaClip,
                sgProps,
                sgPrimaryTexProp,
                sgPrimaryColorProp,
                sgPrimaryColorSlot,
                sgPrimaryColorFeedsRgb,
                sgPrimaryColorFeedsAlpha);

            if (isUrp)
            {
                // UniversalForwardOnly pass (3D URP)
                sb.AppendLine("        Pass");
                sb.AppendLine("        {");
                sb.AppendLine("            Name \"Forward\"");
                sb.AppendLine("            Tags { \"LightMode\"=\"UniversalForwardOnly\" }");
                sb.AppendLine($"            {cullCmd}");
                sb.AppendLine($"            {zWriteCmd}");
                sb.AppendLine($"            {blendCmd}");
                sb.AppendLine("            HLSLPROGRAM");
                sb.AppendLine(passBody);
                sb.AppendLine("            ENDHLSL");
                sb.AppendLine("        }");

                // Universal2D pass (2D URP Renderer2D)
                sb.AppendLine("        Pass");
                sb.AppendLine("        {");
                sb.AppendLine("            Name \"Forward2D\"");
                sb.AppendLine("            Tags { \"LightMode\"=\"Universal2D\" }");
                sb.AppendLine($"            {cullCmd}");
                sb.AppendLine($"            {zWriteCmd}");
                sb.AppendLine($"            {blendCmd}");
                sb.AppendLine("            HLSLPROGRAM");
                sb.AppendLine(passBody);
                sb.AppendLine("            ENDHLSL");
                sb.AppendLine("        }");
            }
            else
            {
                // Built-in Render Pipeline forward pass
                sb.AppendLine("        Pass");
                sb.AppendLine("        {");
                sb.AppendLine("            Name \"ForwardBase\"");
                sb.AppendLine("            Tags { \"LightMode\"=\"ForwardBase\" }");
                sb.AppendLine($"            {cullCmd}");
                sb.AppendLine($"            {zWriteCmd}");
                sb.AppendLine($"            {blendCmd}");
                sb.AppendLine("            HLSLPROGRAM");
                sb.AppendLine(passBody);
                sb.AppendLine("            ENDHLSL");
                sb.AppendLine("        }");
            }

            if (castShadow)
            {
                string shadowBody = BuildOutputPassBody(
                    sys,
                    output,
                    taskType,
                    isStrip,
                    isIndirect,
                    isUrp,
                    isLit: false,
                    isShadowCaster: true,
                    colorSlot,
                    baseColorFeedsRgb,
                    baseColorFeedsAlpha,
                    cropSlot,
                    cropFactor,
                    hasOrient,
                    orientMode,
                    activeOrient,
                    isOpaque,
                    useAlphaClip,
                    sgProps,
                    sgPrimaryTexProp,
                    sgPrimaryColorProp,
                    sgPrimaryColorSlot,
                    sgPrimaryColorFeedsRgb,
                    sgPrimaryColorFeedsAlpha);
                sb.AppendLine("        Pass");
                sb.AppendLine("        {");
                sb.AppendLine("            Name \"ShadowCaster\"");
                sb.AppendLine("            Tags { \"LightMode\"=\"ShadowCaster\" }");
                sb.AppendLine($"            {cullCmd}");
                sb.AppendLine("            ZWrite On");
                sb.AppendLine("            ZTest LEqual");
                sb.AppendLine("            ColorMask 0");
                sb.AppendLine("            HLSLPROGRAM");
                sb.AppendLine(shadowBody);
                sb.AppendLine("            ENDHLSL");
                sb.AppendLine("        }");
            }

            sb.AppendLine("    }");
            sb.AppendLine("}");
            return sb.ToString();
        }

        private static string BuildOutputPassBody(
            SystemCompileInfo sys,
            VFXAbstractRenderedOutput output,
            VFXTaskType taskType,
            bool isStrip,
            bool isIndirect,
            bool isUrp,
            bool isLit,
            bool isShadowCaster,
            VFXSlot colorSlot,
            bool baseColorFeedsRgb,
            bool baseColorFeedsAlpha,
            VFXSlot cropSlot,
            float cropFactor,
            bool hasOrient,
            Orient.Mode orientMode,
            Orient activeOrient,
            bool isOpaque,
            bool useAlphaClip,
            List<ShaderGraphPropBinding> sgProps,
            string sgPrimaryTexProp,
            string sgPrimaryColorProp,
            VFXSlot sgPrimaryColorSlot,
            bool sgPrimaryColorFeedsRgb,
            bool sgPrimaryColorFeedsAlpha)
        {
            var sb = new StringBuilder(4096);
            sb.AppendLine("            #pragma vertex Vert");
            sb.AppendLine("            #pragma fragment Frag");
            sb.AppendLine("            #pragma target 4.5");
            sb.AppendLine(sys.WorldSpace ? "            #define VFX_WORLD_SPACE 1" : "            #define VFX_LOCAL_SPACE 1");
            if (isUrp)
            {
                sb.AppendLine("            #include \"Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl\"");
                if (isLit)
                    sb.AppendLine("            #include \"Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl\"");
                sb.AppendLine("            #include \"Packages/com.unity.render-pipelines.universal/Runtime/VFXGraph/Shaders/VFXDefines.hlsl\"");
                sb.AppendLine("            #include \"Packages/com.unity.render-pipelines.universal/Runtime/VFXGraph/Shaders/VFXCommon.hlsl\"");
            }
            else
            {
                sb.AppendLine("            #include \"UnityCG.cginc\"");
                sb.AppendLine("            #ifndef TEXTURE2D");
                sb.AppendLine("            #define TEXTURE2D(tex) Texture2D tex");
                sb.AppendLine("            #define SAMPLER(s) SamplerState s");
                sb.AppendLine("            #define SAMPLE_TEXTURE2D(tex, s, uv) tex.Sample(s, uv)");
                sb.AppendLine("            #endif");
                sb.AppendLine("            float3 GetCurrentViewPosition() { return _WorldSpaceCameraPos.xyz; }");
                sb.AppendLine("            float4 TransformWorldToHClip(float3 posWS) { return mul(UNITY_MATRIX_VP, float4(posWS, 1.0f)); }");
                sb.AppendLine("            #ifdef UNITY_MATRIX_I_V");
                sb.AppendLine("            float4x4 VFXGetViewToWorldMatrix() { return UNITY_MATRIX_I_V; }");
                sb.AppendLine("            #else");
                sb.AppendLine("            float4x4 VFXGetViewToWorldMatrix() { return unity_MatrixInvV; }");
                sb.AppendLine("            #endif");
                sb.AppendLine("            float4x4 VFXGetObjectToWorldMatrix() { return unity_ObjectToWorld; }");
                sb.AppendLine("            float4x4 VFXGetWorldToObjectMatrix() { return unity_WorldToObject; }");
            }
            sb.AppendLine("            #include \"Packages/com.unity.visualeffectgraph/Shaders/VFXCommon.hlsl\"");
            sb.AppendLine("            #include \"Packages/com.unity.visualeffectgraph/Shaders/VFXCommonOutput.hlsl\"");
            if (isStrip)
                sb.AppendLine("            #include \"Packages/com.unity.visualeffectgraph/Shaders/VFXParticleStripCommon.hlsl\"");
            sb.AppendLine(CommonParticleStructHlsl);
            sb.AppendLine("            ByteAddressBuffer attributeBuffer;");
            sb.AppendLine("            ByteAddressBuffer graphValuesBuffer;");
            if (isIndirect)
                sb.AppendLine("            StructuredBuffer<uint> indirectBuffer;");
            if (isStrip)
                sb.AppendLine("            StructuredBuffer<uint> stripDataBuffer;");
            sb.AppendLine("            Texture2D bakedTexture;");
            sb.AppendLine("            SamplerState samplerbakedTexture;");
            sb.AppendLine("            TEXTURE2D(_MainTex);");
            sb.AppendLine("            SAMPLER(sampler_MainTex);");
            sb.AppendLine("            float4 _BaseColor;");
            sb.AppendLine("            float _AlphaClipThreshold;");
            if (sgProps != null)
            {
                for (int i = 0; i < sgProps.Count; i++)
                {
                    var p = sgProps[i];
                    if (p.Kind == "tex2d")
                    {
                        sb.AppendLine($"            TEXTURE2D({p.RefName});");
                        sb.AppendLine($"            SAMPLER(sampler{p.RefName});");
                    }
                    else if (p.Kind == "color" || p.Kind == "vec4")
                    {
                        sb.AppendLine($"            float4 {p.RefName};");
                    }
                    else
                    {
                        sb.AppendLine($"            float {p.RefName};");
                    }
                }
            }
            sb.AppendLine("            float4 instancingConstants;");
            sb.AppendLine("            float _InstanceIndex;");
            sb.AppendLine("            float _InstanceActiveIndex;");
            sb.AppendLine("            float4 cameraXRSettings;");
            sb.AppendLine();
            sb.AppendLine("            struct Attributes");
            sb.AppendLine("            {");
            if (taskType == VFXTaskType.ParticleMeshOutput)
            {
                sb.AppendLine("                float3 positionOS : POSITION;");
                sb.AppendLine("                float3 normalOS : NORMAL;");
                sb.AppendLine("                float2 uv : TEXCOORD0;");
            }
            sb.AppendLine("                uint vertexID : SV_VertexID;");
            sb.AppendLine("                uint instanceID : SV_InstanceID;");
            sb.AppendLine("            };");
            sb.AppendLine();
            sb.AppendLine("            struct Varyings");
            sb.AppendLine("            {");
            sb.AppendLine("                float4 positionCS : SV_POSITION;");
            sb.AppendLine("                float2 uv : TEXCOORD0;");
            sb.AppendLine("                float4 color : COLOR;");
            if (isLit)
                sb.AppendLine("                float3 normalWS : TEXCOORD1;");
            sb.AppendLine("            };");
            sb.AppendLine();
            sb.AppendLine("            Varyings Vert(Attributes input)");
            sb.AppendLine("            {");
            sb.AppendLine("                Varyings o = (Varyings)0;");

            string rawBaseColor = TryGetSlotBinding(colorSlot, sys, out _)
                ? EmitVector4Expr(colorSlot, sys, Vector4.one)
                : "_BaseColor";
            string baseColorExpr;
            if (baseColorFeedsRgb && baseColorFeedsAlpha)
                baseColorExpr = rawBaseColor;
            else if (baseColorFeedsRgb)
                baseColorExpr = $"float4(({rawBaseColor}).rgb, 1.0f)";
            else if (baseColorFeedsAlpha)
                baseColorExpr = $"float4(1.0f, 1.0f, 1.0f, ({rawBaseColor}).a)";
            else
                baseColorExpr = "float4(1.0f, 1.0f, 1.0f, 1.0f)";

            if (!string.IsNullOrEmpty(sgPrimaryColorProp))
            {
                string sgColorExpr = TryGetSlotBinding(sgPrimaryColorSlot, sys, out _)
                    ? EmitVector4Expr(sgPrimaryColorSlot, sys, Vector4.one)
                    : sgPrimaryColorProp;
                if (sgPrimaryColorFeedsRgb && sgPrimaryColorFeedsAlpha)
                    baseColorExpr = $"({baseColorExpr} * {sgColorExpr})";
                else if (sgPrimaryColorFeedsRgb)
                    baseColorExpr = $"({baseColorExpr} * float4(({sgColorExpr}).rgb, 1.0f))";
                else if (sgPrimaryColorFeedsAlpha)
                    baseColorExpr = $"({baseColorExpr} * float4(1.0f, 1.0f, 1.0f, ({sgColorExpr}).a))";
            }

            if (isStrip)
            {
                uint pps = Math.Max(2u, sys.ParticlePerStripCount);
                uint segsPerStrip = pps - 1u;
                sb.AppendLine("                uint segIdx = (input.vertexID >> 2u) + input.instanceID * 2048u;");
                sb.AppendLine($"                uint stripIdx = segIdx / {segsPerStrip}u;");
                sb.AppendLine($"                uint relIdx = segIdx % {segsPerStrip}u;");
                sb.AppendLine($"                StripData sdata = GetStripDataFromStripIndex(stripIdx, {pps}u, stripDataBuffer);");
                sb.AppendLine("                if (sdata.aliveCount < 2u || relIdx + 1u >= sdata.aliveCount) { o.positionCS = float4(0.0f, 0.0f, 0.0f, 0.0f); return o; }");
                sb.AppendLine($"                uint idx0 = GetParticleIndex(relIdx, sdata, {pps}u);");
                sb.AppendLine($"                uint idx1 = GetParticleIndex(relIdx + 1u, sdata, {pps}u);");
                sb.AppendLine("                VFXParticleAttrs a0 = LoadParticleAttrs(attributeBuffer, idx0);");
                sb.AppendLine("                VFXParticleAttrs a1 = LoadParticleAttrs(attributeBuffer, idx1);");
                sb.AppendLine("                if (a0.alive == 0u || a1.alive == 0u) { o.positionCS = float4(0.0f, 0.0f, 0.0f, 0.0f); return o; }");
                sb.AppendLine("                uint corner = input.vertexID & 3u;");
                sb.AppendLine("                bool isNext = (corner & 2u) != 0u;");
                sb.AppendLine("                float sideSign = (corner & 1u) != 0u ? 0.5f : -0.5f;");
                sb.AppendLine("                VFXParticleAttrs a = isNext ? a1 : a0;");
                EmitOutputAttributeBlocks(sb, output, sys);
                sb.AppendLine("                float3 p0WS = TransformPositionVFXToWorld(a0.position);");
                sb.AppendLine("                float3 p1WS = TransformPositionVFXToWorld(a1.position);");
                sb.AppendLine("                float3 tangent = p1WS - p0WS;");
                sb.AppendLine("                float tLen = length(tangent);");
                sb.AppendLine("                tangent = tLen > 1e-5f ? (tangent / tLen) : float3(1.0f, 0.0f, 0.0f);");
                sb.AppendLine("                float3 curWS = isNext ? p1WS : p0WS;");
                sb.AppendLine("                float3 toCam = normalize(GetCurrentViewPosition() - curWS);");
                sb.AppendLine("                float3 side = cross(tangent, toCam);");
                sb.AppendLine("                float sLen = length(side);");
                sb.AppendLine("                side = sLen > 1e-5f ? (side / sLen) : float3(0.0f, 1.0f, 0.0f);");
                sb.AppendLine("                float3 worldPos = curWS + side * (sideSign * a.size * a.scale.y);");
                sb.AppendLine("                o.positionCS = TransformWorldToHClip(worldPos);");
                sb.AppendLine($"                float uCoord = ((float)relIdx + (isNext ? 1.0f : 0.0f)) / max((float)(sdata.aliveCount - 1u), 1.0f);");
                sb.AppendLine("                o.uv = float2(uCoord, (corner & 1u) != 0u ? 1.0f : 0.0f);");
                sb.AppendLine($"                o.color = float4(a.color, a.alpha) * {baseColorExpr};");
                if (isLit)
                    sb.AppendLine("                o.normalWS = toCam;");
                sb.AppendLine("                return o;");
            }
            else
            {
                // Particle index decode matching VFXPrimitive.cs!
                if (taskType == VFXTaskType.ParticleMeshOutput)
                    sb.AppendLine("                uint id = input.instanceID;");
                else if (taskType == VFXTaskType.ParticleOctagonOutput || taskType == VFXTaskType.ParticleHexahedronOutput)
                    sb.AppendLine("                uint id = (input.vertexID >> 3u) + input.instanceID * 1024u;");
                else if (taskType == VFXTaskType.ParticleTriangleOutput)
                    sb.AppendLine("                uint id = input.vertexID / 3u;");
                else if (taskType == VFXTaskType.ParticlePointOutput)
                    sb.AppendLine("                uint id = input.vertexID;");
                else if (taskType == VFXTaskType.ParticleLineOutput)
                    sb.AppendLine("                uint id = input.vertexID >> 1u;");
                else
                    sb.AppendLine("                uint id = (input.vertexID >> 2u) + input.instanceID * 2048u;");

                if (isIndirect)
                {
                    sb.AppendLine("                uint count = indirectBuffer[0u];");
                    sb.AppendLine("                if (id >= count) { o.positionCS = float4(0.0f, 0.0f, 0.0f, 0.0f); return o; }");
                    sb.AppendLine("                uint index = indirectBuffer[id + 1u];");
                }
                else
                {
                    sb.AppendLine("                uint index = id;");
                }

                sb.AppendLine($"                if (index >= {sys.Capacity}u) {{ o.positionCS = float4(0.0f, 0.0f, 0.0f, 0.0f); return o; }}");
                sb.AppendLine("                VFXParticleAttrs a = LoadParticleAttrs(attributeBuffer, index);");
                sb.AppendLine("                if (a.alive == 0u) { o.positionCS = float4(0.0f, 0.0f, 0.0f, 0.0f); return o; }");

                // Apply output context attribute blocks (SetAttribute, AttributeFromCurve, ColorOverLife)
                EmitOutputAttributeBlocks(sb, output, sys);

                // Orientation basis
                if (hasOrient && (orientMode == Orient.Mode.FaceCameraPlane || orientMode == Orient.Mode.FaceCameraPosition))
                {
                    sb.AppendLine("                float4x4 v2w = VFXGetViewToWorldMatrix();");
                    sb.AppendLine("                float3 axisX = TransformDirectionWorldToVFX(v2w._m00_m10_m20);");
                    sb.AppendLine("                float3 axisY = TransformDirectionWorldToVFX(v2w._m01_m11_m21);");
                    sb.AppendLine("                float3 axisZ = TransformDirectionWorldToVFX(-v2w._m02_m12_m22);");
                }
                else if (hasOrient && orientMode == Orient.Mode.AlongVelocity)
                {
                    sb.AppendLine("                float3 velDir = length(a.velocity) > 1e-5f ? normalize(a.velocity) : float3(0.0f, 1.0f, 0.0f);");
                    sb.AppendLine("                float3 axisY = velDir;");
                    sb.AppendLine("                float3 camDir = normalize(TransformPositionWorldToVFX(GetCurrentViewPosition()) - a.position);");
                    sb.AppendLine("                float3 axisX = normalize(cross(axisY, camDir) + float3(1e-5f, 0.0f, 0.0f));");
                    sb.AppendLine("                float3 axisZ = cross(axisX, axisY);");
                }
                else if (hasOrient && (orientMode == Orient.Mode.FixedAxis || orientMode == Orient.Mode.Advanced) && activeOrient != null)
                {
                    var oSlots = VFXSlotHelpers.GetInputSlots(activeOrient);
                    var upSlot = VFXSlotHelpers.FindSlotByName(oSlots, "Up");
                    var sxSlot = VFXSlotHelpers.FindSlotByName(oSlots, "AxisX");
                    var sySlot = VFXSlotHelpers.FindSlotByName(oSlots, "AxisY");
                    var szSlot = VFXSlotHelpers.FindSlotByName(oSlots, "AxisZ");
                    if (upSlot != null)
                    {
                        sb.AppendLine($"                float3 rawUp = {TransformVecSlotSpace(EmitVector3Expr(upSlot, sys, Vector3.up), upSlot, sys)};");
                        sb.AppendLine("                float3 axisY = length(rawUp) > 1e-5f ? normalize(rawUp) : float3(0.0f, 1.0f, 0.0f);");
                        sb.AppendLine("                float3 toCam = TransformPositionWorldToVFX(GetCurrentViewPosition()) - a.position;");
                        sb.AppendLine("                float3 camDir = length(toCam) > 1e-5f ? normalize(toCam) : float3(0.0f, 0.0f, -1.0f);");
                        sb.AppendLine("                float3 axisX_raw = cross(camDir, axisY);");
                        sb.AppendLine("                float3 axisX = length(axisX_raw) > 1e-5f ? normalize(axisX_raw) : normalize(cross(abs(axisY.x) < 0.9f ? float3(1.0f, 0.0f, 0.0f) : float3(0.0f, 0.0f, 1.0f), axisY));");
                        sb.AppendLine("                float3 axisZ = cross(axisX, axisY);");
                    }
                    else
                    {
                        Orient.AxesPair pair;
                        bool pairResolved = false;
                        var declaredPair = activeOrient.axes;
                        if ((declaredPair == Orient.AxesPair.XY || declaredPair == Orient.AxesPair.YX) && sxSlot != null && sySlot != null)
                        {
                            pair = declaredPair;
                            pairResolved = true;
                        }
                        else if ((declaredPair == Orient.AxesPair.XZ || declaredPair == Orient.AxesPair.ZX) && sxSlot != null && szSlot != null)
                        {
                            pair = declaredPair;
                            pairResolved = true;
                        }
                        else if ((declaredPair == Orient.AxesPair.YZ || declaredPair == Orient.AxesPair.ZY) && sySlot != null && szSlot != null)
                        {
                            pair = declaredPair;
                            pairResolved = true;
                        }
                        else if (sxSlot != null && sySlot != null)
                        {
                            pair = oSlots != null && oSlots.IndexOf(sySlot) < oSlots.IndexOf(sxSlot) ? Orient.AxesPair.YX : Orient.AxesPair.XY;
                            pairResolved = true;
                        }
                        else if (sxSlot != null && szSlot != null)
                        {
                            pair = oSlots != null && oSlots.IndexOf(szSlot) < oSlots.IndexOf(sxSlot) ? Orient.AxesPair.ZX : Orient.AxesPair.XZ;
                            pairResolved = true;
                        }
                        else if (sySlot != null && szSlot != null)
                        {
                            pair = oSlots != null && oSlots.IndexOf(szSlot) < oSlots.IndexOf(sySlot) ? Orient.AxesPair.ZY : Orient.AxesPair.YZ;
                            pairResolved = true;
                        }
                        else
                        {
                            pair = Orient.AxesPair.XY;
                        }

                        if (!pairResolved)
                        {
                            sb.AppendLine("                float3 axisX = a.axisX;");
                            sb.AppendLine("                float3 axisY = a.axisY;");
                            sb.AppendLine("                float3 axisZ = cross(axisX, axisY);");
                        }
                        else if (pair == Orient.AxesPair.XY)
                        {
                            sb.AppendLine($"                float3 rawX = {TransformVecSlotSpace(EmitVector3Expr(sxSlot, sys, Vector3.right), sxSlot, sys)};");
                            sb.AppendLine($"                float3 rawY = {TransformVecSlotSpace(EmitVector3Expr(sySlot, sys, Vector3.up), sySlot, sys)};");
                            sb.AppendLine("                float3 axisX = length(rawX) > 1e-5f ? normalize(rawX) : float3(1.0f, 0.0f, 0.0f);");
                            sb.AppendLine("                float3 axisZ_raw = cross(axisX, rawY);");
                            sb.AppendLine("                float3 axisZ = length(axisZ_raw) > 1e-5f ? normalize(axisZ_raw) : normalize(cross(axisX, abs(axisX.y) < 0.9f ? float3(0.0f, 1.0f, 0.0f) : float3(0.0f, 0.0f, 1.0f)));");
                            sb.AppendLine("                float3 axisY = cross(axisZ, axisX);");
                        }
                        else if (pair == Orient.AxesPair.YX)
                        {
                            sb.AppendLine($"                float3 rawY = {TransformVecSlotSpace(EmitVector3Expr(sySlot, sys, Vector3.up), sySlot, sys)};");
                            sb.AppendLine($"                float3 rawX = {TransformVecSlotSpace(EmitVector3Expr(sxSlot, sys, Vector3.right), sxSlot, sys)};");
                            sb.AppendLine("                float3 axisY = length(rawY) > 1e-5f ? normalize(rawY) : float3(0.0f, 1.0f, 0.0f);");
                            sb.AppendLine("                float3 axisZ_raw = cross(rawX, axisY);");
                            sb.AppendLine("                float3 axisZ = length(axisZ_raw) > 1e-5f ? normalize(axisZ_raw) : normalize(cross(abs(axisY.x) < 0.9f ? float3(1.0f, 0.0f, 0.0f) : float3(0.0f, 0.0f, 1.0f), axisY));");
                            sb.AppendLine("                float3 axisX = cross(axisY, axisZ);");
                        }
                        else if (pair == Orient.AxesPair.XZ)
                        {
                            sb.AppendLine($"                float3 rawX = {TransformVecSlotSpace(EmitVector3Expr(sxSlot, sys, Vector3.right), sxSlot, sys)};");
                            sb.AppendLine($"                float3 rawZ = {TransformVecSlotSpace(EmitVector3Expr(szSlot, sys, Vector3.forward), szSlot, sys)};");
                            sb.AppendLine("                float3 axisX = length(rawX) > 1e-5f ? normalize(rawX) : float3(1.0f, 0.0f, 0.0f);");
                            sb.AppendLine("                float3 axisY_raw = cross(rawZ, axisX);");
                            sb.AppendLine("                float3 axisY = length(axisY_raw) > 1e-5f ? normalize(axisY_raw) : normalize(cross(abs(axisX.z) < 0.9f ? float3(0.0f, 0.0f, 1.0f) : float3(0.0f, 1.0f, 0.0f), axisX));");
                            sb.AppendLine("                float3 axisZ = cross(axisX, axisY);");
                        }
                        else if (pair == Orient.AxesPair.ZX)
                        {
                            sb.AppendLine($"                float3 rawZ = {TransformVecSlotSpace(EmitVector3Expr(szSlot, sys, Vector3.forward), szSlot, sys)};");
                            sb.AppendLine($"                float3 rawX = {TransformVecSlotSpace(EmitVector3Expr(sxSlot, sys, Vector3.right), sxSlot, sys)};");
                            sb.AppendLine("                float3 axisZ = length(rawZ) > 1e-5f ? normalize(rawZ) : float3(0.0f, 0.0f, 1.0f);");
                            sb.AppendLine("                float3 axisY_raw = cross(axisZ, rawX);");
                            sb.AppendLine("                float3 axisY = length(axisY_raw) > 1e-5f ? normalize(axisY_raw) : normalize(cross(axisZ, abs(axisZ.x) < 0.9f ? float3(1.0f, 0.0f, 0.0f) : float3(0.0f, 1.0f, 0.0f)));");
                            sb.AppendLine("                float3 axisX = cross(axisY, axisZ);");
                        }
                        else if (pair == Orient.AxesPair.YZ)
                        {
                            sb.AppendLine($"                float3 rawY = {TransformVecSlotSpace(EmitVector3Expr(sySlot, sys, Vector3.up), sySlot, sys)};");
                            sb.AppendLine($"                float3 rawZ = {TransformVecSlotSpace(EmitVector3Expr(szSlot, sys, Vector3.forward), szSlot, sys)};");
                            sb.AppendLine("                float3 axisY = length(rawY) > 1e-5f ? normalize(rawY) : float3(0.0f, 1.0f, 0.0f);");
                            sb.AppendLine("                float3 axisX_raw = cross(axisY, rawZ);");
                            sb.AppendLine("                float3 axisX = length(axisX_raw) > 1e-5f ? normalize(axisX_raw) : normalize(cross(axisY, abs(axisY.z) < 0.9f ? float3(0.0f, 0.0f, 1.0f) : float3(1.0f, 0.0f, 0.0f)));");
                            sb.AppendLine("                float3 axisZ = cross(axisX, axisY);");
                        }
                        else // Orient.AxesPair.ZY
                        {
                            sb.AppendLine($"                float3 rawZ = {TransformVecSlotSpace(EmitVector3Expr(szSlot, sys, Vector3.forward), szSlot, sys)};");
                            sb.AppendLine($"                float3 rawY = {TransformVecSlotSpace(EmitVector3Expr(sySlot, sys, Vector3.up), sySlot, sys)};");
                            sb.AppendLine("                float3 axisZ = length(rawZ) > 1e-5f ? normalize(rawZ) : float3(0.0f, 0.0f, 1.0f);");
                            sb.AppendLine("                float3 axisX_raw = cross(rawY, axisZ);");
                            sb.AppendLine("                float3 axisX = length(axisX_raw) > 1e-5f ? normalize(axisX_raw) : normalize(cross(abs(axisZ.y) < 0.9f ? float3(0.0f, 1.0f, 0.0f) : float3(1.0f, 0.0f, 0.0f), axisZ));");
                            sb.AppendLine("                float3 axisY = cross(axisZ, axisX);");
                        }
                    }
                }
                else
                {
                    sb.AppendLine("                float3 axisX = a.axisX;");
                    sb.AppendLine("                float3 axisY = a.axisY;");
                    sb.AppendLine("                float3 axisZ = cross(axisX, axisY);");
                }

                if (taskType == VFXTaskType.ParticleMeshOutput)
                {
                    sb.AppendLine("                float3 localPos = input.positionOS;");
                    sb.AppendLine("                o.uv = input.uv;");
                }
                else if (taskType == VFXTaskType.ParticleHexahedronOutput)
                {
                    sb.AppendLine("                float3 localPos = VFXGetHexahedronVertexPosition(input.vertexID);");
                    sb.AppendLine("                o.uv = localPos.xy + 0.5f;");
                }
                else if (taskType == VFXTaskType.ParticleOctagonOutput)
                {
                    string cropExpr = TryGetSlotBinding(cropSlot, sys, out _)
                        ? $"saturate({EmitFloatExpr(cropSlot, sys, cropFactor)})"
                        : VFXSlotHelpers.Fmt(cropFactor);
                    sb.AppendLine($"                float2 p2 = VFXGetOctagonVertexPosition(input.vertexID, {cropExpr});");
                    sb.AppendLine("                float3 localPos = float3(p2.x, p2.y, 0.0f);");
                    sb.AppendLine("                o.uv = p2 + 0.5f;");
                }
                else if (taskType == VFXTaskType.ParticleTriangleOutput)
                {
                    sb.AppendLine("                float2 p2 = VFXGetTriangleVertexPosition(input.vertexID);");
                    sb.AppendLine("                float3 localPos = float3(p2.x, p2.y, 0.0f);");
                    sb.AppendLine("                o.uv = p2 + 0.5f;");
                }
                else if (taskType == VFXTaskType.ParticlePointOutput)
                {
                    sb.AppendLine("                float3 localPos = float3(0.0f, 0.0f, 0.0f);");
                    sb.AppendLine("                o.uv = float2(0.5f, 0.5f);");
                }
                else if (taskType == VFXTaskType.ParticleLineOutput)
                {
                    sb.AppendLine("                float3 localPos = (input.vertexID & 1u) != 0u ? float3(0.0f, 1.0f, 0.0f) : float3(0.0f, 0.0f, 0.0f);");
                    sb.AppendLine("                o.uv = float2(0.5f, (input.vertexID & 1u) != 0u ? 1.0f : 0.0f);");
                }
                else
                {
                    sb.AppendLine("                float2 p2 = VFXGetQuadVertexPosition(input.vertexID);");
                    sb.AppendLine("                float3 localPos = float3(p2.x, p2.y, 0.0f);");
                    sb.AppendLine("                o.uv = p2 + 0.5f;");
                }

                var uvMode = VFXSlotHelpers.GetFieldValue(output, "uvMode", VFXAbstractParticleOutput.UVMode.Default);
                if (uvMode == VFXAbstractParticleOutput.UVMode.Flipbook
                    || uvMode == VFXAbstractParticleOutput.UVMode.FlipbookBlend
                    || uvMode == VFXAbstractParticleOutput.UVMode.FlipbookMotionBlend)
                {
                    var fbSlot = VFXSlotHelpers.FindSlotByName(VFXSlotHelpers.GetInputSlots(output), "flipBookSize");
                    if (fbSlot != null)
                    {
                        string fbExpr = EmitVector2Expr(fbSlot, sys, Vector2.one);
                        sb.AppendLine($"                o.uv = VFXGetFlipbookUV(o.uv, a.texIndex, {fbExpr});");
                    }
                }

                sb.AppendLine("                float4x4 elemToVfx = GetElementToVFXMatrix(axisX, axisY, axisZ, a.angle, a.pivot, a.size * a.scale, a.position);");
                sb.AppendLine("                float3 vfxPos = mul(elemToVfx, float4(localPos, 1.0f)).xyz;");
                sb.AppendLine("                float3 worldPos = TransformPositionVFXToWorld(vfxPos);");
                sb.AppendLine("                o.positionCS = TransformWorldToHClip(worldPos);");
                sb.AppendLine($"                o.color = float4(a.color, a.alpha) * {baseColorExpr};");
                if (isLit)
                {
                    sb.AppendLine("                float3 elemScale = max(abs(a.size * a.scale), float3(1e-5f, 1e-5f, 1e-5f));");
                    if (taskType == VFXTaskType.ParticleMeshOutput)
                        sb.AppendLine("                float3 normalVFX = mul((float3x3)elemToVfx, input.normalOS / (elemScale * elemScale));");
                    else if (taskType == VFXTaskType.ParticleHexahedronOutput)
                        sb.AppendLine("                float3 normalVFX = mul((float3x3)elemToVfx, normalize(localPos) / (elemScale * elemScale));");
                    else
                        sb.AppendLine("                float3 normalVFX = mul((float3x3)elemToVfx, float3(0.0f, 0.0f, 1.0f) / (elemScale * elemScale));");
                    sb.AppendLine("                #if defined(VFX_LOCAL_SPACE)");
                    sb.AppendLine("                float3 nWS_raw = mul(normalVFX, (float3x3)VFXGetWorldToObjectMatrix());");
                    sb.AppendLine("                #else");
                    sb.AppendLine("                float3 nWS_raw = normalVFX;");
                    sb.AppendLine("                #endif");
                    sb.AppendLine("                float nWS_len = length(nWS_raw);");
                    sb.AppendLine("                o.normalWS = nWS_len > 1e-5f ? (nWS_raw / nWS_len) : float3(0.0f, 1.0f, 0.0f);");
                }
                sb.AppendLine("                return o;");
            }

            sb.AppendLine("            }");
            sb.AppendLine();
            sb.AppendLine("            half4 Frag(Varyings i) : SV_Target");
            sb.AppendLine("            {");
            if (isShadowCaster)
            {
                if (useAlphaClip)
                {
                    sb.AppendLine("                half4 texCol = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv);");
                    if (!string.IsNullOrEmpty(sgPrimaryTexProp) && !string.Equals(sgPrimaryTexProp, "_MainTex", StringComparison.Ordinal))
                        sb.AppendLine($"                texCol *= SAMPLE_TEXTURE2D({sgPrimaryTexProp}, sampler{sgPrimaryTexProp}, i.uv);");
                    sb.AppendLine("                half alpha = (half)i.color.a * texCol.a;");
                    sb.AppendLine("                clip(alpha - (half)_AlphaClipThreshold);");
                }
                sb.AppendLine("                return half4(0.0h, 0.0h, 0.0h, 0.0h);");
                sb.AppendLine("            }");
                return sb.ToString();
            }
            sb.AppendLine("                half4 texCol = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv);");
            if (!string.IsNullOrEmpty(sgPrimaryTexProp) && !string.Equals(sgPrimaryTexProp, "_MainTex", StringComparison.Ordinal))
                sb.AppendLine($"                texCol *= SAMPLE_TEXTURE2D({sgPrimaryTexProp}, sampler{sgPrimaryTexProp}, i.uv);");
            sb.AppendLine("                half4 col = (half4)i.color * texCol;");
            if (isLit)
            {
                sb.AppendLine("                float3 nWS = normalize(i.normalWS);");
                if (isUrp)
                {
                    sb.AppendLine("                Light mainLight = GetMainLight();");
                    sb.AppendLine("                half ndotl = saturate((half)dot(nWS, mainLight.direction));");
                    sb.AppendLine("                half3 litRgb = (half3)mainLight.color * ndotl + half3(0.25h, 0.25h, 0.25h);");
                }
                else
                {
                    sb.AppendLine("                half ndotl = saturate((half)dot(nWS, normalize(_WorldSpaceLightPos0.xyz)));");
                    sb.AppendLine("                half3 litRgb = half3(ndotl, ndotl, ndotl) + half3(0.25h, 0.25h, 0.25h);");
                }
                sb.AppendLine("                col.rgb *= litRgb;");
            }
            if (useAlphaClip)
                sb.AppendLine("                clip(col.a - (half)_AlphaClipThreshold);");
            if (isOpaque)
                sb.AppendLine("                col.a = 1.0h;");
            sb.AppendLine("                return col;");
            sb.AppendLine("            }");
            return sb.ToString();
        }
    }
}
