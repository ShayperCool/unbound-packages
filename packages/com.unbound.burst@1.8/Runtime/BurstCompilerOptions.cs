// Copyright (c) Unbound Contributors. Licensed under the MIT License.

using System;
using Unity.Burst.LowLevel;

namespace Unity.Burst
{
    public sealed class BurstCompilerOptions
    {
        private bool _enableBurstCompilation;
        private bool _enableBurstCompileSynchronously;
        private bool _enableBurstSafetyChecks;
        private bool _forceEnableBurstSafetyChecks;
        private bool _enableBurstDebug;
        private bool _disableOptimizations;
        private bool _enableFastMath;

        internal BurstCompilerOptions()
        {
            string disableEnv = Environment.GetEnvironmentVariable("UNITY_BURST_DISABLE_COMPILATION");
            _enableBurstCompilation = !string.Equals(disableEnv, "1", StringComparison.Ordinal);
        }

        public bool IsEnabled => _enableBurstCompilation && BurstCompilerService.IsInitialized;

        public bool EnableBurstCompilation
        {
            get => _enableBurstCompilation;
            set => _enableBurstCompilation = value;
        }

        public bool EnableBurstCompileSynchronously
        {
            get => _enableBurstCompileSynchronously;
            set => _enableBurstCompileSynchronously = value;
        }

        public bool EnableBurstSafetyChecks
        {
            get => _enableBurstSafetyChecks;
            set => _enableBurstSafetyChecks = value;
        }

        public bool ForceEnableBurstSafetyChecks
        {
            get => _forceEnableBurstSafetyChecks;
            set => _forceEnableBurstSafetyChecks = value;
        }

        public bool EnableBurstDebug
        {
            get => _enableBurstDebug;
            set => _enableBurstDebug = value;
        }

        [Obsolete("This property is no longer used and will be removed in a future major release")]
        public bool DisableOptimizations
        {
            get => _disableOptimizations;
            set => _disableOptimizations = value;
        }

        [Obsolete("This property is no longer used and will be removed in a future major release. Use the [BurstCompile(FloatMode = FloatMode.Fast)] on the method directly to enable this feature")]
        public bool EnableFastMath
        {
            get => _enableFastMath;
            set => _enableFastMath = value;
        }
    }
}
