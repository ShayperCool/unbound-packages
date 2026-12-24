// Copyright (c) Unbound Contributors. Licensed under the MIT License.

using System;
using UnityEngine.Scripting;

namespace Unity.Burst
{
    public enum FloatMode
    {
        Default = 0,
        Strict = 1,
        Deterministic = 2,
        Fast = 3
    }

    public enum FloatPrecision
    {
        Standard = 0,
        High = 1,
        Medium = 2,
        Low = 3
    }

    public enum OptimizeFor
    {
        Default = 0,
        Performance = 1,
        Size = 2,
        FastCompilation = 3,
        Balanced = 4
    }

    [AttributeUsage(AttributeTargets.Assembly | AttributeTargets.Class | AttributeTargets.Struct | AttributeTargets.Method)]
    [RequireAttributeUsages]
    public class BurstCompileAttribute : Attribute
    {
        public FloatPrecision FloatPrecision { get; set; }

        public FloatMode FloatMode { get; set; }

        public bool CompileSynchronously { get; set; }

        public bool Debug { get; set; }

        public bool DisableSafetyChecks { get; set; }

        public bool DisableDirectCall { get; set; }

        public OptimizeFor OptimizeFor { get; set; }

        internal string[] Options { get; set; }

        public BurstCompileAttribute()
        {
        }

        public BurstCompileAttribute(FloatPrecision floatPrecision, FloatMode floatMode)
        {
            FloatPrecision = floatPrecision;
            FloatMode = floatMode;
        }

        protected internal BurstCompileAttribute(string[] options)
        {
            Options = options;
        }
    }
}
