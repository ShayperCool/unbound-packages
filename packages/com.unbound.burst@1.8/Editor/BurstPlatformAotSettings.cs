// Copyright (c) Unbound Contributors. Licensed under the MIT License.

using System;
using UnityEngine;

namespace Unity.Burst.Editor
{
    internal enum DebugDataKind
    {
        Full = 0,
        LineOnly = 1
    }

    internal enum AvailX86Targets
    {
        SSE2 = 0,
        SSE4 = 1
    }

    internal enum AvailX64Targets
    {
        SSE2 = 0,
        SSE4 = 1,
        AVX = 2,
        AVX2 = 3
    }

    [Flags]
    internal enum BitsetX86Targets
    {
        None = 0,
        SSE2 = 1 << 0,
        SSE4 = 1 << 1
    }

    [Flags]
    internal enum BitsetX64Targets
    {
        None = 0,
        SSE2 = 1 << 0,
        SSE4 = 1 << 1,
        AVX = 1 << 2,
        AVX2 = 1 << 3
    }

    [Flags]
    internal enum BitsetArm64Targets
    {
        None = 0,
        ARMV8A_AARCH64 = 1 << 0,
        ARMV8A_AARCH64_HALFFP = 1 << 1,
        ARMV9A = 1 << 2
    }

    internal enum StackProtector
    {
        Off = 0,
        On = 1
    }

    [Serializable]
    internal sealed class BurstPlatformAotSettings
    {
        [SerializeField] internal int Version;
        [SerializeField] internal bool EnableBurstCompilation;
        [SerializeField] internal bool EnableOptimisations;
        [SerializeField] internal bool EnableSafetyChecks;
        [SerializeField] internal bool EnableDebugInAllBuilds;
        [SerializeField] internal DebugDataKind DebugDataKind;
        [SerializeField] internal bool UsePlatformSDKLinker;
        [SerializeField] internal bool EnableArmv9SecurityFeatures;
        [SerializeField] internal AvailX86Targets CpuMinTargetX32;
        [SerializeField] internal AvailX86Targets CpuMaxTargetX32;
        [SerializeField] internal AvailX64Targets CpuMinTargetX64;
        [SerializeField] internal AvailX64Targets CpuMaxTargetX64;
        [SerializeField] internal BitsetX86Targets CpuTargetsX32;
        [SerializeField] internal BitsetX64Targets CpuTargetsX64;
        [SerializeField] internal BitsetArm64Targets CpuTargetsArm64;
        [SerializeField] internal OptimizeFor OptimizeFor;
        [SerializeField] internal FloatMode FloatMode;
        [SerializeField] internal string DisabledWarnings;
        [SerializeField] internal StackProtector StackProtector;
        [SerializeField] internal uint StackProtectorBufferSize;
    }

    [Serializable]
    internal sealed class BurstPlatformLegacySettings
    {
        [SerializeField] internal bool DisableOptimisations;
        [SerializeField] internal bool DisableSafetyChecks;
        [SerializeField] internal bool DisableBurstCompilation;
    }
}
