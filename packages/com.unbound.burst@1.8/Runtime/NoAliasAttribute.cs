// Copyright (c) Unbound Contributors. Licensed under the MIT License.

using System;

namespace Unity.Burst
{
    [AttributeUsage(AttributeTargets.Parameter | AttributeTargets.ReturnValue | AttributeTargets.Field | AttributeTargets.Struct)]
    public class NoAliasAttribute : Attribute
    {
        public NoAliasAttribute()
        {
        }
    }
}
