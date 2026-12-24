// Copyright (c) Unbound Contributors. Licensed under the MIT License.

using System;

namespace Unity.Burst.CompilerServices
{
    [AttributeUsage(AttributeTargets.Method)]
    public class SkipLocalsInitAttribute : Attribute
    {
        public SkipLocalsInitAttribute()
        {
        }
    }
}
