// Copyright (c) Unbound Contributors. Licensed under the MIT License.

using System;

namespace Unity.Burst.CompilerServices
{
    [AttributeUsage(AttributeTargets.ReturnValue | AttributeTargets.Parameter)]
    public class AssumeRangeAttribute : Attribute
    {
        public AssumeRangeAttribute(long min, long max)
        {
        }

        public AssumeRangeAttribute(ulong min, ulong max)
        {
        }
    }
}
